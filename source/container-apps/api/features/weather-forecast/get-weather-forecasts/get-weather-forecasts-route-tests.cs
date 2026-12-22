#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/api/projects/api-contracts/api-contracts.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211

#region Purpose
// Host-free proof that GetWeatherForecasts omits a null Days query and formats a present value with invariant digits.
#endregion

#region Design
// ar-EG is the probe: its default integer format uses Eastern Arabic digits, so a culture-sensitive
// ToString would not be ASCII. de-DE covers a second current culture. The original culture is
// restored in finally because CurrentCulture is thread state.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.WeatherForecasts
{

  using System.Globalization;
  using System.Threading.Tasks;
  using Shouldly;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Contracts")]
  internal class GetWeatherForecastsRoute_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<GetWeatherForecastsRoute_Given_>();

    public static Task Null_Days_Omits_The_Query()
    {
      GetWeatherForecasts.Query query = new();

      query.GetRouteWithQueryString().ShouldBe("api/weather-forecasts");
      return Task.CompletedTask;
    }

    public static Task Present_Days_Uses_Invariant_Digits_Under_Other_Cultures()
    {
      CultureInfo originalCultureInfo = CultureInfo.CurrentCulture;
      try
      {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-EG");
        GetWeatherForecasts.Query arabicQuery = new() { Days = 10 };
        arabicQuery.GetRouteWithQueryString().ShouldBe("api/weather-forecasts?Days=10");
        GetWeatherForecasts.Query negativeQuery = new() { Days = -3 };
        negativeQuery.GetRouteWithQueryString().ShouldBe("api/weather-forecasts?Days=-3");

        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        GetWeatherForecasts.Query germanQuery = new() { Days = 1 };
        germanQuery.GetRouteWithQueryString().ShouldBe("api/weather-forecasts?Days=1");
      }
      finally
      {
        CultureInfo.CurrentCulture = originalCultureInfo;
      }

      return Task.CompletedTask;
    }
  }
}
