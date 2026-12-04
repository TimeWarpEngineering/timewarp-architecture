#region Purpose
// Application port for feedback persistence. Handlers never take a DbContext.
#endregion

#region Design
// One implementation, EfFeedbackStore, registered by PostgresDbModule when it sees a connection
// string. Task 522 removed the in-memory store: feedback filings are kept, so the slice compiles
// only with the postgres template flag. Remove exists
// only to roll back a filing whose attachments could not all be linked; nothing else deletes
// an item (task 314 decision 6: no admin delete). ListAll is the admin cross-owner query.
// Update persists the triage mutations (status and appended thread entries); the filing
// fields never change. It returns false when another writer saved the item first (the EF
// store's Version concurrency check), so the handler can answer 409 instead of overwriting.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Application;

using TimeWarp.Architecture.Features.Feedback.Domain;

public interface IFeedbackStore
{
  Task AddAsync(FeedbackItem item, CancellationToken cancellationToken = default);

  Task<FeedbackItem?> FindAsync(FeedbackItemId id, CancellationToken cancellationToken = default);

  Task<IReadOnlyList<FeedbackItem>> ListByOwnerAsync(
    Guid ownerPrincipalId,
    CancellationToken cancellationToken = default);

  Task<FeedbackPage> ListAllAsync(FeedbackListFilter filter, CancellationToken cancellationToken = default);

  Task<bool> UpdateAsync(FeedbackItem item, CancellationToken cancellationToken = default);

  Task RemoveAsync(FeedbackItemId id, CancellationToken cancellationToken = default);
}
