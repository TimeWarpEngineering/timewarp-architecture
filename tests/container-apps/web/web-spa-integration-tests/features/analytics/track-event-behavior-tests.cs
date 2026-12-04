#region Purpose
// TrackEventBehavior: tagged actions POST once, untagged actions do not, API failures do not
// fail the traced action.
#endregion

#region Design
// C-create AnalyticsSpaTestApplication (recording IWebServerApiService) rather than
// SpaSessionFixture: these facts assert the POST, which requires DI substitution.
// IncrementCounterActionSet.Action is the tagged demo; ToggleMenuActionSet.Action is an untagged
// IAction that still succeeds. Re-fetch CounterState after Send — clone-on-dispatch replaces
// the instance. EventName is the action FullName because nested Action types all share Name
// "Action".
#endregion

namespace TrackEventBehavior_;

using static TimeWarp.Architecture.Features.Analytics.TrackEvent;
using static TimeWarp.Architecture.Features.Applications.ApplicationState;
using static TimeWarp.Architecture.Features.Counters.CounterState;

[TestTag("Integration")]
internal class Handle_Should
{
  private static AnalyticsSpaTestApplication? AnalyticsSpaTestApplication;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Handle_Should>();

  public static Task SetupOnce()
  {
    AnalyticsSpaTestApplication = new AnalyticsSpaTestApplication();
    return Task.CompletedTask;
  }

  public static Task Setup()
  {
    AnalyticsSpaTestApplication!.RecordingWebServerApiService.Reset();
    return Task.CompletedTask;
  }

  public static Task CleanUpOnce()
  {
    AnalyticsSpaTestApplication?.Dispose();
    AnalyticsSpaTestApplication = null;
    return Task.CompletedTask;
  }

  public static async Task Post_Once_Given_TaggedAction()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AnalyticsSpaTestApplication!);
    Guid correlationId = Guid.NewGuid();
    spaTestScope.Store.GetState<AnalyticsState>().Initialize(correlationId);
    spaTestScope.Store.GetState<CounterState>().Initialize(count: 22);

    await spaTestScope.Send(new IncrementCounterActionSet.Action(amount: 5));

    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(27);
    AnalyticsSpaTestApplication!.RecordingWebServerApiService.Requests.Count.ShouldBe(1);
    Command command = AnalyticsSpaTestApplication.RecordingWebServerApiService.Requests[0].ShouldBeOfType<Command>();
    command.EventName.ShouldBe(typeof(IncrementCounterActionSet.Action).FullName);
    command.CorrelationId.ShouldBe(correlationId);
  }

  public static async Task NotPost_Given_UntaggedAction()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AnalyticsSpaTestApplication!);

    await spaTestScope.Send(new ToggleMenuActionSet.Action());

    AnalyticsSpaTestApplication!.RecordingWebServerApiService.Requests.ShouldBeEmpty();
  }

  public static async Task NotFailTracedAction_Given_ApiException()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AnalyticsSpaTestApplication!);
    spaTestScope.Store.GetState<CounterState>().Initialize(count: 22);
    AnalyticsSpaTestApplication!.RecordingWebServerApiService.ExceptionToThrowException = new HttpRequestException("analytics unavailable");

    await spaTestScope.Send(new IncrementCounterActionSet.Action(amount: 5));

    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(27);
  }
}
