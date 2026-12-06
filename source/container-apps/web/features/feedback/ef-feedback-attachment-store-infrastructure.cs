#region Purpose
// Postgres-backed IFeedbackAttachmentStore.
#endregion

#region Design
// Scoped, depends on PostgresDbContext. PostgresDbModule registers it when a connection string
// is present; it is the only IFeedbackAttachmentStore (task 522). Find and list are untracked. Remove loads a tracked row.
// TryLink, UnlinkAll, and RemoveExpiredUnlinked are single conditional statements (ExecuteUpdate /
// ExecuteDelete with the owner and link state in the WHERE clause) and read the affected row
// count, so a concurrent submit or remove cannot be overwritten by a stale tracked row.
// A unique id violation becomes InvalidOperationException.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Infrastructure;

public sealed class EfFeedbackAttachmentStore : IFeedbackAttachmentStore
{
  private readonly PostgresDbContext PostgresDbContext;

  public EfFeedbackAttachmentStore(PostgresDbContext postgresDbContext)
  {
    PostgresDbContext = postgresDbContext ?? throw new ArgumentNullException(nameof(postgresDbContext));
  }

  public async Task AddAsync(FeedbackAttachment feedbackAttachment, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(feedbackAttachment);
    cancellationToken.ThrowIfCancellationRequested();
    PostgresDbContext.FeedbackAttachmentsDbSet.Add(feedbackAttachment);
    try
    {
      await PostgresDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
    catch (DbUpdateException dbUpdateException) when (IsUniqueViolation(dbUpdateException))
    {
      PostgresDbContext.Entry(feedbackAttachment).State = EntityState.Detached;
      throw new InvalidOperationException($"Feedback attachment '{feedbackAttachment.Id}' already exists.", dbUpdateException);
    }
  }

  public async Task<FeedbackAttachment?> FindAsync(
    FeedbackAttachmentId feedbackAttachmentId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return await PostgresDbContext.FeedbackAttachmentsDbSet.AsNoTracking()
      .FirstOrDefaultAsync(attachment => attachment.Id == feedbackAttachmentId, cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task<IReadOnlyList<FeedbackAttachment>> ListByItemAsync(
    FeedbackItemId feedbackItemId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return await PostgresDbContext.FeedbackAttachmentsDbSet.AsNoTracking()
      .Where(attachment => attachment.FeedbackItemId == feedbackItemId)
      .OrderBy(attachment => attachment.UploadedAt)
      .ThenBy(attachment => attachment.Id)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task<int> CountUnlinkedByOwnerAsync(
    PrincipalId ownerPrincipalId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return await PostgresDbContext.FeedbackAttachmentsDbSet.AsNoTracking()
      .CountAsync(
        attachment => attachment.OwnerPrincipalId == ownerPrincipalId && attachment.FeedbackItemId == null,
        cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task<bool> TryLinkAsync(
    FeedbackAttachmentId feedbackAttachmentId,
    PrincipalId ownerPrincipalId,
    FeedbackItemId feedbackItemId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    FeedbackItemId? linkFeedbackItemId = feedbackItemId;
    int affected = await PostgresDbContext.FeedbackAttachmentsDbSet
      .Where(row => row.Id == feedbackAttachmentId && row.OwnerPrincipalId == ownerPrincipalId && row.FeedbackItemId == null)
      .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.FeedbackItemId, linkFeedbackItemId), cancellationToken)
      .ConfigureAwait(false);
    return affected == 1;
  }

  public async Task UnlinkAllAsync(FeedbackItemId feedbackItemId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    FeedbackItemId? linkedFeedbackItemId = feedbackItemId;
    await PostgresDbContext.FeedbackAttachmentsDbSet
      .Where(row => row.FeedbackItemId == linkedFeedbackItemId)
      .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.FeedbackItemId, (FeedbackItemId?)null), cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task<IReadOnlyList<FeedbackAttachment>> RemoveExpiredUnlinkedAsync(
    PrincipalId ownerPrincipalId,
    DateTimeOffset uploadedBefore,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    List<FeedbackAttachment> candidates = await PostgresDbContext.FeedbackAttachmentsDbSet.AsNoTracking()
      .Where(row => row.OwnerPrincipalId == ownerPrincipalId
        && row.FeedbackItemId == null
        && row.UploadedAt < uploadedBefore)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);

    List<FeedbackAttachment> removed = [];
    foreach (FeedbackAttachment candidateFeedbackAttachment in candidates)
    {
      FeedbackAttachmentId candidateFeedbackAttachmentId = candidateFeedbackAttachment.Id;
      int affected = await PostgresDbContext.FeedbackAttachmentsDbSet
        .Where(row => row.Id == candidateFeedbackAttachmentId && row.FeedbackItemId == null)
        .ExecuteDeleteAsync(cancellationToken)
        .ConfigureAwait(false);
      if (affected == 1)
      {
        removed.Add(candidateFeedbackAttachment);
      }
    }

    return removed;
  }

  public async Task RemoveAsync(FeedbackAttachmentId feedbackAttachmentId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    FeedbackAttachment? feedbackAttachment = await PostgresDbContext.FeedbackAttachmentsDbSet
      .FirstOrDefaultAsync(row => row.Id == feedbackAttachmentId, cancellationToken)
      .ConfigureAwait(false);
    if (feedbackAttachment is null)
    {
      return;
    }

    PostgresDbContext.FeedbackAttachmentsDbSet.Remove(feedbackAttachment);
    await PostgresDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
  }

  private static bool IsUniqueViolation(DbUpdateException dbUpdateException)
  {
    string? message = dbUpdateException.InnerException?.Message;
    return message is not null
      && (message.Contains("23505", StringComparison.Ordinal)
        || message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase));
  }
}
