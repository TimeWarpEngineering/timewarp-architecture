#region Purpose
// The sign-in and Microsoft 365 interactions, and the RedirectToLogin auth-gate
// navigation, are TimeWarp.State actions. Each one
// dispatched headless here asserts its effect (navigation target, state change, outcome).
#endregion

#region Design
// C-create in-proc ServiceProvider (same shape as SignOutSpa): a scripted IWebServerApiService
// answers per request type, NavigationManager records every NavigateTo with its forceLoad flag,
// and ISessionStorageService is a FakeItEasy fake. IJSRuntime is BrowserJsRuntime: it answers the
// web-authn.js module's credential exports with canned JSON and its SendJson export with the
// BrowserFetchScript reply for the route, which records each browser request.
// session-issuing completions go out through SendJson, never IWebServerApiService (ScriptedApiService throws on an unscripted
// request, so a completion sent the old way fails the test), and a successful completion navigates
// with forceLoad so the next request carries the new cookie. A failed first leg (Start* problem)
// marks CeremonyFailed, reaches NotificationState, and does not navigate. States are re-read from the
// Store after Send (clone-on-dispatch replaces instances). Fetch actions (session, Microsoft 365
// offered/choice) are covered for their success, problem and throwing reads.
#endregion

namespace SignInState_;

