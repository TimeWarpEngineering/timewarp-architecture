#region Purpose
// SPA integration fixture helpers for Jaribu: boot the closed-box Aspire AppHost once (boot
// recipe reused by SpaSessionFixture) and create per-test DI scopes over
// AspireSpaTestApplication.
#endregion

#region Design
// Fixie BaseTest took ISpaTestApplication in the ctor and held one class-long scope. Jaribu has no
// per-class DI. The suite shares ONE DistributedApplication across its classes
// via SpaSessionFixture (infrastructure/spa-session-fixture.cs): each class's SetupOnce calls
// SessionFixture.GetAsync&lt;SpaSessionFixture&gt;() instead of StartAsync directly.
// SpaSessionFixture.CreateAsync is the ONLY caller of SpaIntegrationHost.StartAsync — this file
// still owns the boot recipe itself (health waits, ephemeral postgres) so it is written exactly
// once. Disposal is NOT duplicated here either: SpaSessionFixture relies on the generic
// SessionHostFixture&lt;TInner&gt; base (timewarp-testing) whose default DisposeAsync calls
// DistributedApplication.DisposeAsync() directly — there is no separate StopAsync wrapper to
// keep in sync with it.
// SpaTestScope.Create is still called per fact so Store/Sender isolation stays explicit even
// though the underlying AspireSpaTestApplication/DistributedApplication is now shared.
// Full-graph boot matches the pre-migration SpaTestConvention (postgres ephemeral via
// Postgres:UseDataVolume=false). Partial-graph (WithExplicitStart) is not adopted: the suite needs live web/api/ingress backends (ordering enforced by this host's
// own sequential WaitForResourceHealthyAsync calls; the AppHost itself chains WaitFor only for
// postgres), so pruning grpc is the only cheap win — a small share of boot vs postgres/web;
// leave full graph for fidelity. Session sharing cuts the PER-CLASS repetition of that
// cost instead (6 boots -> 1).
// The "ingress" health wait below is a REAL readiness gate only because the AppHost gives the
// yarp resource WithHttpHealthCheck. Without it, Healthy means "DCP reports the
// container Running" while the host-side proxy still answers connections with an immediate EOF,
// so the one fact that sends a live request through the ingress
// (FetchWeatherForecasts_Action_Should) intermittently saw HttpRequestException / "response
// ended prematurely" instead of 5 forecasts. Do NOT add a retry/poll here: the gate belongs in
// the app model, where every waiting suite gets it. With the yarp flag off there is no ingress
// resource, so that wait sits in the yarp conditional.
// StartAsync: EF Core 11 `dotnet ef --verbose` streams the MSBuild item graph for about 90s before web-migrations applies the schema. The boot seed waits up to 180s; this gate must outlast it.
// SpaTestScope.Send: dispatch by the concrete request type. Boxing as IRequest makes Mediator
// resolve IRequestHandler of IRequest, and the action is a silent no-op.
#endregion

namespace TimeWarp.Architecture.Web.Spa.Integration.Tests.Infrastructure;

using global::Aspire.Hosting;
using global::Aspire.Hosting.Testing;

internal static class SpaIntegrationHost
{
  public static async Task<DistributedApplication> StartAsync()
  {
    IDistributedApplicationTestingBuilder appHost =
      await ClosedBoxAppHost.CreateAsync();

    DistributedApplication app = await appHost.BuildAsync();
    await app.StartAsync();

    using CancellationTokenSource cts = new(TimeSpan.FromMinutes(4));
    await app.ResourceNotifications.WaitForResourceHealthyAsync("web-server", cts.Token);
#if(api)
    await app.ResourceNotifications.WaitForResourceHealthyAsync("api-server", cts.Token);
#endif
#if(yarp)
    await app.ResourceNotifications.WaitForResourceHealthyAsync("ingress", cts.Token);
#endif

    return app;
  }
}

internal sealed class SpaTestScope : IDisposable
{
  private readonly IServiceScope ServiceScope;
  private readonly ISender Sender;

  public IStore Store { get; }

  public IServiceProvider ServiceProvider => ServiceScope.ServiceProvider;

  private SpaTestScope(IServiceScope serviceScope)
  {
    ServiceScope = serviceScope;
    Sender = ServiceScope.ServiceProvider.GetRequiredService<ISender<ClientPipeline>>();
    Store = ServiceScope.ServiceProvider.GetRequiredService<IStore>();
  }

  public static SpaTestScope Create(ISpaTestApplication spaTestApplication)
  {
    IServiceScopeFactory scopeFactory =
      spaTestApplication.ServiceProvider.GetRequiredService<IServiceScopeFactory>();
    return new SpaTestScope(scopeFactory.CreateScope());
  }

  public ValueTask Send<TRequest>(TRequest request, CancellationToken cancellationToken = default)
    where TRequest : IRequest =>
    Sender.Send(request, cancellationToken);

  public ValueTask<TResponse> Send<TResponse>
  (
    IRequest<TResponse> request,
    CancellationToken cancellationToken = default
  ) =>
    Sender.Send(request, cancellationToken);

  public void Dispose() => ServiceScope.Dispose();
}
