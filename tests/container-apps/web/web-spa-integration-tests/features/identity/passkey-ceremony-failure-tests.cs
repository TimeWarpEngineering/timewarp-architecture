#region Purpose
// Verify every browser WebAuthn error name across passkey ceremonies maps to the expected
// plain-language notification, Activity span attribute, and single warning log without raw browser text.
#endregion

#region Design
// C-create in-proc SPA ServiceProvider with real TimeWarp.State + TelemetryBehavior (listening to
// TimeWarpStateTelemetry.ActivitySourceName), a recording ILoggerProvider, a scripted
// IWebServerApiService returning sentinel challenge/credential/userHandle strings in OptionsJson,
// and a scripted IJSRuntime returning typed WebAuthnJsModule.BrowserCeremonyResult failures.
// Asserts that:
// each error name (NotAllowedError, InvalidStateError, SecurityError, AbortError, unknown) on
// SignInWithPasskey, CreateAccountWithPasskey, AddPasskey, AddExistingPasskey, and
// UseExistingAccountForMicrosoft365 yields the expected notification (or none for AbortError),
// NotAllowedError uses MessageBarIntent.Warning (not Error),
// no notification or log contains raw browser message text, spec URLs, "undefined", or secrets
// (challenge, credential id, user handle),
// the action's Activity span carries webauthn.error.name and webauthn.ceremony,
// exactly one Warning log is emitted carrying the error name and ceremony kind.
#endregion

namespace PasskeyCeremonyFailure_;

[TestTag("Integration")]
internal class PasskeyBrowserFailure_Should_
{
  private const string RawBrowserMessage =
    "The operation either timed out or was not allowed. See: https://www.w3.org/TR/webauthn-2/#sctn-privacy-considerations-client. undefined";
  private const string SentinelChallenge = "secret-challenge-token-999";
  private const string SentinelCredentialId = "secret-credential-id-888";
  private const string SentinelUserHandle = "secret-user-handle-777";
  private const string SentinelOptionsJson =
    """{"challenge":"secret-challenge-token-999","credentialId":"secret-credential-id-888","user":{"id":"secret-user-handle-777"}}""";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<PasskeyBrowserFailure_Should_>();

  public static Task Distinguish_Refusal_From_Dismissal_On_Related_Origins()
  {
    const string origin = "https://old.example.com";
    foreach (PasskeyCeremonyKind passkeyCeremonyKind in new[] { PasskeyCeremonyKind.SignIn, PasskeyCeremonyKind.CreateAccount })
    {
      var refusedPasskeyCeremonyFailure = new PasskeyCeremonyFailure("SecurityError", RawBrowserMessage) { FallbackOrigin = origin };
      string body = PasskeyCeremonyFailureReporting.ToNotification(passkeyCeremonyKind, refusedPasskeyCeremonyFailure)!.Body!;
      body.ShouldContain(origin);
      body.ShouldContain(passkeyCeremonyKind == PasskeyCeremonyKind.SignIn ? "same passkey" : "create a passkey");
      PasskeyCeremonyFailure dismissedPasskeyCeremonyFailure = refusedPasskeyCeremonyFailure with { Name = "NotAllowedError" };
      OutcomeNotification outcomeNotification = PasskeyCeremonyFailureReporting.ToNotification(passkeyCeremonyKind, dismissedPasskeyCeremonyFailure)!;
      outcomeNotification.Title.ShouldBe(passkeyCeremonyKind == PasskeyCeremonyKind.SignIn
        ? PasskeyCeremonyFailureReporting.NoPasskeyOnDeviceTitle
        : PasskeyCeremonyFailureReporting.PasskeyNotSavedTitle);
      outcomeNotification.Body!.ShouldNotContain(origin);
    }

    return Task.CompletedTask;
  }

  public static async Task SignInWithPasskey_Map_Every_ErrorName_And_Record_Span_And_Warning()
  {
    await AssertAllErrorNamesAsync
    (
      PasskeyCeremonyKind.SignIn,
      dispatch: spaTestScope => spaTestScope.Send(new SignInState.SignInWithPasskeyActionSet.Action("/Settings")),
      readCeremonyFailed: spaTestScope => spaTestScope.Store.GetState<SignInState>().CeremonyFailed
    );
  }

