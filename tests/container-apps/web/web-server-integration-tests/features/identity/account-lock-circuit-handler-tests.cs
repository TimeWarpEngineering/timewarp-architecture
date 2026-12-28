#region Purpose
// Verify the host protects an already open circuit on every inbound activity.
#endregion

#region Design
// Neither the guard nor the recording downstream delegate consumes the activity context.
// Keep one handler across changes to exercise the captured identity and fresh store scopes.
#endregion

namespace AccountLockCircuitHandler_;

internal class AccountLockCircuit_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AccountLockCircuit_Given_>();

  public static async Task Open_Circuit_Should_Recheck_Access_Before_Dispatch()
  {
    await using HostGraph hostGraph = await PrincipalsAuthorization_.PrincipalsAuthorizationFixture.CreateHostAsync();
    IServiceProvider serviceProvider = hostGraph.WebTestServerApplication!.WebApplicationHost.ServiceProvider;
    await using AsyncServiceScope asyncServiceScope = serviceProvider.CreateAsyncScope();
    asyncServiceScope.ServiceProvider.GetServices<CircuitHandler>().ShouldContain(circuitHandler => circuitHandler is AccountLockCircuitHandler);
    Principal principal = Principal.Create(PrincipalKind.Human);
    await asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalStore>().AddPrincipalAsync(principal);
    AccountLockService accountLockService = asyncServiceScope.ServiceProvider.GetRequiredService<AccountLockService>();
    IServiceScopeFactory serviceScopeFactory = serviceProvider.GetRequiredService<IServiceScopeFactory>();
    RecordingNavigationManager recordingNavigationManager = new();
    CircuitContextAccessor circuitContextAccessor = new();
    int dispatched = 0;
    Func<CircuitInboundActivityContext, Task> next = _ =>
    {
      dispatched++;
      return Task.CompletedTask;
    };

    AccountLockCircuitHandler anonymousAccountLockCircuitHandler = new(circuitContextAccessor, serviceScopeFactory, recordingNavigationManager);
    await anonymousAccountLockCircuitHandler.CreateInboundActivityHandler(next)(null!);
    dispatched.ShouldBe(1);

    circuitContextAccessor.HttpContext = new DefaultHttpContext
    {
      User = new ClaimsPrincipal(new ClaimsIdentity(
        [new Claim(IdentitySessionDefaults.PrincipalIdClaimType, principal.Id.Value.ToString())], "session"))
    };
    AccountLockCircuitHandler signedInAccountLockCircuitHandler = new(circuitContextAccessor, serviceScopeFactory, recordingNavigationManager);
    Func<CircuitInboundActivityContext, Task> activity = signedInAccountLockCircuitHandler.CreateInboundActivityHandler(next);
    circuitContextAccessor.HttpContext = null;
    await activity(null!);
    dispatched.ShouldBe(2);
    recordingNavigationManager.Destination.ShouldBeNull();

    (await accountLockService.SetFromSyncAsync(principal.Id, true, "Directory")).ShouldBeNull();
    await activity(null!);
    dispatched.ShouldBe(2);
    recordingNavigationManager.Destination.ShouldBe("/Login");
    recordingNavigationManager.ForceLoad.ShouldBeTrue();

    (await accountLockService.SetFromSyncAsync(principal.Id, false, "Directory")).ShouldBeNull();
    await activity(null!);
    dispatched.ShouldBe(3);
  }

  private sealed class CircuitContextAccessor : IHttpContextAccessor
  {
    public HttpContext? HttpContext { get; set; }
  }

  private sealed class RecordingNavigationManager : NavigationManager
  {
    public RecordingNavigationManager() => Initialize("https://localhost/", "https://localhost/Settings");

    public string? Destination { get; private set; }
    public bool ForceLoad { get; private set; }

    protected override void NavigateToCore(string uri, NavigationOptions options)
    {
      Destination = uri;
      ForceLoad = options.ForceLoad;
    }
  }
}
