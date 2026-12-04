#region Purpose
// Session-scoped wrapper sharing ONE closed-box DistributedApplication across the SPA suite's
// test classes, instead of one boot per class (C-create
// baseline: ~109s wall for 6 booting classes).
#endregion

#region Design
// SessionFixture registration must happen from exactly one ModuleInitializer per process
// (Jaribu's Register throws on double-registration) — kept in this dedicated file, separate
// from each test class's own `RegisterTests<X>()` ModuleInitializer, so adding/removing a test
// class never touches the registration site.
// CreateAsync delegates to the EXISTING SpaIntegrationHost.StartAsync — the same boot recipe
// (web/api/ingress health waits, ephemeral postgres) C-create classes called directly before
// this task. No boot logic is duplicated between the per-class and session-scoped shapes (see
// SessionHostFixture<TInner> Design region in timewarp-testing). DisposeAsync is NOT overridden:
// the base's default (Inner.DisposeAsync(), i.e. DistributedApplication.DisposeAsync()) is
// exactly what the old per-class CleanUpOnce called, so there is nothing to add here.
// Lazy-create still holds under session sharing: SessionFixture.GetAsync<SpaSessionFixture>()
// creates on first call. The weather-forecast fetch class calls GetAsync from SetupOnce, so it
// shares this boot with the other SPA classes. A class with no SetupOnce still never creates it.
#endregion

namespace TimeWarp.Architecture.Web.Spa.Integration.Tests.Infrastructure;

internal sealed class SpaSessionFixture : SessionHostFixture<DistributedApplication>
{
  private SpaSessionFixture(DistributedApplication distributedApplication) : base(distributedApplication)
  {
  }

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterSessionFixture<SpaSessionFixture>();

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void EnableStateTestEntryPoints() => StateTestOptions.Enable();

  public static async Task<SpaSessionFixture> CreateAsync()
  {
    DistributedApplication distributedApplication = await SpaIntegrationHost.StartAsync().ConfigureAwait(false);
    return new SpaSessionFixture(distributedApplication);
  }
}
