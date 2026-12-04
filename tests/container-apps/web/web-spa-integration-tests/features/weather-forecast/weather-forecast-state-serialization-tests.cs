#region Purpose
// TWeatherForecast contract seam serialize/deserialize round-trip (no Aspire host).
#endregion

namespace TWeatherForecast_;

using static TimeWarp.Architecture.Features.WeatherForecasts.GetWeatherForecasts;

internal class Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Should>();

  public static Task SerializeAndDeserialize()
  {
    JsonSerializerOptions jsonSerializerOptions = ContractSerializationDefaults.JsonSerializerOptions;
    var tWeatherForecast = new TWeatherForecast
    (
      date: new DateTime(2024, 1, 15, 0, 0, 0, DateTimeKind.Utc),
      summary: "Summary 1",
      temperatureC: 24
    );

    string json = JsonSerializer.Serialize(tWeatherForecast, jsonSerializerOptions);

    TWeatherForecast parsedTWeatherForecast = JsonSerializer.Deserialize<TWeatherForecast>(json, jsonSerializerOptions)!;

    tWeatherForecast.TemperatureC.ShouldBe(parsedTWeatherForecast.TemperatureC);
    tWeatherForecast.Summary.ShouldBe(parsedTWeatherForecast.Summary);
    tWeatherForecast.Date.ShouldBe(parsedTWeatherForecast.Date);
    return Task.CompletedTask;
  }
}
