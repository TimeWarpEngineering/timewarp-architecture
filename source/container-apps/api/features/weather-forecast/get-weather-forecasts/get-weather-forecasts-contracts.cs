#region Purpose
// Endpoint-centric contract for the sample weather-forecast query.
#endregion

#region Design
// The template's reference contract: nested Query/Response/Validator with [ApiRoute] feeding the
// FastEndpoint source generator, so no hand-written endpoint class exists.
// IQueryStringRouteProvider is implemented because GET carries its parameters in the query
// string; clients build the URL from the contract instead of duplicating the route.
// [Operation] Description is the OpenAPI summary; a property's [Description] is its schema text.
// TWeatherForecast guards its invariants in the constructor so an invalid forecast cannot be
// constructed.
// [EndpointAllowAnonymous]: public demo data, no security surface — the template's
// canonical "hello world" style reference contract is meant to be reachable with zero setup.
// Days is optional. A null value is omitted, and an empty query drops the question mark, so the
// route stays canonical. A present value is formatted with CultureInfo.InvariantCulture so the
// route digits do not follow the current culture.
#endregion

namespace TimeWarp.Architecture.Features.WeatherForecasts;

[ApiEndpoint]
[EndpointAllowAnonymous("Public demo data with no security surface; the template's reference contract is meant to be reachable with zero setup.")]
public static partial class GetWeatherForecasts
{
  [ApiRoute("api/weather-forecasts", HttpVerb.Get)]
  [Operation("weather-forecasts.list", Description = "List sample weather forecasts for the next several days.", Group = "weather-forecast")]
  public sealed partial class Query : IQuery<OneOf<Response, SharedProblemDetails>>, IQueryStringRouteProvider,
    IApiRequest
  {
    public int? Days { get; set; }

    public string GetRouteWithQueryString()
    {
      NameValueCollection parametersNameValueCollection = new();
      if (Days is int days)
      {
        parametersNameValueCollection.Add(nameof(Days), days.ToString(System.Globalization.CultureInfo.InvariantCulture));
      }

      string queryString = this.GetQueryString(parametersNameValueCollection);
      return queryString.Length == 0 ? GetRoute() : $"{GetRoute()}?{queryString}";
    }
  }

  public sealed class Response(IEnumerable<TWeatherForecast> WeatherForecasts) : BaseResponse
  {
    public IEnumerable<TWeatherForecast> WeatherForecasts { get; init; } = WeatherForecasts;
  }

  public sealed class TWeatherForecast : ICloneable
  {
    public object Clone() => this;

    public DateTime Date { get; }

    public string Summary { get; }

    public int TemperatureC { get; }

    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);

    public TWeatherForecast(DateTime date, string summary, int temperatureC)
    {
      Date = Guard.Against.NullOrOutOfSQLDateRange(date);
      Summary = Guard.Against.NullOrWhiteSpace(summary);
      TemperatureC = temperatureC;
    }
  }

  public sealed class Validator : AbstractValidator<Query>
  {
    public Validator()
    {
      RuleFor(query => query.Days)
        .GreaterThanOrEqualTo(1)
        .WithMessage("Days must be greater than or equal to 1");
    }
  }
}
