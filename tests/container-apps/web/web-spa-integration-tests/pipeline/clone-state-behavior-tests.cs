#region Purpose
// StateTransactionBehavior clone-on-dispatch and rollback-on-exception via SPA mediator pipeline.
// Migrated from dead SpaTestApplication<Yarp> to AspireSpaTestApplication.
#endregion

#region Design
// Guid/Count assertions re-fetch state after Send (instance may be replaced on dispatch).
// Rollback keeps Guid equal to the pre-action snapshot when the exception path restores state.
// CleanUpOnce: Session-owned: the Jaribu session hook disposes SpaSessionFixture; do not dispose here.
#endregion

namespace CloneStateBehavior;

using static TimeWarp.Architecture.Features.Counters.CounterState;

[TestTag("Integration")]
internal class Should
{
  private static SpaSessionFixture? SpaSessionFixture;
  private static AspireSpaTestApplication? AspireSpaTestApplication;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Should>();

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

  public static async Task CloneState()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);

    spaTestScope.Store.GetState<CounterState>().Initialize(count: 15);
    Guid preActionGuid = spaTestScope.Store.GetState<CounterState>().Guid;

    IncrementCounterActionSet.Action action = new(amount: -2);

    await spaTestScope.Send(action);

    spaTestScope.Store.GetState<CounterState>().Guid.ShouldNotBe(preActionGuid);
  }

  public static async Task RollBackState_When_Exception()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);

    spaTestScope.Store.GetState<CounterState>().Initialize(count: 22);
    Guid preActionGuid = spaTestScope.Store.GetState<CounterState>().Guid;

    ThrowExceptionActionSet.Action action = new(message: "Test Rollback of State");

    await spaTestScope.Send(action);

    spaTestScope.Store.GetState<CounterState>().Guid.ShouldBe(preActionGuid);

    TimeWarp.Architecture.Features.NotificationState toastNotificationState =
      spaTestScope.Store.GetState<TimeWarp.Architecture.Features.NotificationState>();
    toastNotificationState.Messages.Count.ShouldBe(1);
    toastNotificationState.Messages[0].Title.ShouldBe("Test Rollback of State");
    toastNotificationState.Messages[0].MessageBarIntent.ShouldBe(MessageBarIntent.Error);
  }

  public static async Task AddNotification_Records_MessageBar_Without_Provider()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);

    await spaTestScope.Send
    (
      new TimeWarp.Architecture.Features.NotificationState.AddNotificationActionSet.Action
      (
        MessageBarIntent.Success,
        "Saved"
      )
    );

    TimeWarp.Architecture.Features.NotificationState toastNotificationState =
      spaTestScope.Store.GetState<TimeWarp.Architecture.Features.NotificationState>();
    toastNotificationState.Messages.Count.ShouldBe(1);
    toastNotificationState.Messages[0].Title.ShouldBe("Saved");
    toastNotificationState.Messages[0].MessageBarIntent.ShouldBe(MessageBarIntent.Success);
  }
}
