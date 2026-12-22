#region Purpose
// WeatherForecastsState.FetchWeatherForecasts against the closed-box API through ingress.
#endregion

#region Design
// Session-shared Aspire host (SpaSessionFixture). The SPA test host points the api-server
// HttpClient at ingress and authenticates with MockAccessTokenProvider. Days=5 matches the
// sample handler's documented example and the five-forecast assertion.
// CleanUpOnce: Session-owned: the Jaribu session hook disposes SpaSessionFixture; do not dispose here.
#endregion

namespace WeatherForecastsState_;

using static TimeWarp.Architecture.Features.WeatherForecasts.GetWeatherForecasts;
using static TimeWarp.Architecture.Features.WeatherForecasts.WeatherForecastsState;

[TestTag("Integration")]
internal class FetchWeatherForecasts_Action_Should
{
  private static SpaSessionFixture? SpaSessionFixture;
  private static AspireSpaTestApplication? AspireSpaTestApplication;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FetchWeatherForecasts_Action_Should>();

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

  public static async Task Update_WeatherForecastState_With_WeatherForecasts_From_Server()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);

    await spaTestScope.Send(new FetchWeatherForecastsActionSet.Action(days: 5));

    IReadOnlyList<TWeatherForecast>? forecasts =
      spaTestScope.Store.GetState<WeatherForecastsState>().WeatherForecasts;
    TimeWarp.Architecture.Features.NotificationState toastNotificationState =
      spaTestScope.Store.GetState<TimeWarp.Architecture.Features.NotificationState>();
    string bars = string.Join(" | ", toastNotificationState.Messages.Select(notificationMessage => $"{notificationMessage.MessageBarIntent}:{notificationMessage.Title}"));
    forecasts.ShouldNotBeNull(bars);
    forecasts.Count.ShouldBe(5);
  }
}
