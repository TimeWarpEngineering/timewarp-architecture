#region Purpose
// Immutable evidence of a successful account merge and the credential that authorized it.
#endregion

namespace TimeWarp.Architecture.Persistence;

public sealed record AccountMerge(
  string Id,
  PrincipalId SourcePrincipalId,
  PrincipalId TargetPrincipalId,
  CredentialId CredentialId,
  DateTimeOffset MergedAt);
