#region Purpose
// UseExistingAccountForMicrosoft365: prove an existing account with a passkey, attach the parked Microsoft 365 sign-in to it, then go to its destination.
#endregion

#region Design
// PasskeyCeremonyClient.CompleteEntraChoiceExistingAsync runs StartPasskeyAuthentication →
// browser assertion → CompleteEntraBootstrapExisting, so the Entra attach and the session happen
// together, and notifies the identity-session auth state provider on success. API problems follow
// CreateAccountFromMicrosoft365 (expired flips Microsoft365ChoiceValid); a typed browser failure
// (PasskeyCeremonyFailure) routes through PasskeyCeremonyFailureReporting (task 551).
// Task 350: the completion goes out from the browser (the session cookie lands there) and the
// navigation is forceLoad so the next request carries it.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

using Microsoft.AspNetCore.Components;
using TimeWarp.Architecture.Services;

partial class SignInState
{
  public static class UseExistingAccountForMicrosoft365ActionSet
  {
    [TrackAction]
    [CommandPaletteOptOut("Microsoft 365 sign-in ceremony choice; only valid on the choice page mid-ceremony.")]
    public sealed class Action : IBaseAction;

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
        OneOf<CompleteEntraBootstrapExisting.Response, SharedProblemDetails, PasskeyCeremonyFailure> result =
          await ceremony.CompleteEntraChoiceExistingAsync(cancellationToken);

        if (result.IsT1)
        {
          await SignInState.FailMicrosoft365ChoiceAsync(result.AsT1, publisher, cancellationToken);
          return;
        }

        if (result.IsT2)
        {
          SignInState.CeremonyFailed = true;
          await PasskeyCeremonyFailureReporting.ReportAsync
          (
            PasskeyCeremonyKind.UseExistingAccountForMicrosoft365,
            result.AsT2,
            logger,
            publisher,
            cancellationToken
          );
          return;
        }

        SignInState.IsAuthenticated = true;
        navigationManager.NavigateTo(LoginPage.GetSafeReturnUrl(result.AsT0.Destination), forceLoad: true);
      }
    }
  }
}
