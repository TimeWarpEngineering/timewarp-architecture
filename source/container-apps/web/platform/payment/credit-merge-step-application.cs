#region Purpose
// Apply the account merge policy for credit before the source account retires.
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