  public static async Task CreateAccountWithPasskey_Map_Every_ErrorName_And_Record_Span_And_Warning()
  {
    await AssertAllErrorNamesAsync
    (
      PasskeyCeremonyKind.CreateAccount,
      dispatch: spaTestScope => spaTestScope.Send(new SignInState.CreateAccountWithPasskeyActionSet.Action("/Settings")),
      readCeremonyFailed: spaTestScope => spaTestScope.Store.GetState<SignInState>().CeremonyFailed
    );
  }

  public static async Task AddPasskey_Map_Every_ErrorName_And_Record_Span_And_Warning()
  {
    await AssertAllErrorNamesAsync
    (
      PasskeyCeremonyKind.AddPasskey,
      dispatch: spaTestScope => spaTestScope.Send(new CredentialsState.AddPasskeyActionSet.Action()),
      readCeremonyFailed: spaTestScope => spaTestScope.Store.GetState<CredentialsState>().CeremonyFailed
    );
  }

  public static async Task AddExistingPasskey_Map_Every_ErrorName_And_Record_Span_And_Warning()
  {
    await AssertAllErrorNamesAsync
    (
      PasskeyCeremonyKind.AddExistingPasskey,
      dispatch: spaTestScope => spaTestScope.Send(new CredentialsState.AddExistingPasskeyActionSet.Action()),
      readCeremonyFailed: spaTestScope => spaTestScope.Store.GetState<CredentialsState>().CeremonyFailed
    );
  }

  public static async Task UseExistingAccountForMicrosoft365_Map_Every_ErrorName_And_Record_Span_And_Warning()
  {
    await AssertAllErrorNamesAsync
    (
      PasskeyCeremonyKind.UseExistingAccountForMicrosoft365,
      dispatch: spaTestScope => spaTestScope.Send(new SignInState.UseExistingAccountForMicrosoft365ActionSet.Action()),
      readCeremonyFailed: spaTestScope => spaTestScope.Store.GetState<SignInState>().CeremonyFailed
    );
  }

  private static async Task AssertAllErrorNamesAsync
  (
    PasskeyCeremonyKind passkeyCeremonyKind,
    Func<SpaTestScope, ValueTask> dispatch,
    Func<SpaTestScope, bool> readCeremonyFailed
  )
  {
    bool isCreate = passkeyCeremonyKind is PasskeyCeremonyKind.CreateAccount or PasskeyCeremonyKind.AddPasskey;

    await AssertCaseAsync
    (
      passkeyCeremonyKind,
      rawErrorName: "NotAllowedError",
      expectedErrorName: "NotAllowedError",
      expectedNotification: isCreate
        ? (MessageBarIntent.Warning, PasskeyCeremonyFailureReporting.PasskeyNotSavedTitle, PasskeyCeremonyFailureReporting.PasskeyNotSavedBody)
        : (MessageBarIntent.Warning, PasskeyCeremonyFailureReporting.NoPasskeyOnDeviceTitle, PasskeyCeremonyFailureReporting.NoPasskeyOnDeviceBody),
      dispatch,
      readCeremonyFailed
    );

    await AssertCaseAsync
    (
      passkeyCeremonyKind,
      rawErrorName: "InvalidStateError",
      expectedErrorName: "InvalidStateError",
      expectedNotification: isCreate
        ? (MessageBarIntent.Warning, PasskeyCeremonyFailureReporting.PasskeyAlreadyExistsTitle, PasskeyCeremonyFailureReporting.PasskeyAlreadyExistsBody)
        : (MessageBarIntent.Error, PasskeyCeremonyFailureReporting.GenericFailureTitle, "Browser error: InvalidStateError."),
      dispatch,
      readCeremonyFailed
    );

    await AssertCaseAsync
    (
      passkeyCeremonyKind,
      rawErrorName: "SecurityError",
      expectedErrorName: "SecurityError",
      expectedNotification: (MessageBarIntent.Error, PasskeyCeremonyFailureReporting.SecurityErrorTitle, PasskeyCeremonyFailureReporting.SecurityErrorBody),
      dispatch,
      readCeremonyFailed
    );

    await AssertCaseAsync
    (
      passkeyCeremonyKind,
      rawErrorName: "AbortError",
      expectedErrorName: "AbortError",
      expectedNotification: null,
      dispatch,
      readCeremonyFailed
    );

    await AssertCaseAsync
    (
      passkeyCeremonyKind,
      rawErrorName: "NotSupportedError",
      expectedErrorName: "NotSupportedError",
      expectedNotification: (MessageBarIntent.Error, PasskeyCeremonyFailureReporting.GenericFailureTitle, "Browser error: NotSupportedError."),
      dispatch,
      readCeremonyFailed
    );

    await AssertCaseAsync
    (
      passkeyCeremonyKind,
      rawErrorName: "undefined",
      expectedErrorName: PasskeyCeremonyFailure.UnknownErrorName,
      expectedNotification: (MessageBarIntent.Error, PasskeyCeremonyFailureReporting.GenericFailureTitle, "Browser error: UnknownError."),
      dispatch,
      readCeremonyFailed
    );
  }

