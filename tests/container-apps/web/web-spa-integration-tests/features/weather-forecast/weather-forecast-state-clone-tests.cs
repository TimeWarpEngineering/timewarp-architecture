#region Purpose
// WeatherForecastsState.Clone identity and value semantics under the SPA test host.
#endregion

#region Design
// CleanUpOnce: Session-owned: the Jaribu session hook disposes SpaSessionFixture; do not dispose here.
#endregion

namespace WeatherForecastsState_;

using static TimeWarp.Architecture.Features.WeatherForecasts.GetWeatherForecasts;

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
    WeatherForecastsState weatherForecastsState = spaTestScope.Store.GetState<WeatherForecastsState>();

    var weatherForecasts = new List<TWeatherForecast>
    {
      new
      (
        date: new DateTime(2024, 1, 15, 0, 0, 0, DateTimeKind.Utc),
        summary: "Summary 1",
        temperatureC: 24
      ),
      new
      (
        date: new DateTime(2019, 5, 17, 0, 0, 0, DateTimeKind.Utc),
        summary: "Summary 2",
        temperatureC: 25
      )
    };
    weatherForecastsState.Initialize(weatherForecasts);

    WeatherForecastsState cloneWeatherForecastsState = weatherForecastsState.Clone()!;

    weatherForecastsState.ShouldNotBeSameAs(cloneWeatherForecastsState);
    weatherForecastsState.WeatherForecasts!.Count.ShouldBe(cloneWeatherForecastsState.WeatherForecasts!.Count);
    weatherForecastsState.Guid.ShouldNotBe(cloneWeatherForecastsState.Guid);
    weatherForecastsState.WeatherForecasts[0].TemperatureC.ShouldBe(cloneWeatherForecastsState.WeatherForecasts[0].TemperatureC);
    weatherForecastsState.WeatherForecasts.ShouldNotBeSameAs(cloneWeatherForecastsState.WeatherForecasts);
    return Task.CompletedTask;
  }
}
