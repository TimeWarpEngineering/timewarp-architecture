#region Purpose
// The identity concern's in-memory store defaults: a module registering zero-infra implementations
// of the identity persistence ports, called unconditionally from Web.Server's Program.
#endregion

#region Design
// A module is a concern's registration manifest and lives in the concern's folder; this one is the
// identity slice's flag-independent persistence defaults. Postgres wiring lives in the platform
// postgres cluster's PostgresDbModule behind the `postgres` feature flag.
// Durability (task 104-032):
//   - IPrincipalStore defaults here to singleton InMemoryPrincipalStore (zero-infra / skip-mode).
//     When PostgresDbModule sees a connection string it replaces this registration with scoped
//     EfPrincipalStore so principals/credentials survive restarts.
//   - IWebAuthnChallengeStore / IAgentKeyChallengeStore / IAgentTokenStore /
//     IParkedEntraClaimsStore stay process-lifetime in-memory singletons deliberately —
//     ceremony nonces, short-lived bearer grants, and parked bootstrap claims are ephemeral
//     (Redis later if multi-replica requires shared token state). No distributed store
//     yet; a single web-server instance is the deployment assumption for those.
// Principal→role assignment (task 147-004 D1): IPrincipalRoleStore is web-app only (not
// TimeWarp.Identity). Registered here as a process-lifetime singleton beside the other
// zero-infra identity defaults so Program stays free of per-concern store lines. When a Postgres
// connection is present, PostgresDbModule replaces this with scoped EfPrincipalRoleStore
// (task 147-006) — same dual-mode pattern as IPrincipalStore.
// Role grants (task 473): IRolePermissionStore and IRoleAgentScopeStore are read ports over the
// Role aggregate and are registered by InMemoryRoleStoresModule (Admin.Roles), not here.
// Agent-scope approval (task 466): IPrincipalAgentScopeStore defaults to a singleton with no
// seed; PostgresDbModule swaps it to the scoped EF store when connected. IAgentScopeApproval
// stays scoped here either way — it only reads the stores.
// Site settings (task 219-006): ISiteSettingsStore defaults to singleton InMemorySiteSettingsStore.
// PostgresDbModule swaps to scoped EfSiteSettingsStore when connected.
// CredentialUsageRecorder (task 248-002) is NOT a store: a singleton coalescing gate over whichever
// IPrincipalStore the caller hands it — no postgres swap needed.
// PasskeyHostSightings (task 629) is a process singleton like the challenge store: the refused
// passkey hosts Admin → Setup names. PasskeyRelyingPartySelector is scoped because it reads the
// scoped request host.
// ConfigureServices: Last-used stamps: process singleton that owns the per-credential coalescing
// map; it takes IPrincipalStore per call, so it is unaffected by PostgresDbModule's scoped swap.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Infrastructure;

public class InMemoryIdentityStoresModule : IModule
{
  public static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    serviceCollection.AddSingleton<MemoryMergeBoundary>();
    serviceCollection.AddSingleton<IMergeBoundary>(serviceProvider => serviceProvider.GetRequiredService<MemoryMergeBoundary>());
    serviceCollection.AddScoped<AccountMerger>();
    serviceCollection.AddScoped<IAccountMergeStep, AgentLinkMergeStep>();
    serviceCollection.AddScoped<IAccountMergeStep, ProfileMergeStep>();
    serviceCollection.AddScoped<IAccountMergeStep, CreditMergeStep>();
    serviceCollection.AddScoped<IAccountMergeStep, ChatKeyMergeStep>();
    serviceCollection.AddScoped<IAccountMergeStep, RoleMergeStep>();
    serviceCollection.AddSingleton<IPrincipalStore, InMemoryPrincipalStore>();
    serviceCollection.AddSingleton<ISiteSettingsStore, InMemorySiteSettingsStore>();
    serviceCollection.AddSingleton<IWebAuthnChallengeStore, InMemoryWebAuthnChallengeStore>();
    serviceCollection.AddSingleton<IParkedEntraClaimsStore, InMemoryParkedEntraClaimsStore>();
    serviceCollection.AddSingleton<IAgentKeyChallengeStore, InMemoryAgentKeyChallengeStore>();
    serviceCollection.AddSingleton<IAgentTokenStore, InMemoryAgentTokenStore>();
    serviceCollection.AddSingleton<IDpopReplayStore, InMemoryDpopReplayStore>();

    serviceCollection.AddSingleton<CredentialUsageRecorder>();
    serviceCollection.AddSingleton<PasskeyHostSightings>();
    serviceCollection.AddScoped<PasskeyRelyingPartySelector>();

    serviceCollection.AddSingleton<IAccountLockStore, InMemoryAccountLockStore>();
    serviceCollection.AddScoped<AccountLockService>();
    serviceCollection.AddSingleton<IPrincipalRoleStore, InMemoryPrincipalRoleStore>();

    serviceCollection.AddSingleton<IPrincipalAgentScopeStore, InMemoryPrincipalAgentScopeStore>();
    serviceCollection.AddScoped<IAgentScopeApproval, AgentScopeApproval>();
  }
}
