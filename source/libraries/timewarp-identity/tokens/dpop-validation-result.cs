#region Purpose
// Outcome of validating a DPoP proof against a bound agent token grant.
#endregion

namespace TimeWarp.Identity;

public sealed class DPoPValidationResult
{
  private DPoPValidationResult(bool isValid, DPoPProofFailureReason dPoPProofFailureReason)
  {
    IsValid = isValid;
    DPoPProofFailureReason = dPoPProofFailureReason;
  }

  public bool IsValid { get; }

  public DPoPProofFailureReason DPoPProofFailureReason { get; }

  public static DPoPValidationResult Success() => new(true, DPoPProofFailureReason.None);

  public static DPoPValidationResult Failure(DPoPProofFailureReason dPoPProofFailureReason) =>
    new(false, dPoPProofFailureReason);
}
