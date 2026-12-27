#region Purpose
// Finish StayOnPage sign-in and registration after action tracking has removed the ceremony.
#endregion

#region Design
// The session listener resets the store when the principal changes. Resetting inside the
// tracked handler loses its matching start record. Carry only a successful ceremony response
// to this notification, then write the outcome into the new store before the page continues.
// The original state's cancellation token expires on reset, so it cannot publish the outcome.
// Every action publishes this notification. Only a completed ceremony requires a session provider.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

partial class SignInState
{
  internal sealed class CeremonyCompletedHandler(
    IStore store,
    IServiceProvider serviceProvider,
    IPublisher<ClientPipeline> publisher) : INotificationHandler<PostPipelineNotification>
  {
    public async ValueTask Handle(PostPipelineNotification postPipelineNotification, CancellationToken cancellationToken)
    {
      switch (postPipelineNotification.Request)
      {
        case SignInWithPasskeyActionSet.Action { CeremonyResponse: { } authenticationResponse }:
          await FinishAsync(authenticationResponse.PrincipalId, null);
          break;
        case CreateAccountWithPasskeyActionSet.Action { CeremonyResponse: { } registrationResponse }:
          await FinishAsync(registrationResponse.PrincipalId, registrationResponse);
          break;
      }
    }

    private async Task FinishAsync(PrincipalId principalId, CompletePasskeyRegistration.Response? registrationResponse)
    {
      if (serviceProvider.GetRequiredService<AuthenticationStateProvider>() is IdentitySessionAuthenticationStateProvider identitySessionAuthenticationStateProvider)
      {
        await identitySessionAuthenticationStateProvider.NotifyCeremonyCompletedAsync();
      }

      SignInState signInState = store.GetState<SignInState>();
      signInState.IsAuthenticated = true;
      signInState.LastRegisteredCredentialId = registrationResponse?.CredentialId;
      signInState.LastRegisteredProviderLabel = registrationResponse?.ProviderLabel;
      string title = registrationResponse is null ? "Authenticated." : "Passkey registered.";
      await publisher.Publish(
        new OutcomeNotification(MessageBarIntent.Success, title, $"PrincipalId: {principalId}"),
        CancellationToken.None);
    }
  }
}
