#region Purpose
// What a verb's preflight checks.
#endregion

#region Design
// The four static instances are the four verbs; AspireDeploy helpers branch on them.
#endregion

namespace DevCli.Services;

internal sealed record PreflightScope(bool RequireParameters, bool ProbeRegistry, bool RequireAspire, bool RequireHelm)
{
  internal static readonly PreflightScope DeployPreflightScope = new(RequireParameters: true, ProbeRegistry: true, RequireAspire: true, RequireHelm: true);
  internal static readonly PreflightScope DeprovisionPreflightScope = new(RequireParameters: false, ProbeRegistry: false, RequireAspire: true, RequireHelm: true);
  internal static readonly PreflightScope OpenPreflightScope = new(RequireParameters: false, ProbeRegistry: false, RequireAspire: false, RequireHelm: false);
  internal static readonly PreflightScope MigratePreflightScope = new(RequireParameters: true, ProbeRegistry: false, RequireAspire: false, RequireHelm: false);
}
