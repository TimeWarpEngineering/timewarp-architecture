#region Purpose
// The in-proc web test server starts.
#endregion

namespace WebTestServerApplication_;

[TestTag("WebTestServerApplication")]
internal class Should
{

  private static HostGraph? HostGraph;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Should>();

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

  public static Task Start_Without_Exception()
  {
    true.ShouldBeTrue();
    return Task.CompletedTask;
  }
}
