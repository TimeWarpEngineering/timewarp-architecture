#region Purpose
// A second passkey sign-in on the same page must discard the previous principal's caches and Ask transcript.
#endregion

namespace SignInState_;

internal partial class SignInActions_Should_
{
  public static async Task StayOnPage_Drops_The_Previous_Principals_Data()
  {
    using SignInSpa signInSpa = new(sessionProvider: true);
    using SpaTestScope spaTestScope = SpaTestScope.Create(signInSpa);
    PrincipalId firstPrincipalId = PrincipalId.New();
    PrincipalId secondPrincipalId = PrincipalId.New();
    PrincipalId currentPrincipalId = firstPrincipalId;
    signInSpa.ScriptedApiService.Answer<GetCurrentSession.Query>(_ => new GetCurrentSession.Response(true, currentPrincipalId));
    signInSpa.ScriptedApiService.Answer<StartPasskeyAuthentication.Command>(_ => new StartPasskeyAuthentication.Response("{}"));
    signInSpa.BrowserFetchScript.Answer<CompletePasskeyAuthentication.Command>(new CompletePasskeyAuthentication.Response(secondPrincipalId));
    SharedProblemDetails unavailableSharedProblemDetails = new() { Status = 503, Title = "Unavailable" };
    signInSpa.ScriptedApiService.Problem<GetProfile.Query>(unavailableSharedProblemDetails);
    signInSpa.ScriptedApiService.Problem<GetCredentials.Query>(unavailableSharedProblemDetails);
    signInSpa.ScriptedApiService.Problem<GetSiteSettings.Query>(unavailableSharedProblemDetails);
    signInSpa.ScriptedApiService.Problem<GetSignInMethods.Query>(unavailableSharedProblemDetails);
    signInSpa.ScriptedApiService.Problem<GetAgentChatConfiguration.Query>(unavailableSharedProblemDetails);
    signInSpa.ScriptedApiService.Problem<GetAssistantIdentity.Query>(unavailableSharedProblemDetails);

    await using InteractiveHtmlRenderer interactiveHtmlRenderer = new(spaTestScope.ServiceProvider, spaTestScope.ServiceProvider.GetRequiredService<ILoggerFactory>());
    await interactiveHtmlRenderer.Dispatcher.InvokeAsync(async () =>
    {
      await interactiveHtmlRenderer.BeginRenderingComponent(typeof(AuthenticationStateListener), ParameterView.Empty).QuiescenceTask;
      IStore store = spaTestScope.Store;
      store.GetState<AskReferenceState>().SessionPrincipalId.ShouldBe(firstPrincipalId.ToString());
      await spaTestScope.Send(new PrincipalState.SetSearchActionSet.Action("first@example.test"));
      Type[] caches =
      [
#if postgres
        typeof(FeedbackState), typeof(FeedbackAdminState),
#endif
        typeof(AgentLinksState), typeof(RoleState), typeof(ChatTargetState), typeof(UserChatTargetState), typeof(ScreenshotState)
      ];
      Dictionary<Type, IState> previous = caches.ToDictionary(type => type, type => store.GetState(type));
      AskConversationThreads askConversationThreads = spaTestScope.ServiceProvider.GetRequiredService<AskConversationThreads>();
      AskConversationThread askConversationThread = askConversationThreads.For(store.GetState<AgentSurfaceState>().ConversationGeneration);
      ((IdentitySessionAuthenticationStateProvider)spaTestScope.ServiceProvider.GetRequiredService<AuthenticationStateProvider>()).NotifySessionChanged();
      store.GetState<PrincipalState>().Search.ShouldBe("first@example.test");
      async Task<GetCurrentSession.Response> ReadSessionAsync()
      {
        await Task.Yield();
        return new GetCurrentSession.Response(true, currentPrincipalId);
      }

      signInSpa.ScriptedApiService.Answer<GetCurrentSession.Query>(_ => ReadSessionAsync());
      currentPrincipalId = secondPrincipalId;
      await spaTestScope.Send(new SignInState.SignInWithPasskeyActionSet.Action(SignInState.StayOnPage));

      store.GetState<NotificationState>().Messages.ShouldNotContain(notificationMessage => notificationMessage.Title == "NoElements");
      signInSpa.Navigations(spaTestScope).ShouldBeEmpty();
      store.GetState<AskReferenceState>().SessionPrincipalId.ShouldBe(secondPrincipalId.ToString());
      store.GetState<SignInState>().IsAuthenticated.ShouldBe(true);
      store.GetState<NotificationState>().Messages.ShouldContain(notificationMessage => notificationMessage.Title == "Authenticated.");
      store.GetState<PrincipalState>().Search.ShouldBeNull();
      foreach (Type cacheType in caches)
      {
        store.GetState(cacheType).ShouldNotBeSameAs(previous[cacheType]);
      }

      askConversationThreads.For(store.GetState<AgentSurfaceState>().ConversationGeneration).ShouldNotBeSameAs(askConversationThread);

      currentPrincipalId = PrincipalId.New();
      CredentialId credentialId = CredentialId.New();
      signInSpa.ScriptedApiService.Answer<StartPasskeyRegistration.Command>(_ => new StartPasskeyRegistration.Response("{}"));
      signInSpa.BrowserFetchScript.Answer<CompletePasskeyRegistration.Command>(
        new CompletePasskeyRegistration.Response(currentPrincipalId, credentialId, "Test Provider"));
      await spaTestScope.Send(new SignInState.CreateAccountWithPasskeyActionSet.Action(SignInState.StayOnPage));
      store.GetState<AskReferenceState>().SessionPrincipalId.ShouldBe(currentPrincipalId.ToString());
      SignInState signInState = store.GetState<SignInState>();
      signInState.LastRegisteredCredentialId.ShouldBe(credentialId);
      await spaTestScope.Send(new CredentialsState.FetchCredentialsActionSet.Action());
      await spaTestScope.Send(new CredentialsState.SetPendingNicknameActionSet.Action(
        signInState.LastRegisteredCredentialId!.Value, signInState.LastRegisteredProviderLabel!));
      store.GetState<CredentialsState>().PendingListRenameCredentialId.ShouldBe(credentialId);
      store.GetState<CredentialsState>().PendingNicknameDefault.ShouldBe("Test Provider");
      store.GetState<NotificationState>().Messages.ShouldContain(notificationMessage => notificationMessage.Title == "Passkey registered.");
      store.GetState<NotificationState>().Messages.ShouldNotContain(notificationMessage => notificationMessage.Title == "NoElements");
      signInSpa.Navigations(spaTestScope).ShouldBeEmpty();
    });
  }
}
