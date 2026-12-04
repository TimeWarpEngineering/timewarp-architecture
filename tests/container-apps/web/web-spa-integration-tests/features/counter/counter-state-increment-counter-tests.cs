#region Purpose
// CounterState IncrementCounter action happy paths against AspireSpaTestApplication.
#endregion

#region Design
// Re-fetch CounterState via Store.GetState after Send — StateTransactionBehavior (or equivalent)
// replaces the state instance on dispatch; a pre-Send local reference is stale.
// CleanUpOnce: Session-owned: the Jaribu session hook disposes SpaSessionFixture; do not dispose here.
#endregion

namespace CounterState_;

using static TimeWarp.Architecture.Features.Counters.CounterState;

[TestTag("Integration")]
internal class IncrementCounter_Action_Should
{
  private static SpaSessionFixture? SpaSessionFixture;
  private static AspireSpaTestApplication? AspireSpaTestApplication;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<IncrementCounter_Action_Should>();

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

  public static async Task Decrement_Count_Given_NegativeAmount()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);

    spaTestScope.Store.GetState<CounterState>().Initialize(count: 15);
    IncrementCounterActionSet.Action action = new(amount: -2);

    await spaTestScope.Send(action);

    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(13);
  }

  public static async Task Increment_Count()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);

    spaTestScope.Store.GetState<CounterState>().Initialize(count: 22);
    IncrementCounterActionSet.Action action = new(amount: 5);

    await spaTestScope.Send(action);

    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(27);
  }
}
