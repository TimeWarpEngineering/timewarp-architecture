#region Purpose
// Postgres-backed IFeedbackStore.
#endregion

#region Design
// Scoped, depends on PostgresDbContext. PostgresDbModule registers it when a connection string
// is present; it is the only IFeedbackStore (task 522). Remove rolls back a filing whose
// attachments could not be linked. A unique id violation becomes InvalidOperationException.
// Reads are AsNoTracking, so Update attaches the detached item: the
// filing columns stay unchanged, Status, Severity and LastActivityAt are marked modified, and only thread entries whose
// Sequence is above the stored maximum are inserted (the thread is append-only). The root is
// Modified, so AggregateDbContext runs the invariants and the Version check; a concurrency
// conflict or a duplicate (item, sequence) key from a racing writer returns false. Add and
// Update both clear the change tracker when they finish, so no tracked instance outlives a call
// and a later Update in the same scope can attach its detached copy (task 314 review).
// ListAll orders in SQL before Skip/Take (task 327). Kind and Status are text columns, so they
// order by name. No index was added for the new sorts: the admin list filters by status first
// (the (Status, FiledAt) index), a feedback table stays small enough for an in-memory sort of
// the match set, and an index per sortable column would tax every filing for a rare view.
// Search (task 345) is a parameterized lower(title) LIKE '%term%' with the term lower-cased by
// ToLowerInvariant on the client. Postgres lower() folds by the database collation, so a
// non-ASCII title (Turkish dotted I, sharp s) may not match a term the client lower-cased
// differently. Accepted: Search narrows an @ picker or an admin list, not an authorization or
// uniqueness check.
// ActivityFrom (task 520) is an inclusive range on the indexed LastActivityAt column; the
// LastActivityAt sort breaks ties by FiledAt descending and then id, like the other non-FiledAt sorts.
// ListAllAsync: CA1862 wants a StringComparison overload, which EF cannot translate to SQL;
// lower-cased contains is the translatable form (lower(x) LIKE '%term%').
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Infrastructure;

public sealed class EfFeedbackStore : IFeedbackStore
{
  private readonly PostgresDbContext PostgresDbContext;

  public EfFeedbackStore(PostgresDbContext postgresDbContext)
  {
    PostgresDbContext = postgresDbContext ?? throw new ArgumentNullException(nameof(postgresDbContext));
  }

  public async Task AddAsync(FeedbackItem feedbackItem, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(feedbackItem);
    await PrincipalWriteGuard.ExecuteAsync(PostgresDbContext, feedbackItem.OwnerPrincipalId,
      () => AddUnderLockAsync(feedbackItem, cancellationToken), cancellationToken).ConfigureAwait(false);
  }

