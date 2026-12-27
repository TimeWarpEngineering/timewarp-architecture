#region Purpose
// Identifies the final account behind a retired id on an admin record.
#endregion

namespace TimeWarp.Architecture;

public sealed record SurvivingAccount(
  [property: Description("The surviving principal after all merges.")] PrincipalId PrincipalId,
  [property: Description("The surviving account's display name when profile access is allowed.")] string? DisplayName)
{
  public override string ToString() => string.IsNullOrWhiteSpace(DisplayName)
    ? PrincipalId.Value.ToString("D")
    : $"{DisplayName} ({PrincipalId.Value:D})";
}
