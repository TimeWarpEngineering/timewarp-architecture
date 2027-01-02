#region Purpose
// Refuse a provider change that would strand any durable attachment.
#endregion

#region Design
// The migration recognizes an existing bytea store. For older Azure deployments
// bootstrap with the original container before changing providers. The marker
// survives deletion of the last row because retired names must move too.
// Missing individual objects remain a read-time concern (task 522).
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Infrastructure;

public sealed class FeedbackBlobStartupCheck(IServiceScopeFactory serviceScopeFactory) : IHostedService
{
  public async Task StartAsync(CancellationToken cancellationToken)
  {
    await using AsyncServiceScope asyncServiceScope = serviceScopeFactory.CreateAsyncScope();
    PostgresDbContext postgresDbContext = asyncServiceScope.ServiceProvider.GetRequiredService<PostgresDbContext>();
    if (asyncServiceScope.ServiceProvider.GetRequiredKeyedService<IBlobStore>(FeedbackAttachmentContent.Slice) is not DurableBlobStore durableBlobStore)
    {
      throw new InvalidOperationException("Feedback metadata requires durable storage.");
    }

    string identity = durableBlobStore.StoreIdentity;
    await postgresDbContext.Database.ExecuteSqlAsync(
      $"INSERT INTO feedback.blob_store (identity) VALUES ({identity}) ON CONFLICT DO NOTHING",
      cancellationToken).ConfigureAwait(false);
    string current = await postgresDbContext.Database.SqlQuery<string>(
      $"SELECT identity AS \"Value\" FROM feedback.blob_store").SingleAsync(cancellationToken).ConfigureAwait(false);
    if (current != identity)
    {
      throw new InvalidOperationException(
        $"Copy Feedback blobs from '{current}' to '{identity}' and migrate feedback.blob_store before startup.");
    }
  }

  public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
