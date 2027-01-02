#region Purpose
// Refuse a provider change that would strand any durable attachment.
#endregion

#region Design
// Check the destination itself, including legacy names. A copy migration must
// preserve each object's key and size. No configuration bypass can claim success.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Infrastructure;

public sealed class FeedbackBlobStartupCheck(IServiceScopeFactory serviceScopeFactory) : IHostedService
{
  public async Task StartAsync(CancellationToken cancellationToken)
  {
    await using AsyncServiceScope asyncServiceScope = serviceScopeFactory.CreateAsyncScope();
    PostgresDbContext postgresDbContext = asyncServiceScope.ServiceProvider.GetRequiredService<PostgresDbContext>();
    if (asyncServiceScope.ServiceProvider.GetRequiredService<IBlobStore>() is not DurableBlobStore durableBlobStore)
    {
      throw new InvalidOperationException("Feedback metadata requires durable storage.");
    }

    var attachments = await postgresDbContext.FeedbackAttachmentsDbSet.Select(feedbackAttachment => new { feedbackAttachment.StorageKey, feedbackAttachment.Size })
      .ToListAsync(cancellationToken).ConfigureAwait(false);
    foreach (var attachment in attachments)
    {
      long? length = await durableBlobStore.GetLengthAsync(FeedbackAttachmentContent.Name(attachment.StorageKey), cancellationToken)
        .ConfigureAwait(false);
      if (length != attachment.Size)
      {
        throw new InvalidOperationException("Copy existing Feedback attachments to the selected blob provider before startup.");
      }
    }
  }

  public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
