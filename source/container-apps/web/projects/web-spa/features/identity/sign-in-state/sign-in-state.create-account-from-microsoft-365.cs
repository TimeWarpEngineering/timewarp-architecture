#region Purpose
// CreateAccountFromMicrosoft365: turn the parked Microsoft 365 sign-in into a new account, then go to its destination.
#endregion

#region Design
// CompleteEntraBootstrapCreate issues the session cookie and clears the parked choice cookie, so it
// runs through PasskeyCeremonyClient.CompleteEntraChoiceCreateAsync: the browser sends the request
// and stores both Set-Cookie headers (task 350; under InteractiveServer IWebServerApiService is a
// server-side self-call). The navigation is forceLoad so the next request carries the session, the
// same as the already-have path. A problem whose title or detail says "expired" flips
// Microsoft365ChoiceValid to false so the page offers the sign-in again; every problem also goes to
// the shell region.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

partial class SignInState
{
  public static class CreateAccountFromMicrosoft365ActionSet
  {
    [TrackAction]
    [CommandPaletteOptOut("Microsoft 365 sign-in ceremony choice; only valid on the choice page mid-ceremony.")]
    public sealed class Action : IBaseAction;

    internal sealed class Handler
    (
      IStore store,
      PasskeyCeremonyClient passkeyCeremonyClient,
      NavigationManager navigationManager,
      IPublisher<ClientPipeline> publisher
    ) : BaseHandler<Action>(store)
    {
      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        SignInState.CeremonyFailed = false;
        try
        {
          OneOf<CompleteEntraBootstrapCreate.Response, SharedProblemDetails> result =
            await passkeyCeremonyClient.CompleteEntraChoiceCreateAsync(cancellationToken);

          if (result.IsT1)
          {
            await SignInState.FailMicrosoft365ChoiceAsync(result.AsT1, publisher, cancellationToken);
            return;
          }

          SignInState.IsAuthenticated = true;
          navigationManager.NavigateTo(NavigationMatch.AppPath(navigationManager, LoginPage.GetSafeReturnUrl(result.AsT0.Destination)), forceLoad: true);
        }
        catch (JSException)
        {
          SignInState.CeremonyFailed = true;
          await publisher.Publish
          (
            new OutcomeNotification
            (
              MessageBarIntent.Error,
              "The browser could not complete the sign-in request",
              "The browser could not finish signing in. Check your connection and try again."
            ),
            cancellationToken
          );
        }
      }
    }
  }

  private async Task FailMicrosoft365ChoiceAsync
  (
    SharedProblemDetails sharedProblemDetails,
    IPublisher<ClientPipeline> publisher,
    CancellationToken cancellationToken
  )
  {
    CeremonyFailed = true;
    if (IsExpired(sharedProblemDetails))
    {
      Microsoft365ChoiceValid = false;
    }

    await publisher.Publish(new ProblemDetailsNotification(sharedProblemDetails), cancellationToken);
  }

  internal static bool IsExpired(SharedProblemDetails sharedProblemDetails) =>
    (sharedProblemDetails.Detail ?? string.Empty).Contains("expired", StringComparison.OrdinalIgnoreCase)
    || (sharedProblemDetails.Title ?? string.Empty).Contains("expired", StringComparison.OrdinalIgnoreCase);
}