[TestTag("Integration")]
internal partial class SignInActions_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SignInActions_Should_>();

  public static async Task LinkMicrosoft365_ForceLoad_The_Link_Challenge_Back_To_Settings()
  {
    using SignInSpa signInSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(signInSpa);

    await spaTestScope.Send(new CredentialsState.LinkMicrosoft365ActionSet.Action());

    signInSpa.Navigations(spaTestScope).ShouldBe([("/api/identity/entra/challenge?mode=link&returnUrl=%2FSettings", true)]);
  }

  public static async Task SignInWithMicrosoft365_ForceLoad_The_Bootstrap_Challenge_With_A_Safe_Return()
  {
    using SignInSpa signInSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(signInSpa);

    await spaTestScope.Send(new SignInState.SignInWithMicrosoft365ActionSet.Action("/Admin/Roles"));
    await spaTestScope.Send(new SignInState.SignInWithMicrosoft365ActionSet.Action("//evil.example"));

    signInSpa.Navigations(spaTestScope).ShouldBe
    ([
      ("/api/identity/entra/challenge?mode=bootstrap&returnUrl=%2FAdmin%2FRoles", true),
      ("/api/identity/entra/challenge?mode=bootstrap&returnUrl=%2F", true)
    ]);
  }

  public static async Task RedirectToLogin_ForceLoad_Login_With_A_Safe_Return()
  {
    using SignInSpa signInSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(signInSpa);

    await spaTestScope.Send(new SignInState.RedirectToLoginActionSet.Action("/Admin/Roles?tab=2"));
    await spaTestScope.Send(new SignInState.RedirectToLoginActionSet.Action("/"));
    await spaTestScope.Send(new SignInState.RedirectToLoginActionSet.Action("//evil.example"));
    await spaTestScope.Send(new SignInState.RedirectToLoginActionSet.Action("/Login"));

    signInSpa.Navigations(spaTestScope).ShouldBe
    ([
      ("/Login?returnUrl=%2FAdmin%2FRoles%3Ftab%3D2", true),
      ("/Login", true),
      ("/Login", true),
      ("/Login", true)
    ]);
  }

  public static async Task FetchOfferedSignInMethods_Read_The_Server_List_And_Fail_Closed()
  {
    using SignInSpa signInSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(signInSpa);

    spaTestScope.Store.GetState<SignInState>().Microsoft365Offered.ShouldBeNull();
    spaTestScope.Store.GetState<SignInState>().PasskeyOffered.ShouldBeNull();

    signInSpa.ScriptedApiService.Answer<GetSignInMethods.Query>(_ =>
      new GetSignInMethods.Response([SignInMethod.Passkey, SignInMethod.Microsoft365]));
    await spaTestScope.Send(new SignInState.FetchOfferedSignInMethodsActionSet.Action());
    spaTestScope.Store.GetState<SignInState>().Microsoft365Offered.ShouldBe(true);
    spaTestScope.Store.GetState<SignInState>().PasskeyOffered.ShouldBe(true);
    spaTestScope.Store.GetState<SignInState>().PasskeyAudience.ShouldBe(PasskeyAudience.Anyone);

    signInSpa.ScriptedApiService.Answer<GetSignInMethods.Query>(_ => throw new HttpRequestException("BFF down"));
    await spaTestScope.Send(new SignInState.FetchOfferedSignInMethodsActionSet.Action());
    spaTestScope.Store.GetState<SignInState>().OfferedMethods.ShouldBeNull();
    spaTestScope.Store.GetState<SignInState>().Microsoft365Offered.ShouldBeNull();
    spaTestScope.Store.GetState<SignInState>().PasskeyOffered.ShouldBeNull();
    spaTestScope.Store.GetState<SignInState>().OfferedMethodsFailed.ShouldBeTrue();

    signInSpa.ScriptedApiService.Answer<GetSignInMethods.Query>(_ =>
      new GetSignInMethods.Response([SignInMethod.Passkey], passkeyAudience: PasskeyAudience.AdministratorsOnly));
    await spaTestScope.Send(new SignInState.FetchOfferedSignInMethodsActionSet.Action());
    spaTestScope.Store.GetState<SignInState>().OfferedMethodsFailed.ShouldBeFalse();
    spaTestScope.Store.GetState<SignInState>().PasskeyAudience.ShouldBe(PasskeyAudience.AdministratorsOnly);
    spaTestScope.Store.GetState<SignInState>().PasskeyOffered.ShouldBe(true);
    spaTestScope.Store.GetState<SignInState>().Microsoft365Offered.ShouldBe(false);
  }

  public static async Task CreateAccountFromMicrosoft365_Navigate_To_The_Safe_Destination()
  {
    using SignInSpa signInSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(signInSpa);
    signInSpa.BrowserFetchScript.Answer<CompleteEntraBootstrapCreate.Command>
    (
      new CompleteEntraBootstrapCreate.Response(PrincipalId.New(), "/Settings")
    );

    await spaTestScope.Send(new SignInState.CreateAccountFromMicrosoft365ActionSet.Action());

    SignInState signInState = spaTestScope.Store.GetState<SignInState>();
    signInState.CeremonyFailed.ShouldBeFalse();
    signInState.IsAuthenticated.ShouldBe(true);
    signInSpa.Navigations(spaTestScope).ShouldBe([("/Settings", true)]);
    signInSpa.BrowserFetchScript.Sent.ShouldBe([("POST", "http://localhost/api/identity/entra/choice/create")]);
  }

  public static async Task CreateAccountFromMicrosoft365_Mark_The_Choice_Expired_On_An_Expired_Problem()
  {
    using SignInSpa signInSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(signInSpa);
    signInSpa.ScriptedApiService.Answer<GetEntraBootstrapChoice.Query>(_ => new GetEntraBootstrapChoice.Response(valid: true, destination: "/"));
    signInSpa.BrowserFetchScript.Problem<CompleteEntraBootstrapCreate.Command>
    (
      new SharedProblemDetails { Status = 400, Title = "Microsoft 365 sign-in expired" }
    );

    await spaTestScope.Send(new SignInState.FetchMicrosoft365ChoiceActionSet.Action());
    spaTestScope.Store.GetState<SignInState>().Microsoft365ChoiceValid.ShouldBe(true);

    await spaTestScope.Send(new SignInState.CreateAccountFromMicrosoft365ActionSet.Action());

    SignInState signInState = spaTestScope.Store.GetState<SignInState>();
    signInState.CeremonyFailed.ShouldBeTrue();
    signInState.Microsoft365ChoiceValid.ShouldBe(false);
    signInSpa.Navigations(spaTestScope).ShouldBeEmpty();
    spaTestScope.Store.GetState<NotificationState>().Messages
      .ShouldContain(notificationMessage => notificationMessage.Title == "Microsoft 365 sign-in expired");
  }

  public static async Task SignInWithPasskey_Complete_In_The_Browser_And_Force_Load()
  {
    using SignInSpa signInSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(signInSpa);
    signInSpa.ScriptedApiService.Answer<StartPasskeyAuthentication.Command>(_ => new StartPasskeyAuthentication.Response("{}"));
    signInSpa.BrowserFetchScript.Answer<CompletePasskeyAuthentication.Command>(new CompletePasskeyAuthentication.Response(PrincipalId.New()));

    await spaTestScope.Send(new SignInState.SignInWithPasskeyActionSet.Action("/Admin/Roles"));

    SignInState signInState = spaTestScope.Store.GetState<SignInState>();
    signInState.CeremonyFailed.ShouldBeFalse();
    signInState.IsAuthenticated.ShouldBe(true);
    signInSpa.Navigations(spaTestScope).ShouldBe([("/Admin/Roles", true)]);
    signInSpa.BrowserFetchScript.Sent.ShouldBe([("POST", "http://localhost/api/identity/passkey/authenticate")]);
  }

  public static async Task CreateAccountWithPasskey_Complete_In_The_Browser_And_Force_Load()
  {
    using SignInSpa signInSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(signInSpa);
    signInSpa.ScriptedApiService.Answer<StartPasskeyRegistration.Command>(_ => new StartPasskeyRegistration.Response("{}"));
    signInSpa.BrowserFetchScript.Answer<CompletePasskeyRegistration.Command>
    (
      new CompletePasskeyRegistration.Response(PrincipalId.New(), CredentialId.New(), "Test Provider")
    );

    await spaTestScope.Send(new SignInState.CreateAccountWithPasskeyActionSet.Action("/"));

    SignInState signInState = spaTestScope.Store.GetState<SignInState>();
    signInState.CeremonyFailed.ShouldBeFalse();
    signInState.IsAuthenticated.ShouldBe(true);
    signInSpa.Navigations(spaTestScope).ShouldBe([("/Settings", true)]);
    signInSpa.BrowserFetchScript.Sent.ShouldBe([("POST", "http://localhost/api/identity/passkey/register")]);
  }

  public static async Task CreateAccountWithPasskey_Report_A_Problem_From_The_Browser_Completion()
  {
    using SignInSpa signInSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(signInSpa);
    signInSpa.ScriptedApiService.Answer<StartPasskeyRegistration.Command>(_ => new StartPasskeyRegistration.Response("{}"));
    signInSpa.BrowserFetchScript.Problem<CompletePasskeyRegistration.Command>
    (
      new SharedProblemDetails { Status = 409, Title = "Passkey already registered" }
    );

    await spaTestScope.Send(new SignInState.CreateAccountWithPasskeyActionSet.Action("/Settings"));

    spaTestScope.Store.GetState<SignInState>().CeremonyFailed.ShouldBeTrue();
    signInSpa.Navigations(spaTestScope).ShouldBeEmpty();
    spaTestScope.Store.GetState<NotificationState>().Messages
      .ShouldContain(notificationMessage => notificationMessage.Title == "Passkey already registered");
  }

  public static async Task SignInWithPasskey_Report_A_Failed_Ceremony_Without_Navigating()
  {
    using SignInSpa signInSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(signInSpa);
    signInSpa.ScriptedApiService.Problem<StartPasskeyAuthentication.Command>
    (
      new SharedProblemDetails { Status = 501, Title = "Passkey sign-in unavailable" }
    );

    await spaTestScope.Send(new SignInState.SignInWithPasskeyActionSet.Action("/Settings"));

    spaTestScope.Store.GetState<SignInState>().CeremonyFailed.ShouldBeTrue();
    signInSpa.Navigations(spaTestScope).ShouldBeEmpty();
    spaTestScope.Store.GetState<NotificationState>().Messages
      .ShouldContain(notificationMessage => notificationMessage.Title == "Passkey sign-in unavailable");
  }

  public static async Task CreateAccountWithPasskey_Report_A_Failed_Ceremony_Without_Navigating()
  {
    using SignInSpa signInSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(signInSpa);
    signInSpa.ScriptedApiService.Problem<StartPasskeyRegistration.Command>
    (
      new SharedProblemDetails { Status = 501, Title = "Passkey registration unavailable" }
    );

    await spaTestScope.Send(new SignInState.CreateAccountWithPasskeyActionSet.Action("/Settings"));

    spaTestScope.Store.GetState<SignInState>().CeremonyFailed.ShouldBeTrue();
    signInSpa.Navigations(spaTestScope).ShouldBeEmpty();
    spaTestScope.Store.GetState<NotificationState>().Messages
      .ShouldContain(notificationMessage => notificationMessage.Title == "Passkey registration unavailable");
  }

  public static async Task UseExistingAccountForMicrosoft365_Report_A_Failure_Without_Navigating()
  {
    using SignInSpa signInSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(signInSpa);
    signInSpa.ScriptedApiService.Answer<GetEntraBootstrapChoice.Query>(_ => new GetEntraBootstrapChoice.Response(valid: true, destination: "/"));
    signInSpa.ScriptedApiService.Problem<StartPasskeyAuthentication.Command>
    (
      new SharedProblemDetails { Status = 400, Title = "Microsoft 365 sign-in expired" }
    );

    await spaTestScope.Send(new SignInState.FetchMicrosoft365ChoiceActionSet.Action());
    await spaTestScope.Send(new SignInState.UseExistingAccountForMicrosoft365ActionSet.Action());

    SignInState signInState = spaTestScope.Store.GetState<SignInState>();
    signInState.CeremonyFailed.ShouldBeTrue();
    signInState.Microsoft365ChoiceValid.ShouldBe(false);
    signInSpa.Navigations(spaTestScope).ShouldBeEmpty();
    spaTestScope.Store.GetState<NotificationState>().Messages
      .ShouldContain(notificationMessage => notificationMessage.Title == "Microsoft 365 sign-in expired");
  }

  public static async Task FetchSession_Read_The_Session_And_Fail_Closed()
  {
    using SignInSpa signInSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(signInSpa);

    signInSpa.ScriptedApiService.Answer<GetCurrentSession.Query>(_ => new GetCurrentSession.Response(true, PrincipalId.New()));
    await spaTestScope.Send(new SignInState.FetchSessionActionSet.Action());
    spaTestScope.Store.GetState<SignInState>().IsAuthenticated.ShouldBe(true);

    signInSpa.ScriptedApiService.Answer<GetCurrentSession.Query>(_ => new GetCurrentSession.Response(false, null));
    await spaTestScope.Send(new SignInState.FetchSessionActionSet.Action());
    spaTestScope.Store.GetState<SignInState>().IsAuthenticated.ShouldBe(false);

    signInSpa.ScriptedApiService.Problem<GetCurrentSession.Query>(new SharedProblemDetails { Status = 500, Title = "Session unavailable" });
    await spaTestScope.Send(new SignInState.FetchSessionActionSet.Action());
    spaTestScope.Store.GetState<SignInState>().IsAuthenticated.ShouldBeNull();
  }

  public static async Task FetchMicrosoft365Choice_Read_Expired_On_Failure()
  {
    using SignInSpa signInSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(signInSpa);

    signInSpa.ScriptedApiService.Answer<GetEntraBootstrapChoice.Query>(_ => new GetEntraBootstrapChoice.Response(valid: true, destination: "/"));
    await spaTestScope.Send(new SignInState.FetchMicrosoft365ChoiceActionSet.Action());
    spaTestScope.Store.GetState<SignInState>().Microsoft365ChoiceValid.ShouldBe(true);

    signInSpa.ScriptedApiService.Answer<GetEntraBootstrapChoice.Query>(_ => throw new HttpRequestException("BFF down"));
    await spaTestScope.Send(new SignInState.FetchMicrosoft365ChoiceActionSet.Action());
    spaTestScope.Store.GetState<SignInState>().Microsoft365ChoiceValid.ShouldBe(false);
  }

  public static async Task ForgetPasskeySoftPromptLater_Remove_The_Session_Key()
  {
    using SignInSpa signInSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(signInSpa);

    await spaTestScope.Send(new CredentialsState.ForgetPasskeySoftPromptLaterActionSet.Action());

    A.CallTo(() => signInSpa.SessionStorageService.RemoveItemAsync(PasskeySoftPrompt.LaterStorageKey, A<CancellationToken>._))
      .MustHaveHappenedOnceExactly();
  }

  public static async Task DismissPasskeySoftPrompt_Persist_Later_Only_When_Asked()
  {
    using SignInSpa signInSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(signInSpa);

    await spaTestScope.Send(new CredentialsState.DismissPasskeySoftPromptActionSet.Action());
    A.CallTo(signInSpa.SessionStorageService).MustNotHaveHappened();

    await spaTestScope.Send(new CredentialsState.DismissPasskeySoftPromptActionSet.Action(rememberForSession: true));

    spaTestScope.Store.GetState<CredentialsState>().PasskeySoftPromptDismissed.ShouldBeTrue();
    A.CallTo(() => signInSpa.SessionStorageService.SetItemAsync(PasskeySoftPrompt.LaterStorageKey, true, A<CancellationToken>._))
      .MustHaveHappenedOnceExactly();
  }

  private sealed class SignInSpa : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; }
    public ScriptedApiService ScriptedApiService { get; } = new();
    public BrowserFetchScript BrowserFetchScript { get; } = new();
    public ISessionStorageService SessionStorageService { get; } = A.Fake<ISessionStorageService>();

    public SignInSpa(bool sessionProvider = false, string baseUri = "http://localhost/")
    {
      ServiceCollection serviceCollection = new();

      serviceCollection.AddLogging();
      serviceCollection.AddWebSpaGeneratedMediator();
      serviceCollection.AddTimeWarpState
      (
        timeWarpStateOptions =>
        {
          timeWarpStateOptions.Assemblies =
          [
            typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly,
            typeof(TimeWarp.State.Plus.AssemblyMarker).Assembly
          ];
        }
      );
      serviceCollection.AddTimeWarpStateBlazor();

      serviceCollection.AddTimeWarpStatePersistence();
      serviceCollection.AddSingleton<TimeWarp.Architecture.Services.IWebServerApiService>(ScriptedApiService);
      if (sessionProvider)
      {
        serviceCollection.AddAuthorizationCore();
        serviceCollection.AddScoped<AuthenticationStateProvider, IdentitySessionAuthenticationStateProvider>();
        serviceCollection.AddScoped<AskConversationThreads>();
      }
      else
      {
        serviceCollection.AddScoped<AuthenticationStateProvider, SignedInAuthenticationStateProvider>();
      }

      serviceCollection.AddSingleton<IJSRuntime>(new BrowserJsRuntime(BrowserFetchScript));
      serviceCollection.Configure<JsonSerializerOptions>(ContractSerializationDefaults.Apply);
      serviceCollection.AddSingleton(SessionStorageService);
      serviceCollection.AddScoped<TimeWarp.Architecture.Services.PasskeyCeremonyClient>();
      serviceCollection.AddScoped<NavigationManager>(_ => new RecordingNavigationManager(baseUri));

      ServiceProvider = serviceCollection.BuildServiceProvider();
    }

    public List<(string Uri, bool ForceLoad)> Navigations(SpaTestScope spaTestScope) =>
      ((RecordingNavigationManager)spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>()).Navigations;

    public void Dispose()
    {
      if (ServiceProvider is IDisposable disposable)
      {
        disposable.Dispose();
      }
    }
  }

  private sealed class ScriptedApiService : TimeWarp.Architecture.Services.IWebServerApiService
  {
    private readonly Dictionary<Type, Func<IApiRequest, object>> Answers = [];

    private static async Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> AwaitResponse<TResponse>(Task<TResponse> pending)
      where TResponse : class => await pending;

    public void Answer<TRequest>(Func<TRequest, object> answer) where TRequest : IApiRequest =>
      Answers[typeof(TRequest)] = apiRequest => answer((TRequest)apiRequest);

    public void Problem<TRequest>(SharedProblemDetails sharedProblemDetails) where TRequest : IApiRequest =>
      Answers[typeof(TRequest)] = _ => sharedProblemDetails;

    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      _ = cancellationToken;
      if (!Answers.TryGetValue(apiRequest.GetType(), out Func<IApiRequest, object>? answer))
      {
        throw new InvalidOperationException($"No scripted response for {apiRequest.GetType()}.");
      }

      return answer(apiRequest) switch
      {
        SharedProblemDetails sharedProblemDetails => Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(sharedProblemDetails),
        Task<TResponse> pending => AwaitResponse(pending),
        TResponse response => Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(response),
        object other => throw new InvalidOperationException($"Scripted {other.GetType()} is not {typeof(TResponse)}."),
        _ => throw new InvalidOperationException("Scripted response was null.")
      };
    }
  }

  private sealed class BrowserFetchScript
  {
    private readonly Dictionary<string, (int Status, string ContentType, string Body)> Replies = [];

    public List<(string Method, string Url)> Sent { get; } = [];

    public void Answer<TRequest>(object response) where TRequest : IApiRequest, new() =>
      Replies[RoutePath<TRequest>()] =
        (200, "application/json; charset=utf-8", JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions));

    public void Problem<TRequest>(SharedProblemDetails sharedProblemDetails) where TRequest : IApiRequest, new() =>
      Replies[RoutePath<TRequest>()] =
        (sharedProblemDetails.Status ?? 400, "application/problem+json", JsonSerializer.Serialize(sharedProblemDetails, ContractSerializationDefaults.JsonSerializerOptions));

    public string Reply(string method, string url)
    {
      Sent.Add((method, url));
      if (!Replies.TryGetValue(new Uri(url).AbsolutePath, out (int Status, string ContentType, string Body) reply))
      {
        throw new InvalidOperationException($"No scripted browser reply for {method} {url}.");
      }

      return JsonSerializer.Serialize(new { status = reply.Status, contentType = reply.ContentType, body = reply.Body });
    }

    private static string RoutePath<TRequest>() where TRequest : IApiRequest, new() =>
      "/" + new TRequest().GetRoute().TrimStart('/');
  }

  private sealed class BrowserJsRuntime(BrowserFetchScript browserFetchScript) : IJSRuntime, IJSObjectReference
  {
#pragma warning disable BL0016
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
      InvokeAsync<TValue>(identifier, CancellationToken.None, args);
#pragma warning restore BL0016

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
      _ = cancellationToken;
      object? result = identifier switch
      {
        "import" => this,
        "CreateCredential" => new TimeWarp.Architecture.Services.WebAuthnJsModule.BrowserCeremonyResult
        {
          Ok = true,
          CredentialJson = """{"credentialId":"cid","clientDataJson":"cdj","attestationObject":"att"}"""
        },
        "GetCredential" => new TimeWarp.Architecture.Services.WebAuthnJsModule.BrowserCeremonyResult
        {
          Ok = true,
          CredentialJson =
            """{"credentialId":"cid","clientDataJson":"cdj","authenticatorData":"ad","signature":"sig","userHandle":null}"""
        },
        "SendJson" => browserFetchScript.Reply((string)args![0]!, (string)args[1]!),
        _ => default(TValue)
      };
      return ValueTask.FromResult((TValue)result!);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
  }

  private sealed class SignedInAuthenticationStateProvider : AuthenticationStateProvider
  {
    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
      ClaimsIdentity claimsIdentity = new([new Claim("sub", Guid.NewGuid().ToString())], authenticationType: "test");
      return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(claimsIdentity)));
    }
  }

  private sealed class RecordingNavigationManager : NavigationManager
  {
    public List<(string Uri, bool ForceLoad)> Navigations { get; } = [];

    public RecordingNavigationManager(string baseUri)
    {
      Initialize(baseUri, baseUri);
    }

    protected override void NavigateToCore(string uri, NavigationOptions options)
    {
      Navigations.Add((uri, options.ForceLoad));
      string target = ToAbsoluteUri(uri).ToString();
      if (!target.StartsWith(BaseUri, StringComparison.Ordinal))
      {
        return;
      }

      Uri = target;
      NotifyLocationChanged(isInterceptedLink: false);
    }
  }
}
