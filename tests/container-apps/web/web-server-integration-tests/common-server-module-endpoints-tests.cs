#region Purpose
// CommonServerModule maps no configuration dump, even when the host runs in Development.
#endregion

#region Design
// A tiny UseTestServer host, not the full web graph, so the test needs no Docker. The host runs
// in Development because that is where the removed route used to be mapped. The only shared
// call is CommonServerModule.ConfigureEndpoints, the hook api-server and web-server invoke.
#endregion

namespace CommonServerModuleEndpoints_;

[TestTag("Security")]
internal class ConfigureEndpoints_Given_Development_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ConfigureEndpoints_Given_Development_>();

  public static async Task DebugConfig_Should_Return_NotFound()
  {
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder
    (
      new WebApplicationOptions
      {
        EnvironmentName = Environments.Development,
      }
    );
    webApplicationBuilder.WebHost.UseTestServer();
    WebApplication webApplication = webApplicationBuilder.Build();
    webApplication.Environment.IsDevelopment().ShouldBeTrue();
    CommonServerModule.ConfigureEndpoints(webApplication);
    await webApplication.StartAsync();
    try
    {
      using HttpClient httpClient = webApplication.GetTestClient();
      using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("/api/debug-config");

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
    finally
    {
      await webApplication.DisposeAsync();
    }
  }
}