  private async Task AddUnderLockAsync(FeedbackItem feedbackItem, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(feedbackItem);
    cancellationToken.ThrowIfCancellationRequested();
    PostgresDbContext.FeedbackItemsDbSet.Add(feedbackItem);
    try
    {
      await PostgresDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
    catch (DbUpdateException dbUpdateException) when (IsUniqueViolation(dbUpdateException))
    {
      throw new InvalidOperationException($"Feedback item '{feedbackItem.Id}' already exists.", dbUpdateException);
    }
    finally
    {
      PostgresDbContext.ChangeTracker.Clear();
    }
  }

  public async Task<FeedbackItem?> FindAsync(FeedbackItemId feedbackItemId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return await PostgresDbContext.FeedbackItemsDbSet.AsNoTracking()
      .FirstOrDefaultAsync(feedbackItem => feedbackItem.Id == feedbackItemId, cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task<IReadOnlyList<FeedbackItem>> ListByOwnerAsync(
    PrincipalId ownerPrincipalId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return await PostgresDbContext.FeedbackItemsDbSet.AsNoTracking()
      .Where(feedbackItem => feedbackItem.OwnerPrincipalId == ownerPrincipalId)
      .OrderByDescending(feedbackItem => feedbackItem.FiledAt)
      .ThenBy(feedbackItem => feedbackItem.Id)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task<FeedbackPage> ListAllAsync(FeedbackListFilter feedbackListFilter, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(feedbackListFilter);
    cancellationToken.ThrowIfCancellationRequested();
    IQueryable<FeedbackItem> query = PostgresDbContext.FeedbackItemsDbSet.AsNoTracking();
    if (feedbackListFilter.Statuses is not null)
    {
      List<Domain.FeedbackStatus> statuses = [.. feedbackListFilter.Statuses];
      query = query.Where(feedbackItem => statuses.Contains(feedbackItem.FeedbackStatus));
    }

    if (feedbackListFilter.FeedbackKind is { } feedbackKind)
    {
      query = query.Where(feedbackItem => feedbackItem.FeedbackKind == feedbackKind);
    }

    if (feedbackListFilter.FeedbackSeverity is { } feedbackSeverity)
    {
      query = query.Where(feedbackItem => feedbackItem.FeedbackSeverity == feedbackSeverity);
    }

    if (feedbackListFilter.FiledFrom is { } from)
    {
      query = query.Where(feedbackItem => feedbackItem.FiledAt >= from);
    }

    if (feedbackListFilter.FiledTo is { } to)
    {
      query = query.Where(feedbackItem => feedbackItem.FiledAt < to);
    }

    if (feedbackListFilter.ActivityFrom is { } activityFrom)
    {
      query = query.Where(feedbackItem => feedbackItem.LastActivityAt >= activityFrom);
    }

    if (!string.IsNullOrWhiteSpace(feedbackListFilter.Search))
    {
      string lowered = feedbackListFilter.Search.Trim().ToLowerInvariant();
#pragma warning disable CA1862
      query = query.Where(feedbackItem => feedbackItem.Title.ToLower().Contains(lowered));
#pragma warning restore CA1862
    }

    int total = await query.CountAsync(cancellationToken).ConfigureAwait(false);
    List<FeedbackItem> page = await Sort(query, feedbackListFilter)
      .Skip(feedbackListFilter.Skip)
      .Take(feedbackListFilter.Take)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);
    return new FeedbackPage(page, total);
  }

  private static IOrderedQueryable<FeedbackItem> Sort(IQueryable<FeedbackItem> query, FeedbackListFilter feedbackListFilter)
  {
    bool descending = feedbackListFilter.SortDescending;
    IOrderedQueryable<FeedbackItem> orderedQueryable = feedbackListFilter.SortByFeedbackListSortColumn switch
    {
      FeedbackListSortColumn.Title => descending
        ? query.OrderByDescending(feedbackItem => feedbackItem.Title)
        : query.OrderBy(feedbackItem => feedbackItem.Title),
      FeedbackListSortColumn.Kind => descending
        ? query.OrderByDescending(feedbackItem => feedbackItem.FeedbackKind)
        : query.OrderBy(feedbackItem => feedbackItem.FeedbackKind),
      FeedbackListSortColumn.Status => descending
        ? query.OrderByDescending(feedbackItem => feedbackItem.FeedbackStatus)
        : query.OrderBy(feedbackItem => feedbackItem.FeedbackStatus),
      FeedbackListSortColumn.LastActivityAt => descending
        ? query.OrderByDescending(feedbackItem => feedbackItem.LastActivityAt)
        : query.OrderBy(feedbackItem => feedbackItem.LastActivityAt),
      FeedbackListSortColumn.FiledAt or _ => descending
        ? query.OrderByDescending(feedbackItem => feedbackItem.FiledAt)
        : query.OrderBy(feedbackItem => feedbackItem.FiledAt),
    };
    if (feedbackListFilter.SortByFeedbackListSortColumn is not FeedbackListSortColumn.FiledAt)
    {
      orderedQueryable = orderedQueryable.ThenByDescending(feedbackItem => feedbackItem.FiledAt);
    }

    return orderedQueryable.ThenBy(feedbackItem => feedbackItem.Id);
  }

  public async Task<bool> UpdateAsync(FeedbackItem feedbackItem, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(feedbackItem);
    long originalVersion = feedbackItem.Version;
    return await PrincipalWriteGuard.ExecuteAsync(PostgresDbContext, feedbackItem.OwnerPrincipalId,
      () => UpdateUnderLockAsync(feedbackItem, originalVersion, cancellationToken), cancellationToken).ConfigureAwait(false);
  }

  private async Task<bool> UpdateUnderLockAsync(FeedbackItem feedbackItem, long originalVersion, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(feedbackItem);
    cancellationToken.ThrowIfCancellationRequested();
    int storedMaxSequence = await PostgresDbContext.FeedbackItemsDbSet.AsNoTracking()
      .Where(rowFeedbackItem => rowFeedbackItem.Id == feedbackItem.Id)
      .SelectMany(feedbackItem => feedbackItem.Activity)
      .Select(feedbackActivity => (int?)feedbackActivity.Sequence)
      .MaxAsync(cancellationToken)
      .ConfigureAwait(false) ?? 0;

    PostgresDbContext.FeedbackItemsDbSet.Attach(feedbackItem).Property(feedbackItem => feedbackItem.Version).OriginalValue = originalVersion;
    foreach (FeedbackActivity entryFeedbackActivity in feedbackItem.Activity)
    {
      if (entryFeedbackActivity.Sequence > storedMaxSequence)
      {
        PostgresDbContext.Entry(entryFeedbackActivity).State = EntityState.Added;
      }
    }

    PostgresDbContext.Entry(feedbackItem).Property(feedbackItem => feedbackItem.FeedbackStatus).IsModified = true;
    PostgresDbContext.Entry(feedbackItem).Property(feedbackItem => feedbackItem.FeedbackSeverity).IsModified = true;
    PostgresDbContext.Entry(feedbackItem).Property(feedbackItem => feedbackItem.LastActivityAt).IsModified = true;
    try
    {
      await PostgresDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
      return true;
    }
    catch (DbUpdateConcurrencyException)
    {
      return false;
    }
    catch (DbUpdateException dbUpdateException) when (IsUniqueViolation(dbUpdateException))
    {
      return false;
    }
    finally
    {
      PostgresDbContext.ChangeTracker.Clear();
    }
  }

  public async Task RemoveAsync(FeedbackItemId feedbackItemId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    await PostgresDbContext.FeedbackItemsDbSet
      .Where(feedbackItem => feedbackItem.Id == feedbackItemId)
      .ExecuteDeleteAsync(cancellationToken)
      .ConfigureAwait(false);
  }

  private static bool IsUniqueViolation(DbUpdateException dbUpdateException)
  {
    string? message = dbUpdateException.InnerException?.Message;
    return message is not null
      && (message.Contains("23505", StringComparison.Ordinal)
        || message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase));
  }
}
