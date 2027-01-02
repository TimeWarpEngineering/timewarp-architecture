#region Purpose
// SignInWithPasskey: run the discoverable passkey authentication ceremony, then go to the return URL (Login) or stay (Passkeys demo).
#endregion

#region Design
// PasskeyCeremonyClient runs the ceremony and normally notifies the session provider on
// success before navigation to the safe return path. StayOnPage passes notifySession: false.
// CeremonyCompletedHandler notifies the provider after action tracking ends, then publishes
// "Authenticated." in the store for the current principal.
// A problem from either HTTP leg publishes ProblemDetailsNotification; a typed browser failure
// (PasskeyCeremonyFailure) routes through PasskeyCeremonyFailureReporting to tag the action span,
// emit one warning log, and publish the plain-language notification for the DOMException name
// (task 551). Mock mode has no ceremony mock factories, so the 501 problem reaches the shell
// region the same way.
// Task 350: the ReturnPath navigation is forceLoad so a new request (and circuit) carries the session
// cookie the browser just received — see PasskeyCeremonyClient's Design region.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

partial class SignInState
{
  public static class SignInWithPasskeyActionSet
  {
    [TrackAction]
    public sealed class Action : IBaseAction
    {
      public Action(string returnPath)
      {
        ReturnPath = returnPath;
      }

      public string ReturnPath { get; }
      internal CompletePasskeyAuthentication.Response? CeremonyResponse { get; set; }
    }

    internal sealed class Handler
    (
      IStore store,
      PasskeyCeremonyClient passkeyCeremonyClient,
      NavigationManager navigationManager,
      IPublisher<ClientPipeline> publisher,
      ILogger<Handler> logger
    ) : BaseHandler<Action>(store)
    {
      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        action.CeremonyResponse = null;
        SignInState.CeremonyFailed = false;
        OneOf<CompletePasskeyAuthentication.Response, SharedProblemDetails, PasskeyCeremonyFailure> result =
          await passkeyCeremonyClient.AuthenticateAsync(cancellationToken, notifySession: action.ReturnPath.Length > 0);

        if (result.IsT1)
        {
          SignInState.CeremonyFailed = true;
          await publisher.Publish(new ProblemDetailsNotification(result.AsT1), cancellationToken);
          return;
        }

        if (result.IsT2)
        {
          SignInState.CeremonyFailed = true;
          await PasskeyCeremonyFailureReporting.ReportAsync
          (
            PasskeyCeremonyKind.SignIn,
            result.AsT2,
            logger,
            publisher,
            cancellationToken
          );
          return;
        }

        if (action.ReturnPath.Length == 0)
        {
          action.CeremonyResponse = result.AsT0;
          return;
        }

        SignInState.IsAuthenticated = true;
        navigationManager.NavigateTo(NavigationMatch.AppPath(navigationManager, LoginPage.GetSafeReturnUrl(action.ReturnPath)), forceLoad: true);
      }
    }
  }
}
