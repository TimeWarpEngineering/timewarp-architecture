#region Purpose
// Track-event endpoint returns success for a named event and a validation error otherwise.
#endregion

namespace TrackEventEndpoint_;

using static TimeWarp.Architecture.Features.Analytics.TrackEvent;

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

  private static Command CreateValidCommand() => new() { EventName = "MyEvent" };

  public static async Task Ok_Given_SomeEvent()
  {

    Command command = CreateValidCommand();

    OneOf<Response, SharedProblemDetails> result = await WebTestServerApplication.Send(command);

    ValidateResult(result);
  }

  public static async Task ValidationError()
  {

    Command command = CreateValidCommand();

    command.EventName = "";

    await WebTestServerApplication.ConfirmEndpointValidationError<Response>(command, nameof(command.EventName));
  }

  private static void ValidateResult(OneOf<Response, SharedProblemDetails> result)
  {
    result.Switch
    (
      response => response.ShouldNotBeNull(),
      sharedProblemDetails => sharedProblemDetails.ShouldBeNull("The SignIn handler returned SharedProblemDetails instead of a successful response.")
    );
  }

}
