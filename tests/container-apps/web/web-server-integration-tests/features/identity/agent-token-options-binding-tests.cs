#region Purpose
// AddFluentValidatedOptions binds configuration by the options TYPE NAME
// ("AgentTokenOptions") absent a [ConfigurationKey] attribute. This test fails if the appsettings
// section name ever drifts from that, because the test appsettings.web-server.test.json's
// AgentTokenOptions:TokenLifetimeMinutes value (20) differs from AgentTokenOptions's C#
// property-initializer default (15), so a defaults-mask-the-bug scenario cannot recur undetected.
#endregion

namespace AgentTokenOptionsBinding_;

internal class Returns_
{

  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Returns_>();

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

  public static Task ConfiguredValue_Given_AppSettings_Overrides_The_CSharp_Default()

  {
    IOptions<AgentTokenOptions> options =
      WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IOptions<AgentTokenOptions>>();

    options.Value.TokenLifetimeMinutes.ShouldBe(20);

    return Task.CompletedTask;

  }

}
