#region Purpose
// Result of a method's proof check: verified (reference, payer, receipt members) or rejected (problem type, reason).
#endregion

#region Design
// ReceiptJsonObject holds the method's own receipt members (EVM adds chainId); the rail adds the
// base members (method, challengeId, reference, status, timestamp).
#endregion

namespace TimeWarp.X402;

public abstract record MppMethodVerification;

public sealed record MppMethodVerified(string Reference, string? Payer, JsonObject ReceiptJsonObject) : MppMethodVerification
{
  public string? SettledReplayKey { get; init; }
}

public sealed record MppMethodRejected(string ProblemType, string Reason) : MppMethodVerification;
