#region Purpose
// Host-level guard: Development api-server serves /openapi/v1.json with feature tags for Scalar.
#endregion

#region Design
// Closed-box lane: Aspire-launched api-server rather than in-process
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

using AspireConstants = TimeWarp.Architecture.Aspire.Constants;

[TestTag("Integration")]
internal class OpenApiDocument_Given_
{
  private static DistributedApplication? DistributedApplication;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<OpenApiDocument_Given_>();

  public static async Task SetupOnce()
  {
    IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
      await ClosedBoxAppHost.CreateAsync();

    DistributedApplication = await appHostDistributedApplicationTestingBuilder.BuildAsync();
    await DistributedApplication.StartAsync();

    using CancellationTokenSource cancellationTokenSource = new(TimeSpan.FromMinutes(2));
    await DistributedApplication.ResourceNotifications.WaitForResourceHealthyAsync(
      AspireConstants.ApiServerProjectResourceName,
      cancellationTokenSource.Token);
  }

  public static async Task CleanUpOnce()
  {
    if (DistributedApplication is not null)
    {
      await DistributedApplication.DisposeAsync();
      DistributedApplication = null;
    }
  }

  public static async Task OpenApi_V1_Document_Should_Include_WeatherForecasts_Feature_Tag()
  {
    using HttpClient httpClient = DistributedApplication!.CreateHttpClient(AspireConstants.ApiServerProjectResourceName);

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("/openapi/v1.json");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);

    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    using JsonDocument jsonDocument = JsonDocument.Parse(json);

    bool hasWeatherForecastsTag = false;
    if (jsonDocument.RootElement.TryGetProperty("paths", out JsonElement paths))
    {
      foreach (JsonProperty pathJsonProperty in paths.EnumerateObject())
      {
        foreach (JsonProperty operationJsonProperty in pathJsonProperty.Value.EnumerateObject())
        {
          if (!operationJsonProperty.Value.TryGetProperty("tags", out JsonElement tags))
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
    using HttpClient httpClient = DistributedApplication!.CreateHttpClient(AspireConstants.ApiServerProjectResourceName);

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("/scalar/v1");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string html = await httpResponseMessage.Content.ReadAsStringAsync();
    html.ShouldContain("openapi/v1.json");
  }
}
