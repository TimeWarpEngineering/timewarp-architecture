#region Purpose
// Apply the account merge policy for feedback before the source account retires.
#endregion

namespace TimeWarp.Architecture.Persistence;

public sealed class FeedbackMergeStep(PostgresDbContext postgresDbContext) : IAccountMergeStep
{
  public async Task ApplyAsync(MergeRequest mergeRequest, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(mergeRequest);
    PrincipalId sourcePrincipalId = mergeRequest.SourcePrincipalId;
    PrincipalId targetPrincipalId = mergeRequest.TargetPrincipalId;
    await postgresDbContext.Database.ExecuteSqlAsync(
      $"""
      UPDATE feedback.feedback_items SET "OwnerPrincipalId" = {targetPrincipalId.Value}, "Version" = "Version" + 1
        WHERE "OwnerPrincipalId" = {sourcePrincipalId.Value};
      UPDATE feedback.feedback_attachments SET "OwnerPrincipalId" = {targetPrincipalId.Value}
        WHERE "OwnerPrincipalId" = {sourcePrincipalId.Value}
      """, cancellationToken).ConfigureAwait(false);
  }
}
