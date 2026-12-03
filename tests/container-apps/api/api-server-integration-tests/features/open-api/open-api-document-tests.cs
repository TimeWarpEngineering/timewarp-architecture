#region Purpose
// Host-level guard: Development api-server serves /openapi/v1.json with feature tags for Scalar.
#endregion

#region Design
// Closed-box lane (task 145-005): Aspire-launched api-server rather than in-process
// ApiTestServerApplication — the test process used to load web-server via timewarp-testing, and
// FastEndpoints endpoint discovery can see web types in the same AppDomain, polluting an
// in-process document. Aspire runs api-server as its own process. SetupOnce owns the
// DistributedApplication (145-003 Jaribu shape). ASPNETCORE_ENVIRONMENT is Development under
// the testing AppHost so CommonServerModule.UseScalarApiReference maps /openapi/{doc}.json.
// Asserts HTTP 200 and that at least one operation carries the generator-emitted feature tag
// (namespace leaf …Features.WeatherForecasts → "WeatherForecasts"). The same host serves
// the Scalar UI at /scalar/v1, which points at that document.
#endregion

namespace OpenApiDocument_;

using System.Text.Json;
using AspireConstants = TimeWarp.Architecture.Aspire.Constants;

[TestTag("Integration")]
internal class OpenApiDocument_Given_
{
  private static DistributedApplication? App;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<OpenApiDocument_Given_>();

  public static async Task SetupOnce()
  {
    IDistributedApplicationTestingBuilder appHost =
      await ClosedBoxAppHost.CreateAsync();

    App = await appHost.BuildAsync();
    await App.StartAsync();

    using CancellationTokenSource cts = new(TimeSpan.FromMinutes(2));
    await App.ResourceNotifications.WaitForResourceHealthyAsync(
      AspireConstants.ApiServerProjectResourceName,
      cts.Token);
  }

  public static async Task CleanUpOnce()
  {
    if (App is not null)
    {
      await App.DisposeAsync();
      App = null;
    }
  }

  public static async Task OpenApi_V1_Document_Should_Include_WeatherForecasts_Feature_Tag()
  {
    using HttpClient httpClient = App!.CreateHttpClient(AspireConstants.ApiServerProjectResourceName);

    HttpResponseMessage response = await httpClient.GetAsync("/openapi/v1.json");

    response.StatusCode.ShouldBe(HttpStatusCode.OK);

    string json = await response.Content.ReadAsStringAsync();
    using JsonDocument document = JsonDocument.Parse(json);

    bool hasWeatherForecastsTag = false;
    if (document.RootElement.TryGetProperty("paths", out JsonElement paths))
    {
      foreach (JsonProperty path in paths.EnumerateObject())
      {
        foreach (JsonProperty operation in path.Value.EnumerateObject())
        {
          if (!operation.Value.TryGetProperty("tags", out JsonElement tags))
          {
            continue;
          }

          foreach (JsonElement tag in tags.EnumerateArray())
          {
            if (tag.GetString() == "WeatherForecasts")
            {
              hasWeatherForecastsTag = true;
              break;
            }
          }

          if (hasWeatherForecastsTag)
          {
            break;
          }
        }

        if (hasWeatherForecastsTag)
        {
          break;
        }
      }
    }

    hasWeatherForecastsTag.ShouldBeTrue(
      "OpenAPI document should tag at least one operation with WeatherForecasts (generator Description.WithTags from …Features.WeatherForecasts).");
  }

  public static async Task Scalar_Ui_Should_Point_At_The_Document()
  {
    using HttpClient httpClient = App!.CreateHttpClient(AspireConstants.ApiServerProjectResourceName);

    HttpResponseMessage response = await httpClient.GetAsync("/scalar/v1");

    response.StatusCode.ShouldBe(HttpStatusCode.OK);
    string html = await response.Content.ReadAsStringAsync();
    html.ShouldContain("openapi/v1.json");
  }
}
