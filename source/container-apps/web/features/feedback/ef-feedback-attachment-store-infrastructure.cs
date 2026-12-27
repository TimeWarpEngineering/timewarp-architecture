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
    await PrincipalWriteGuard.ExecuteAsync(PostgresDbContext, feedbackAttachment.OwnerPrincipalId,
      () => AddUnderLockAsync(feedbackAttachment, cancellationToken), cancellationToken).ConfigureAwait(false);
  }

  private async Task AddUnderLockAsync(FeedbackAttachment feedbackAttachment, CancellationToken cancellationToken)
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
      .FirstOrDefaultAsync(feedbackAttachment => feedbackAttachment.Id == feedbackAttachmentId, cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task<IReadOnlyList<FeedbackAttachment>> ListByItemAsync(
    FeedbackItemId feedbackItemId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return await PostgresDbContext.FeedbackAttachmentsDbSet.AsNoTracking()
      .Where(feedbackAttachment => feedbackAttachment.FeedbackItemId == feedbackItemId)
      .OrderBy(feedbackAttachment => feedbackAttachment.UploadedAt)
      .ThenBy(feedbackAttachment => feedbackAttachment.Id)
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
        feedbackAttachment => feedbackAttachment.OwnerPrincipalId == ownerPrincipalId && feedbackAttachment.FeedbackItemId == null,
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
    int affected = 0;
    await PostgresSave.ExecuteAsync(PostgresDbContext, async () =>
    {
      affected = await PostgresDbContext.FeedbackAttachmentsDbSet
        .Where(feedbackAttachment => feedbackAttachment.Id == feedbackAttachmentId && feedbackAttachment.OwnerPrincipalId == ownerPrincipalId && feedbackAttachment.FeedbackItemId == null)
        .ExecuteUpdateAsync(updateSettersBuilder => updateSettersBuilder.SetProperty(feedbackAttachment => feedbackAttachment.FeedbackItemId, linkFeedbackItemId), cancellationToken)
        .ConfigureAwait(false);
    }, cancellationToken).ConfigureAwait(false);
    return affected == 1;
  }

  public async Task UnlinkAllAsync(FeedbackItemId feedbackItemId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    FeedbackItemId? linkedFeedbackItemId = feedbackItemId;
    await PostgresDbContext.FeedbackAttachmentsDbSet
      .Where(feedbackAttachment => feedbackAttachment.FeedbackItemId == linkedFeedbackItemId)
      .ExecuteUpdateAsync(updateSettersBuilder => updateSettersBuilder.SetProperty(feedbackAttachment => feedbackAttachment.FeedbackItemId, (FeedbackItemId?)null), cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task<IReadOnlyList<FeedbackAttachment>> RemoveExpiredUnlinkedAsync(
    PrincipalId ownerPrincipalId,
    DateTimeOffset uploadedBefore,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    List<FeedbackAttachment> candidates = await PostgresDbContext.FeedbackAttachmentsDbSet.AsNoTracking()
      .Where(feedbackAttachment => feedbackAttachment.OwnerPrincipalId == ownerPrincipalId
        && feedbackAttachment.FeedbackItemId == null
        && feedbackAttachment.UploadedAt < uploadedBefore)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);

    List<FeedbackAttachment> removed = [];
    foreach (FeedbackAttachment candidateFeedbackAttachment in candidates)
    {
      FeedbackAttachmentId candidateFeedbackAttachmentId = candidateFeedbackAttachment.Id;
      int affected = 0;
      await PostgresSave.ExecuteAsync(PostgresDbContext, async () =>
      {
        affected = await PostgresDbContext.FeedbackAttachmentsDbSet
          .Where(feedbackAttachment => feedbackAttachment.Id == candidateFeedbackAttachmentId && feedbackAttachment.FeedbackItemId == null)
          .ExecuteDeleteAsync(cancellationToken)
          .ConfigureAwait(false);
      }, cancellationToken).ConfigureAwait(false);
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
      .FirstOrDefaultAsync(feedbackAttachment => feedbackAttachment.Id == feedbackAttachmentId, cancellationToken)
      .ConfigureAwait(false);
    if (feedbackAttachment is null)
    {
      return;
    }

    PostgresDbContext.FeedbackAttachmentsDbSet.Remove(feedbackAttachment);
    await PostgresSave.SaveAsync(PostgresDbContext, cancellationToken).ConfigureAwait(false);
  }

  private static bool IsUniqueViolation(DbUpdateException dbUpdateException)
  {
    string? message = dbUpdateException.InnerException?.Message;
    return message is not null
      && (message.Contains("23505", StringComparison.Ordinal)
        || message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase));
  }
}
