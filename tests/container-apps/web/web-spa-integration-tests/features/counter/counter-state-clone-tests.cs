#region Purpose
// CounterState.Clone identity and value semantics under the SPA test host.
#endregion

#region Design
// CleanUpOnce: Session-owned: the Jaribu session hook disposes SpaSessionFixture; do not dispose here.
#endregion

namespace CounterState_;

[TestTag("Integration")]
internal class Clone_Should
{
  private static SpaSessionFixture? SpaSessionFixture;
  private static AspireSpaTestApplication? AspireSpaTestApplication;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Clone_Should>();

  public static async Task SetupOnce()
  {
    SpaSessionFixture = await SessionFixture.GetAsync<SpaSessionFixture>();
    AspireSpaTestApplication = new AspireSpaTestApplication(SpaSessionFixture.Inner);
  }

  public static Task CleanUpOnce()
  {
    SpaSessionFixture = null;
    AspireSpaTestApplication = null;
    return Task.CompletedTask;
  }

  public static Task Clone()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    CounterState counterState = spaTestScope.Store.GetState<CounterState>();

    counterState.Initialize(count: 15);

    CounterState cloneCounterState = counterState.Clone()!;

    counterState.ShouldNotBeSameAs(cloneCounterState);
    counterState.Count.ShouldBe(cloneCounterState.Count);
    counterState.Guid.ShouldNotBe(cloneCounterState.Guid);
    return Task.CompletedTask;
  }
}
