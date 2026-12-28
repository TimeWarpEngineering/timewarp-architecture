#region Purpose
// The external container app `dev open` and `dev deploy` smoke resolve on aca and aca-neon.
#endregion

namespace DevCli.Services;

internal sealed record AcaPublicApp(string Name, string Fqdn, string? BoundHost = null)
{
  internal string OpenHost => BoundHost ?? Fqdn;
}
