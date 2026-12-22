#region Purpose
// Handler-level test: a valid CreateRole command produces a Response with a real role id.
#endregion

namespace CreateRoleHandler_;

using static TimeWarp.Architecture.Features.Admin.Roles.CreateRole;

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

  private static Command CreateValidCommand() => new()
  {
    Name = "Dispatcher",
    Description = "Schedules and routes work."
  };

  public static async Task Response_With_NonEmpty_RoleId()
  {

    Command command = CreateValidCommand();

    OneOf<Response, SharedProblemDetails> result = await WebTestServerApplication.Send(command);

    result.Switch
    (
      response => response.RoleId.IsEmpty.ShouldBeFalse(),
      sharedProblemDetails => sharedProblemDetails.ShouldBeNull("CreateRole handler returned SharedProblemDetails for a valid command.")
    );
  }

}