  private static async Task AssertCaseAsync
  (
    PasskeyCeremonyKind passkeyCeremonyKind,
    string rawErrorName,
    string expectedErrorName,
    (MessageBarIntent Intent, string Title, string Body)? expectedNotification,
    Func<SpaTestScope, ValueTask> dispatch,
    Func<SpaTestScope, bool> readCeremonyFailed
  )
  {
    string expectedCeremonyName = PasskeyCeremonyFailureReporting.GetCeremonyKindName(passkeyCeremonyKind);
    ConcurrentQueue<Activity> activitiesConcurrentQueue = new();
    using ActivityListener activityListener = new()
    {
      ShouldListenTo = activitySource => activitySource.Name == TimeWarpStateTelemetry.ActivitySourceName,
      Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
      ActivityStopped = activity => activitiesConcurrentQueue.Enqueue(activity)
    };
    ActivitySource.AddActivityListener(activityListener);

    using FailureSpa failureSpa = new(rawErrorName, RawBrowserMessage);
    using SpaTestScope spaTestScope = SpaTestScope.Create(failureSpa);

    await dispatch(spaTestScope);

    readCeremonyFailed(spaTestScope).ShouldBeTrue($"{expectedCeremonyName}/{rawErrorName}: CeremonyFailed should be true");
    failureSpa.Navigations(spaTestScope).ShouldBeEmpty($"{expectedCeremonyName}/{rawErrorName}: should not navigate on failure");

    IReadOnlyList<NotificationState.NotificationMessage> messages =
      spaTestScope.Store.GetState<NotificationState>().Messages;

    if (expectedNotification is null)
    {
      messages.ShouldBeEmpty($"{expectedCeremonyName}/{rawErrorName}: AbortError should publish no message bar");
    }
    else
    {
      messages.Count.ShouldBe(1, $"{expectedCeremonyName}/{rawErrorName}: expected one notification");
      NotificationState.NotificationMessage notificationMessage = messages[0];
      notificationMessage.MessageBarIntent.ShouldBe(expectedNotification.Value.Intent);
      notificationMessage.Title.ShouldBe(expectedNotification.Value.Title);
      notificationMessage.Body.ShouldBe(expectedNotification.Value.Body);
      AssertNoRawLeak(notificationMessage.Title);
      AssertNoRawLeak(notificationMessage.Body ?? string.Empty);
    }

    Activity? taggedActivity = activitiesConcurrentQueue.FirstOrDefault
    (
      activity => Equals(activity.GetTagItem(PasskeyCeremonyFailureReporting.ErrorNameTag), expectedErrorName)
    );
    taggedActivity.ShouldNotBeNull($"{expectedCeremonyName}/{rawErrorName}: action Activity span missing {PasskeyCeremonyFailureReporting.ErrorNameTag}");
    taggedActivity.GetTagItem(PasskeyCeremonyFailureReporting.CeremonyKindTag).ShouldBe(expectedCeremonyName);

    List<RecordedLogEntry> warnings = [.. failureSpa.LogsRecordingLoggerProvider.EntriesConcurrentQueue.Where(recordedLogEntry => recordedLogEntry.LogLevel == LogLevel.Warning)];
    warnings.Count.ShouldBe(1, $"{expectedCeremonyName}/{rawErrorName}: expected exactly one warning log");
    string warningText = warnings[0].Message;
    warningText.ShouldContain(expectedErrorName);
    warningText.ShouldContain(expectedCeremonyName);
    warningText.ShouldNotContain(SentinelChallenge);
    warningText.ShouldNotContain(SentinelCredentialId);
    warningText.ShouldNotContain(SentinelUserHandle);
    warningText.ShouldNotContain("w3.org/TR/webauthn");
  }

