#region Purpose
// Apply the account merge policy for credit before the source account retires.
#endregion

#region Design
// Moves a positive balance from the source principal to the target. The merge key is both
// the debit operation id and the credit receipt id, so a replay does not move the balance twice.
// Subscription rows are not this step (task 727). A billing merge step is a sibling and must
// not reuse this key as a Stripe receipt.
#endregion

namespace TimeWarp.Architecture.Features;

public sealed class CreditMergeStep(ICreditLedger creditLedger) : IAccountMergeStep
{
  public async Task ApplyAsync(MergeRequest mergeRequest, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(mergeRequest);
    PrincipalId sourcePrincipalId = mergeRequest.SourcePrincipalId;
    PrincipalId targetPrincipalId = mergeRequest.TargetPrincipalId;
    decimal amount = await creditLedger.GetBalanceAsync(sourcePrincipalId, cancellationToken).ConfigureAwait(false);
    if (amount > 0)
    {
      await creditLedger.DebitAsync(sourcePrincipalId, amount, mergeRequest.Key, cancellationToken).ConfigureAwait(false);
      await creditLedger.CreditAsync(targetPrincipalId, amount, mergeRequest.Key, cancellationToken).ConfigureAwait(false);
    }
  }
}
