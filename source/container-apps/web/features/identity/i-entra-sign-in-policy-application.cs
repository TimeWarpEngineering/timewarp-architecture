#region Purpose
// Application-layer seam for whether Entra sign-in / bootstrap / sync-hit / link is allowed at runtime.
#endregion

#region Design
// Products replace this in DI without touching the named entra
// scheme. Default implementation reads ISiteSettingsStore for EntraSignInEnabled, EntraAllowBootstrap,
// and tenant acceptance (restricted list plus the home tenant, or any tenant). EntraAuthenticationOptions
// supplies TenantId for the OIDC authority and HomeTenantId for acceptance. Configuration owns
// wiring (Authentication:Entra:ClientId registers the scheme) and secrets, never policy.
// EvaluateAsync is the only method; keep it small.
// tenantId is omitted on Challenge (OIDC has not run yet). SyncHit/BootstrapCreate/Link pass tid.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public interface IEntraSignInPolicy
{
  Task<EntraSignInDecision> EvaluateAsync(
    EntraSignInMode entraSignInMode,
    [ExternalId("Microsoft Entra mints the tenant id.")] Guid? tenantId,
    CancellationToken cancellationToken = default);
}
