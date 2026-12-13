#region Purpose
// Result of verifying one MPP credential: settled (reference, payer, Payment-Receipt value) or rejected (problem type, reason).
#endregion

namespace TimeWarp.X402;

public abstract record MppRailOutcome;

public sealed record MppRailSettled(string Method, string Reference, string? Payer, string PaymentReceiptHeader) : MppRailOutcome;

public sealed record MppRailRejected(string ProblemType, string Reason) : MppRailOutcome;
