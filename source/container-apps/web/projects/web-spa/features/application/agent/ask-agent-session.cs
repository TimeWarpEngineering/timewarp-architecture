#region Purpose
// Owns the live Ask agent for one circuit, so a TimeWarpPage remount does not cancel the turn.
#endregion

#region Design
// AskConversationThreads already outlives the panel. This session is the matching owner for the
// running agent: UIAgent, AgentContext, the tag client (and the screenshot and tool-invoking
// clients it disposes), CatalogAgentFunctions, and the path, edit mode, and generation that set
// was built for. AgentAsk renders that context and subscribes to its status. Dispose of the panel
// only drops that subscription. The panel calls Release when it unmounts because the person closed
// it (IsPanelOpen is already false). A route change leaves the panel open, so the outgoing panel
// does not release, and the page that just mounted attaches to the same AgentContext.
// EnsureAsync rebuilds when the path, edit mode, or conversation generation differs. A turn that
// is streaming or waiting on approval defers a path or edit-mode rebuild until Idle or Error; the
// status callback renders the panel again and EnsureAsync runs. New conversation changes the
// generation and does not wait: the build releases the previous agent. Readiness leaving
// Configured releases it too. Dispose, which the circuit runs when the scope ends, releases it.
// The tool set stays the one captured at the start of the turn. CatalogAgentFunction handles a
// tool that was an off-page offer and, after this turn's navigation, now requires approval: it
// returns ArrivalNeedsApprovalError and does not run. The model is told to finish the turn. The
// idle rebuild then offers that tool wrapped, so the next turn can ask. In Automatically edit the
// re-selected tool does not require approval, so the same unwrapped function runs the prefill.
// BindUi lets the tag and screenshot clients dispatch MarkSent on the renderer while a panel is
// mounted. A gap between panels calls the action directly. The token keeps an old panel from
// clearing a newer panel's binding.
// Development breadcrumbs (agent-built, agent-deferred, status) are recorded here, once per
// distinct reason and status-plus-path, so a remount does not drop the Idle line or repeat a
// build line the outgoing panel already wrote.
// EnsureAsync: A rebuild disposes the AgentContext, which cancels the stream and orphans an
// approval card. Wait for the turn to finish; the status callback re-renders and this runs again.
// New conversation (a generation change) abandons the turn on purpose, so it does not wait.
// EnsureAsync: Re-read on every rebuild. The session does not hold the provider, so a principal
// change is visible the next time the tool set is selected.
// Tool names (task 614): the instructions' page_context copy lists each offered tool's WireName,
// the name the model can call. The agent-built diagnostic keeps the dotted Prefill names.
// DisplayToolName resolves a wire name from a call or approval (live or a restored thread) back
// to the dotted catalog name for the panel; the conversation itself keeps the wire names.
// ApprovalDefault (task 616) is the approval card's keyboard default for that wire name:
// AgentApprovalFocus over the same catalog, built once like the name resolver.
// Release: Drops the live agent. The panel calls this when it unmounts because the person closed it.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public sealed class AskAgentSession : IDisposable
{
  private readonly IServiceProvider ServicesServiceProvider;
  private readonly IActionCatalog ActionCatalog;
  private readonly NavigationManager NavigationManager;
  private readonly IJSRuntime JsRuntime;
  private readonly PageAgentRoute PageAgentRoute;
  private readonly IStore Store;
  private readonly AskConversationThreads AskConversationThreads;
  private readonly IAuthorizationService AuthorizationService;

  private AskTagChatClient? AskTagChatClient;
  private CatalogAgentFunctions? CatalogAgentFunctions;
  private IDisposable? StatusRegistrationDisposable;
  private bool Building;
  private bool Disposed;
  private readonly List<Action> Listeners = [];
  private int UiToken;
  private Func<Func<Task>, Task>? UiInvoke;
  private string? DeferralKey;
  private ConversationStatus? ReportedConversationStatus;
  private string? ReportedStatusPath;
  private CatalogToolName.Resolver? NameResolver;
  private AgentApprovalFocus? AgentApprovalFocus;

  public AskAgentSession
  (
    IServiceProvider serviceProvider,
    IActionCatalog actionCatalog,
    NavigationManager navigationManager,
    IJSRuntime jsRuntime,
    PageAgentRoute pageAgentRoute,
    IStore store,
    AskConversationThreads askConversationThreads,
    IAuthorizationService authorizationService
  )
  {
    ServicesServiceProvider = serviceProvider;
    ActionCatalog = actionCatalog;
    NavigationManager = navigationManager;
    JsRuntime = jsRuntime;
    PageAgentRoute = pageAgentRoute;
    Store = store;
    AskConversationThreads = askConversationThreads;
    AuthorizationService = authorizationService;
  }

  public IDisposable Listen(Action onChanged)
  {
    ArgumentNullException.ThrowIfNull(onChanged);
    Listeners.Add(onChanged);
    return new ListenerRegistration(this, onChanged);
  }

  public UIAgent? AgentUIAgent { get; private set; }

  public AgentContext? ConversationAgentContext { get; private set; }

  public AskConversationThread? AskConversationThread { get; private set; }

  public string? BuiltPath { get; private set; }

  public AgentEditMode BuiltAgentEditMode { get; private set; }

  public int BuiltGeneration { get; private set; } = -1;

  public IReadOnlyList<AITool> BuiltTools => CatalogAgentFunctions?.Tools ?? [];

  public string DisplayToolName(string? toolName)
  {
    NameResolver ??= CatalogToolName.Resolver.For(ActionCatalog.Entries);
    return NameResolver.Display(toolName);
  }

  public string ApprovalDefault(string? toolName)
  {
    AgentApprovalFocus ??= new AgentApprovalFocus(ActionCatalog.Entries);
    return AgentApprovalFocus.DefaultFor(toolName);
  }

  public bool TurnInProgress =>
    ConversationAgentContext?.Status is ConversationStatus.Streaming or ConversationStatus.AwaitingInput;

  public int BindUi(Func<Func<Task>, Task> invoke)
  {
    ArgumentNullException.ThrowIfNull(invoke);
    UiInvoke = invoke;
    return ++UiToken;
  }

  public void UnbindUi(int token)
  {
    if (token == UiToken)
    {
      UiInvoke = null;
    }
  }

  public async Task EnsureAsync()
  {
    if (Disposed)
    {
      return;
    }

    string path = CurrentPath();
    AgentSurfaceState agentSurfaceState = Store.GetState<AgentSurfaceState>();
    AgentEditMode agentEditMode = agentSurfaceState.AgentEditMode;
    int generation = agentSurfaceState.ConversationGeneration;
    if (CatalogAgentAvailability.Readiness(agentSurfaceState) != CatalogAgentReadiness.Configured)
    {
      ReportDeferred("Readiness", path, agentEditMode, generation);
      if (AgentUIAgent is not null)
      {
        ReleaseCore();
        NotifyChanged();
      }

      return;
    }

    if (AgentUIAgent is not null && BuiltPath == path && BuiltAgentEditMode == agentEditMode && BuiltGeneration == generation)
    {
      return;
    }

    if (Building)
    {
      ReportDeferred("Building", path, agentEditMode, generation);
      return;
    }

    if (TurnInProgress && BuiltGeneration == generation)
    {
      ReportDeferred("TurnInProgress", path, agentEditMode, generation);
      return;
    }

    IChatClient? chatClient = ServicesServiceProvider.GetService<IChatClient>();
    if (chatClient is null)
    {
      ReportDeferred("Readiness", path, agentEditMode, generation);
      return;
    }

    Building = true;
    try
    {
      AuthenticationStateProvider authenticationStateProvider =
        ServicesServiceProvider.GetRequiredService<AuthenticationStateProvider>();
      AuthenticationState authenticationState = await authenticationStateProvider.GetAuthenticationStateAsync();
      if (Disposed)
      {
        return;
      }

      IReadOnlyList<CatalogAgentTool> selected = await CatalogAgentToolSet.SelectAsync
      (
        authenticationState.User,
        AuthorizationService,
        ActionCatalog.Entries,
        path,
        agentEditMode,
        CancellationToken.None
      );
      string siteMap = AgentSiteMap.Summary
      (
        await AgentSiteMap.DestinationsAsync(authenticationState.User, AuthorizationService, path),
        AgentAskInstructions.SiteMapCap
      );
      if (Disposed)
      {
        return;
      }

      ReleaseCore();
      CatalogAgentFunctions? catalogAgentFunctions = null;
      FunctionInvokingChatClient? functionInvokingChatClient = null;
      AskScreenshotChatClient? askScreenshotChatClient = null;
      AskTagChatClient? askTagChatClient = null;
      UIAgent? uiAgent = null;
      AgentContext? conversationAgentContext = null;
      try
      {
        catalogAgentFunctions = CatalogAgentFunctions.Create(selected);
        List<string> toolNames = [];
        List<string> prefillTools = [];
        foreach (CatalogAgentTool catalogAgentTool in selected)
        {
          toolNames.Add(catalogAgentTool.WireName);
          if (catalogAgentTool.Name.StartsWith(FormPrefill.Prefix, StringComparison.Ordinal))
          {
            prefillTools.Add(catalogAgentTool.Name);
          }
        }

        toolNames.Add(PageAgentContext.ToolName);
        string RenderInstructions()
        {
          string assistantName = Store.GetState<AgentSurfaceState>().AssistantName;
          return AgentAskInstructions.For
          (
            assistantName,
            siteMap,
            PageAgentContext.Describe
            (
              Store,
              path,
              toolNames,
              liveSurfaceJson: null,
              AgentAskInstructions.ContextCapFor(assistantName, siteMap)
            )
          );
        }

        functionInvokingChatClient = CatalogAgentSession.CreateInvokingClient(chatClient, ServicesServiceProvider);
        askScreenshotChatClient = new AskScreenshotChatClient
        (
          functionInvokingChatClient,
          () => Store.GetState<ScreenshotState>().AskAttachedFor(Store.GetState<AgentSurfaceState>().ConversationGeneration),
          id => InvokeUi(async () => await Store.GetState<ScreenshotState>().MarkAskSent(id))
        );
        askTagChatClient = new AskTagChatClient
        (
          askScreenshotChatClient,
          () => Store.GetState<AskTagState>().AttachedFor(Store.GetState<AgentSurfaceState>().ConversationGeneration),
          ids => InvokeUi(async () => await Store.GetState<AskTagState>().MarkSent(ids)),
          RenderInstructions
        );
        AskConversationThread askConversationThread = AskConversationThreads.For(generation);
        uiAgent = new UIAgent
        (
          askTagChatClient,
          uiAgentOptions =>
          {
            uiAgentOptions.ChatOptions = new ChatOptions
            {
              Tools = [.. catalogAgentFunctions.Tools],
              Instructions = RenderInstructions(),
            };
            uiAgentOptions.Thread = askConversationThread;
          }
        );
        conversationAgentContext = new AgentContext(uiAgent);
        await conversationAgentContext.RestoreAsync();
        if (Disposed)
        {
          return;
        }

        AgentUIAgent = uiAgent;
        uiAgent = null;
        ConversationAgentContext = conversationAgentContext;
        conversationAgentContext = null;
        AskConversationThread = askConversationThread;
        AskTagChatClient = askTagChatClient;
        askTagChatClient = null;
        askScreenshotChatClient = null;
        functionInvokingChatClient = null;
        CatalogAgentFunctions = catalogAgentFunctions;
        catalogAgentFunctions = null;
        StatusRegistrationDisposable = ConversationAgentContext.RegisterOnStatusChanged(OnStatusChanged);
        BuiltPath = path;
        BuiltAgentEditMode = agentEditMode;
        BuiltGeneration = generation;
        ReportBuilt(path, agentEditMode, generation, toolNames.Count, prefillTools);
        NotifyChanged();
      }
      finally
      {
        conversationAgentContext?.Dispose();
        uiAgent?.Dispose();
        askTagChatClient?.Dispose();
        askScreenshotChatClient?.Dispose();
        functionInvokingChatClient?.Dispose();
        catalogAgentFunctions?.Dispose();
      }
    }
    finally
    {
      Building = false;
    }
  }

  public void Release()
  {
    bool hadAgent = AgentUIAgent is not null || ConversationAgentContext is not null;
    ReleaseCore();
    if (hadAgent)
    {
      NotifyChanged();
    }
  }

  public void Dispose()
  {
    if (Disposed)
    {
      return;
    }

    Disposed = true;
    ReleaseCore();
  }

  private void OnStatusChanged(ConversationStatus conversationStatus) => NoteStatus(conversationStatus, CurrentPath());

  private void ReleaseCore()
  {
    StatusRegistrationDisposable?.Dispose();
    StatusRegistrationDisposable = null;
    ConversationAgentContext?.Dispose();
    ConversationAgentContext = null;
    AskConversationThread = null;
    AgentUIAgent?.Dispose();
    AgentUIAgent = null;
    AskTagChatClient?.Dispose();
    AskTagChatClient = null;
    CatalogAgentFunctions?.Dispose();
    CatalogAgentFunctions = null;
    ReportedConversationStatus = null;
    ReportedStatusPath = null;
    BuiltPath = null;
  }

  private string CurrentPath()
  {
    PageAgentRoute.Observe(NavigationManager, JsRuntime);
    return PageAgentRoute.PathOr(NavigationManager);
  }

  private Task InvokeUi(Func<Task> work)
  {
    Func<Func<Task>, Task>? invoke = UiInvoke;
    return invoke is null ? work() : invoke(work);
  }

  private void NotifyChanged()
  {
    if (Disposed)
    {
      return;
    }

    Action[] listeners = [.. Listeners];
    foreach (Action listener in listeners)
    {
      listener();
    }
  }

  private sealed class ListenerRegistration : IDisposable
  {
    private AskAgentSession? AskAgentSession;
    private Action? Listener;

    public ListenerRegistration(AskAgentSession askAgentSession, Action listener)
    {
      AskAgentSession = askAgentSession;
      Listener = listener;
    }

    public void Dispose()
    {
      if (AskAgentSession is null || Listener is null)
      {
        return;
      }

      AskAgentSession.Listeners.Remove(Listener);
      AskAgentSession = null;
      Listener = null;
    }
  }

  private void ReportBuilt(string path, AgentEditMode agentEditMode, int generation, int toolCount, IReadOnlyList<string> prefillTools)
  {
    AskDiagnostics askDiagnostics = Diagnostics();
    if (!askDiagnostics.IsEnabled)
    {
      return;
    }

    DeferralKey = null;
    askDiagnostics.AgentBuilt(path, agentEditMode.ToString(), generation, toolCount, prefillTools);
  }

  private void ReportDeferred(string reason, string path, AgentEditMode agentEditMode, int generation)
  {
    AskDiagnostics askDiagnostics = Diagnostics();
    if (!askDiagnostics.IsEnabled)
    {
      return;
    }

    string key = $"{reason}|{path}|{agentEditMode}|{generation.ToString(CultureInfo.InvariantCulture)}";
    if (string.Equals(DeferralKey, key, StringComparison.Ordinal))
    {
      return;
    }

    DeferralKey = key;
    askDiagnostics.AgentDeferred(reason, path, agentEditMode.ToString(), generation);
  }

  private void NoteStatus(ConversationStatus conversationStatus, string path)
  {
    if (conversationStatus is not (
      ConversationStatus.Streaming
      or ConversationStatus.AwaitingInput
      or ConversationStatus.Idle
      or ConversationStatus.Error))
    {
      return;
    }

    AskDiagnostics askDiagnostics = Diagnostics();
    if (!askDiagnostics.IsEnabled)
    {
      return;
    }

    if (ReportedConversationStatus == conversationStatus && string.Equals(ReportedStatusPath, path, StringComparison.Ordinal))
    {
      return;
    }

    ReportedConversationStatus = conversationStatus;
    ReportedStatusPath = path;
    askDiagnostics.Status(conversationStatus.ToString(), path);
  }

  private AskDiagnostics Diagnostics() =>
    ServicesServiceProvider.GetService<AskDiagnostics>() ?? AskDiagnostics.DisabledAskDiagnostics;
}
