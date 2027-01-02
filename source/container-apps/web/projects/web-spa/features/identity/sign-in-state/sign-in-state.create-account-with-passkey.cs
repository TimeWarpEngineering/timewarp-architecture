#region Purpose
// CreateAccountWithPasskey: mint a new principal with a passkey, then go to the return URL or Settings (Login) or stay (Passkeys demo).
#endregion

#region Design
// Registration mints a NEW principal and session. ReturnPath set: navigate to its safe form,
// except home ("/"), which becomes /Settings so the new account lands on its passkey list
// (literal path: Settings is another slice). ReturnPath StayOnPage (empty): stay and publish "Passkey registered."
// (Developer demo), which then sequences FetchCredentials + SetPendingNickname from
// LastRegisteredCredentialId / LastRegisteredProviderLabel — handlers do not dispatch.
// Task 350: the ReturnPath navigation is forceLoad. The session cookie was issued to the browser
// (PasskeyCeremonyClient completes through the browser), but an InteractiveServer circuit keeps the
// principal it started with; a full load starts a request (and circuit) that carries the cookie.
// Task 551: a typed browser failure (PasskeyCeremonyFailure) routes through
// PasskeyCeremonyFailureReporting to tag the action span, emit one warning log, and publish the
// plain-language notification for the DOMException name.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

partial class SignInState
{
  public static class CreateAccountWithPasskeyActionSet
  {
    [TrackAction]
    public sealed class Action : IBaseAction
    {
      public Action(string returnPath)
      {
        ReturnPath = returnPath;
      }

      public string ReturnPath { get; }
      internal CompletePasskeyRegistration.Response? CeremonyResponse { get; set; }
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
      internal const string PostCreateDestination = "/Settings";

      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        action.CeremonyResponse = null;
        SignInState.CeremonyFailed = false;
        OneOf<CompletePasskeyRegistration.Response, SharedProblemDetails, PasskeyCeremonyFailure> result =
          await passkeyCeremonyClient.RegisterAsync(cancellationToken, notifySession: action.ReturnPath.Length > 0);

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
            PasskeyCeremonyKind.CreateAccount,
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

        CompletePasskeyRegistration.Response response = result.AsT0;
        SignInState.IsAuthenticated = true;
        SignInState.LastRegisteredCredentialId = response.CredentialId;
        SignInState.LastRegisteredProviderLabel = response.ProviderLabel;

        string destination = LoginPage.GetSafeReturnUrl(action.ReturnPath);
        navigationManager.NavigateTo(NavigationMatch.AppPath(navigationManager, destination == "/" ? PostCreateDestination : destination), forceLoad: true);
      }
    }
  }
}
