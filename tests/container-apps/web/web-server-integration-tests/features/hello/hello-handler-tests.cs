#region Purpose
// Hello handler returns success for a named request on the in-proc web host.
#endregion

namespace Hello_Handler;

using static TimeWarp.Architecture.Features.Hellos.Hello;

internal class Handle_Returns
{

  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Handle_Returns>();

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

  private static Query CreateQuery() => new() { Name = "SomeEvent" };

  public static async Task Ok_Given_Valid_Request()
  {
    OneOf<Response, SharedProblemDetails> result = await WebTestServerApplication.Send(CreateQuery());

    ValidateResult(result);
  }

  private static void ValidateResult(OneOf<Response, SharedProblemDetails> result)
  {
    result.Switch(
        response => response.ShouldNotBeNull(),
        sharedProblemDetails => sharedProblemDetails.ShouldBeNull("The SignIn handler returned SharedProblemDetails instead of a successful response.")
    );
  }

}
