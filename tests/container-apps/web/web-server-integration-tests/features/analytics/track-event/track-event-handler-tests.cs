#region Purpose
// Track-event handler records the event name and correlation id and increments the counter tagged
// by that name.
#endregion

namespace TrackEventHandler_;

using static TimeWarp.Architecture.Features.Analytics.TrackEvent;
using TrackEventApplication = TimeWarp.Architecture.Features.Analytics.Application.TrackEvent;

internal class Handle_Returns
{

  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Handle_Returns>();

  public static async Task SetupOnce()
  {
#if(api)
    HostGraph = await HostGraphFactory.CreateWebWithApiAsync();
#else
    HostGraph = await HostGraphFactory.CreateWebAsync();
#endif
  }

  public static async Task CleanUpOnce()
  {
    if (HostGraph is not null)
    {
      await HostGraph.DisposeAsync();
      HostGraph = null;
    }
  }

  private static Command CreateValidCommand() => new() { EventName = "SomeEvent" };

  public static async Task Ok_Given_Valid_Request()
  {

    Command command = CreateValidCommand();

    OneOf<Response, SharedProblemDetails> result = await WebTestServerApplication.Send(command);

    ValidateResult(result);
  }

  private static void ValidateResult(OneOf<Response, SharedProblemDetails> result)
  {
    result.Switch(
        response => response.ShouldNotBeNull(),
        sharedProblemDetails => sharedProblemDetails.ShouldBeNull("The SignIn handler returned SharedProblemDetails instead of a successful response.")
    );
  }

}

internal class Handle_Emits
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Handle_Emits>();

  public static async Task Log_Record_With_Event_Name_And_Correlation_Id()
  {
    FakeLogger<TrackEventApplication.Handler> fakeLogger = new();
    TrackEventApplication.Handler handler = new(fakeLogger);
    Guid correlationId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
    Command command = new()
    {
      EventName = "SomeEvent",
      CorrelationId = correlationId
    };

    OneOf<Response, SharedProblemDetails> result = await handler.Handle(command, CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    FakeLogRecord fakeLogRecord = fakeLogger.Collector.LatestRecord;
    fakeLogRecord.Level.ShouldBe(LogLevel.Information);
    IReadOnlyList<KeyValuePair<string, string?>> state = fakeLogRecord.StructuredState.ShouldNotBeNull();
    state.ShouldContain(keyValuePair => keyValuePair.Key == AnalyticsMeters.EventNameTag && keyValuePair.Value == "SomeEvent");
    state.ShouldContain(keyValuePair => keyValuePair.Key == AnalyticsMeters.CorrelationIdTag && keyValuePair.Value == correlationId.ToString());
  }

  public static async Task Counter_Increment_Tagged_By_Event_Name()
  {
    FakeLogger<TrackEventApplication.Handler> fakeLogger = new();
    using MetricCollector<long> metricCollector = new
    (
      meterScope: null,
      meterName: AnalyticsMeters.MeterName,
      instrumentName: AnalyticsMeters.EventsInstrumentName
    );
    TrackEventApplication.Handler handler = new(fakeLogger);
    string eventName = $"counter-event-{Guid.NewGuid():N}";

    OneOf<Response, SharedProblemDetails> result = await handler.Handle
    (
      new Command { EventName = eventName },
      CancellationToken.None
    );

    result.IsT0.ShouldBeTrue();
    List<CollectedMeasurement<long>> matches = metricCollector.GetMeasurementSnapshot()
      .Where(collectedMeasurement => Equals(collectedMeasurement.Tags[AnalyticsMeters.EventNameTag], eventName))
      .ToList();
    matches.Count.ShouldBe(1);
    matches[0].Value.ShouldBe(1L);
  }
}
