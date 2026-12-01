#region Purpose
// SignInWithPasskey: run the discoverable passkey authentication ceremony, then go to the return URL (Login) or stay (Passkeys demo).
#endregion

#region Design
// PasskeyCeremonyClient owns the start → browser → complete mapping and notifies the identity
// session auth state provider on success. ReturnPath set: navigate to its safe form (Login).
// ReturnPath StayOnPage (empty): stay and publish "Authenticated." (the Developer ceremony demo).
// A problem from either HTTP leg publishes ProblemDetailsNotification; a typed browser failure
// (PasskeyCeremonyFailure) routes through PasskeyCeremonyFailureReporting to tag the action span,
// emit one warning log, and publish the plain-language notification for the DOMException name
// (task 551). Mock mode has no ceremony mock factories, so the 501 problem reaches the shell
// region the same way.
// Task 350: the ReturnPath navigation is forceLoad so a new request (and circuit) carries the session
// cookie the browser just received — see PasskeyCeremonyClient's Design region.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

using Microsoft.AspNetCore.Components;
using TimeWarp.Architecture.Services;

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

      /// <summary>Where to go after sign-in; <see cref="StayOnPage"/> stays on the current page.</summary>
      public string ReturnPath { get; }
    }

    internal sealed class Handler
    (
      IStore store,
      PasskeyCeremonyClient ceremony,
      NavigationManager navigationManager,
      IPublisher<ClientPipeline> publisher,
      ILogger<Handler> logger
    ) : BaseHandler<Action>(store)
    {
      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        SignInState.CeremonyFailed = false;
        OneOf<CompletePasskeyAuthentication.Response, SharedProblemDetails, PasskeyCeremonyFailure> result =
          await ceremony.AuthenticateAsync(cancellationToken);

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

        SignInState.IsAuthenticated = true;
        if (action.ReturnPath.Length > 0)
        {
          navigationManager.NavigateTo(LoginPage.GetSafeReturnUrl(action.ReturnPath), forceLoad: true);
          return;
        }

        await publisher.Publish
        (
          new OutcomeNotification(MessageBarIntent.Success, "Authenticated.", $"PrincipalId: {result.AsT0.PrincipalId}"),
          cancellationToken
        );
      }
    }
  }
}