  private static void AssertNoRawLeak(string text)
  {
    text.ShouldNotContain("w3.org/TR/webauthn");
    text.ShouldNotContain("The operation either timed out");
    text.ShouldNotContain("undefined", Case.Insensitive);
  }

  private sealed class FailureSpa : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; }
    public RecordingLoggerProvider LogsRecordingLoggerProvider { get; } = new();

    public FailureSpa(string errorName, string errorMessage)
    {
      ServiceCollection serviceCollection = new();

      serviceCollection.AddLogging(loggingBuilder => loggingBuilder.AddProvider(LogsRecordingLoggerProvider));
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
      serviceCollection.AddSingleton<IWebServerApiService>(new StartOnlyApiService());
      serviceCollection.AddScoped<AuthenticationStateProvider, SignedInAuthenticationStateProvider>();
      serviceCollection.AddSingleton<IJSRuntime>(new FailingWebAuthnJsRuntime(errorName, errorMessage));
      serviceCollection.Configure<JsonSerializerOptions>(ContractSerializationDefaults.Apply);
      serviceCollection.AddSingleton(A.Fake<ISessionStorageService>());
      serviceCollection.AddScoped<PasskeyCeremonyClient>();
      serviceCollection.AddScoped<NavigationManager, RecordingNavigationManager>();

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

  private sealed class StartOnlyApiService : IWebServerApiService
  {
    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      _ = cancellationToken;
      object response = apiRequest switch
      {
        StartPasskeyAuthentication.Command => new StartPasskeyAuthentication.Response(SentinelOptionsJson),
        StartPasskeyRegistration.Command => new StartPasskeyRegistration.Response(SentinelOptionsJson),
        StartAddExistingPasskey.Command => new StartAddExistingPasskey.Response(SentinelOptionsJson),
        _ => throw new InvalidOperationException($"Unexpected API request after browser failure: {apiRequest.GetType()}.")
      };
      return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>((TResponse)response);
    }
  }

  private sealed class FailingWebAuthnJsRuntime(string errorName, string errorMessage) : IJSRuntime, IJSObjectReference
  {
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
      throw new NotSupportedException($"Expected CancellationToken overload for '{identifier}'.");

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
      _ = cancellationToken;
      _ = args;
      object result = identifier switch
      {
        "import" => this,
        "CreateCredential" or "GetCredential" => new WebAuthnJsModule.BrowserCeremonyResult
        {
          Ok = false,
          Name = errorName,
          Message = errorMessage
        },
        _ => throw new InvalidOperationException($"Unexpected JS interop identifier '{identifier}'.")
      };
      return ValueTask.FromResult((TValue)result);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
  }

  private sealed record RecordedLogEntry(LogLevel LogLevel, string Message);

  private sealed class RecordingLoggerProvider : ILoggerProvider
  {
    public ConcurrentQueue<RecordedLogEntry> EntriesConcurrentQueue { get; } = new();

    public ILogger CreateLogger(string categoryName) => new RecordingLogger(EntriesConcurrentQueue);

    public void Dispose()
    {
    }

    private sealed class RecordingLogger(ConcurrentQueue<RecordedLogEntry> entriesConcurrentQueue) : ILogger
    {
      public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

      public bool IsEnabled(LogLevel logLevel) => true;

      public void Log<TState>
      (
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter
      )
      {
        _ = eventId;
        entriesConcurrentQueue.Enqueue(new RecordedLogEntry(logLevel, formatter(state, exception)));
      }
    }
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

    public RecordingNavigationManager()
    {
      Initialize("http://localhost/", "http://localhost/");
    }

    protected override void NavigateToCore(string uri, NavigationOptions options)
    {
      Navigations.Add((uri, options.ForceLoad));
      Uri = ToAbsoluteUri(uri).ToString();
      NotifyLocationChanged(isInterceptedLink: false);
    }
  }
}
