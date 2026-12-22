#region Purpose
// ClearChatTarget asks through ConfirmationStandIn before it calls the API.
#endregion

#region Design
// In-proc SPA container, same shape as the Ask readiness host, with a scripted
// IWebServerApiService and the wrapper's stand-in. No is no request, no notification, and
// the seeded status stays. Yes applies the cleared status and publishes the success note.
// The stand-in is the confirmation service. The API double is not a mock of the handler.
#endregion

namespace ClearChatTargetConfirmation_;

using IAssemblyMarker = TimeWarp.Architecture.Web.Spa.IAssemblyMarker;

[TestTag("Unit")]
internal class ClearChatTarget_Given_A_StandIn
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ClearChatTarget_Given_A_StandIn>();

  public static async Task No_Should_Skip_Without_A_Call_Or_A_Notification()
  {
    ConfirmationStandIn confirmationStandIn = new() { Answer = false };
    ScriptedWebServer scriptedWebServer = new(Cleared());
    using ClearSpa clearSpa = new(scriptedWebServer, confirmationStandIn);
    using SpaTestScope spaTestScope = SpaTestScope.Create(clearSpa);
    Seed(spaTestScope);

    await spaTestScope.Send(new ChatTargetState.ClearChatTargetActionSet.Action());

    ChatTargetState chatTargetState = spaTestScope.Store.GetState<ChatTargetState>();
    chatTargetState.Configured.ShouldBeTrue();
    chatTargetState.Suffix.ShouldBe("3799");
    chatTargetState.SaveFailed.ShouldBeFalse();
    scriptedWebServer.RequestTypes.ShouldBeEmpty();
    spaTestScope.Store.GetState<NotificationState>().Messages.Count.ShouldBe(0);
    confirmationStandIn.CallCount.ShouldBe(1);
    confirmationStandIn.Title.ShouldBe(ChatTargetState.ClearChatTargetActionSet.Handler.ConfirmTitle);
    confirmationStandIn.Message.ShouldBe(ChatTargetState.ClearChatTargetActionSet.Handler.ConfirmMessage);
    confirmationStandIn.ConfirmLabel.ShouldBe(ChatTargetState.ClearChatTargetActionSet.Handler.ConfirmLabel);
    confirmationStandIn.CancelLabel.ShouldBe(ChatTargetState.ClearChatTargetActionSet.Handler.CancelLabel);
  }

  public static async Task Yes_Should_Clear_And_Notify()
  {
    ConfirmationStandIn confirmationStandIn = new() { Answer = true };
    ScriptedWebServer scriptedWebServer = new(Cleared());
    scriptedWebServer.Outcomes[typeof(GetAgentChatConfiguration.Response)] = new GetAgentChatConfiguration.Response
    {
      Configured = false,
      SetupCommand = AiChatDefaults.DeployedSetupHint,
    };
    using ClearSpa clearSpa = new(scriptedWebServer, confirmationStandIn);
    using SpaTestScope spaTestScope = SpaTestScope.Create(clearSpa);
    Seed(spaTestScope);

    await spaTestScope.Send(new ChatTargetState.ClearChatTargetActionSet.Action());

    ChatTargetState chatTargetState = spaTestScope.Store.GetState<ChatTargetState>();
    chatTargetState.Configured.ShouldBeFalse();
    chatTargetState.Suffix.ShouldBeNull();
    chatTargetState.SaveFailed.ShouldBeFalse();
    chatTargetState.HasSnapshot.ShouldBeTrue();
    scriptedWebServer.RequestTypes.ShouldBe(["Command -> Response", "Query -> Response"]);
    spaTestScope.Store.GetState<NotificationState>().Messages.Select(notificationMessage => notificationMessage.Title)
      .ShouldContain("Chat target cleared.");
    confirmationStandIn.CallCount.ShouldBe(1);
  }

  private static void Seed(SpaTestScope spaTestScope) =>
    spaTestScope.Store.GetState<ChatTargetState>().Apply(new ChatTargetStatus(
      managedByHost: false,
      configured: true,
      storageAvailable: true,
      canChange: true,
      needsReplacement: false,
      suffix: "3799",
      endpoint: null,
      model: null,
      setAt: null,
      setByPrincipalId: null,
      setupHint: AiChatDefaults.DeployedSetupHint));

  private static ClearChatTarget.Response Cleared() =>
    new(
      managedByHost: false,
      configured: false,
      storageAvailable: true,
      canChange: true,
      needsReplacement: false,
      suffix: null,
      endpoint: null,
      model: null,
      setAt: null,
      setByPrincipalId: null,
      setupHint: AiChatDefaults.DeployedSetupHint);

  private sealed class ConfirmationStandIn : IConfirmationService
  {
    public bool Answer { get; init; } = true;

    public int CallCount { get; private set; }

    public string? Title { get; private set; }

    public string? Message { get; private set; }

    public string? ConfirmLabel { get; private set; }

    public string? CancelLabel { get; private set; }

    public Task<bool> ConfirmAsync
    (
      string title,
      string message,
      string confirmLabel,
      string cancelLabel,
      CancellationToken cancellationToken
    )
    {
      cancellationToken.ThrowIfCancellationRequested();
      CallCount++;
      Title = title;
      Message = message;
      ConfirmLabel = confirmLabel;
      CancelLabel = cancelLabel;
      return Task.FromResult(Answer);
    }
  }

  private sealed class ScriptedWebServer(object Outcome) : IWebServerApiService
  {
    public Dictionary<Type, object> Outcomes { get; } = [];

    public List<string> RequestTypes { get; } = [];

    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      cancellationToken.ThrowIfCancellationRequested();
      RequestTypes.Add(apiRequest.GetType().Name + " -> " + typeof(TResponse).Name);
      object outcome = Outcomes.TryGetValue(typeof(TResponse), out object? byType) ? byType : Outcome;
      if (outcome is TResponse response)
      {
        return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(response);
      }

      throw new InvalidOperationException($"No scripted outcome for {typeof(TResponse).Name}.");
    }
  }

  private sealed class ClearSpa(IWebServerApiService WebServerApiService, IConfirmationService ConfirmationService) : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; } = Build(WebServerApiService, ConfirmationService);

    public void Dispose()
    {
      if (ServiceProvider is IDisposable disposable)
      {
        disposable.Dispose();
      }
    }

    private static ServiceProvider Build(IWebServerApiService webServerApiService, IConfirmationService confirmationService)
    {
      ServiceCollection serviceCollection = new();
      serviceCollection.AddLogging();
      serviceCollection.AddFluentUIComponents();
      serviceCollection.AddSingleton(confirmationService);
      serviceCollection.AddWebSpaGeneratedMediator();
      serviceCollection.AddTimeWarpState
      (
        timeWarpStateOptions =>
        {
          timeWarpStateOptions.Assemblies =
          [
            typeof(IAssemblyMarker).Assembly,
            typeof(TimeWarp.State.Plus.AssemblyMarker).Assembly
          ];
        }
      );
      serviceCollection.AddTimeWarpStateBlazor();
      serviceCollection.AddActionCatalog(typeof(IAssemblyMarker).Assembly);
      serviceCollection.AddTimeWarpStatePersistence();
      serviceCollection.AddAuthorizationCore(PolicyRegistration.AddPolicies);
      serviceCollection.AddScoped(_ => webServerApiService);
      return serviceCollection.BuildServiceProvider();
    }
  }
}
