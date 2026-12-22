#region Purpose
// A route remount of AgentAsk must not cancel the live Ask turn.
#endregion

#region Design
// In-proc SPA host (no Aspire) with a scripted IChatClient, the same shape as the readiness and
// diagnostics hosts. InteractiveHtmlRenderer stands in for the circuit. The host shows AgentAsk,
// then hides and shows it again while navigate's tool result is already in hand and the model's
// reply is still waiting: that is the TimeWarpPage dispose/remount. The session's AgentContext
// stays the one that was streaming, the thread commits the navigation, and the idle rebuild
// offers Prefill.Role.CreateRole wrapped for Ask before editing. A second turn is handed that
// history. New conversation and disposing the scope still dispose the previous context and the
// catalog functions. The instructions list the wire aliases the agent offers (task 614).
// This file is a project test, not a standalone runfile: the integration
// project compiles it, and CI runs that project.
#endregion

namespace AskAgentSession_;

[TestTag("Integration")]
internal partial class AskAgentSession_Should_
{
  private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

  [ModuleInitializer]
  internal static void Register() => RegisterTests<AskAgentSession_Should_>();

  [Proves(typeof(AskAgentSession), nameof(AskAgentSession.EnsureAsync))]
  public static async Task Remount_Mid_Navigate_Should_Commit_The_Turn_And_Rebuild_For_The_New_Role_Page()
  {
    using NavigatingChatClient navigatingChatClient = new();
    using SessionHost sessionHost = new(navigatingChatClient);
    using IServiceScope serviceScope = sessionHost.CreateScope();
    IServiceProvider serviceProvider = serviceScope.ServiceProvider;
    await PrepareAsync(serviceProvider).ConfigureAwait(false);

    AskAgentSession askAgentSession = serviceProvider.GetRequiredService<AskAgentSession>();
    AgentAsk? agentAsk = null;
    Action<AgentAsk?> capture = componentAgentAsk => agentAsk = componentAgentAsk;
    await using InteractiveHtmlRenderer interactiveHtmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    HtmlRootComponent htmlRootComponent = await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() =>
      interactiveHtmlRenderer.BeginRenderingComponent(
        typeof(RemountHost),
        ParameterView.FromDictionary(Parameters(capture)))).ConfigureAwait(false);
    await htmlRootComponent.QuiescenceTask.ConfigureAwait(false);
    agentAsk.ShouldNotBeNull();
    await InteractiveHtmlRenderer.InvokeAfterRenderAsync(agentAsk, firstRender: true).ConfigureAwait(false);

    askAgentSession.AgentUIAgent.ShouldNotBeNull();
    askAgentSession.BuiltPath.ShouldBe("/");
    askAgentSession.ConversationAgentContext.ShouldNotBeNull();
    AgentContext liveAgentContext = askAgentSession.ConversationAgentContext;
    string before = serviceProvider.GetRequiredService<NavigationManager>().Uri;

    Task turn = Task.CompletedTask;
    void Send() => turn = liveAgentContext.SendMessageAsync("Open the new role form.");
    await interactiveHtmlRenderer.Dispatcher.InvokeAsync(Send).ConfigureAwait(false);

    bool approved = false;
    DateTime deadline = DateTime.UtcNow.Add(Timeout);
    while (!navigatingChatClient.ToolResultReached.IsCompleted)
    {
      DateTime.UtcNow.ShouldBeLessThan(deadline, "navigate did not finish");
      if (!approved && liveAgentContext.Status == ConversationStatus.AwaitingInput)
      {
        await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() => ApprovePending(liveAgentContext)).ConfigureAwait(false);
        approved = true;
      }

      await Task.Delay(20).ConfigureAwait(false);
    }

    serviceProvider.GetRequiredService<NavigationManager>().Uri.ShouldContain("/Admin/Roles/New");
    serviceProvider.GetRequiredService<NavigationManager>().Uri.ShouldNotBe(before);
    liveAgentContext.Status.ShouldBe(ConversationStatus.Streaming);

    await SetShownAsync(serviceProvider, interactiveHtmlRenderer, show: false, () => agentAsk).ConfigureAwait(false);
    askAgentSession.ConversationAgentContext.ShouldBeSameAs(liveAgentContext);
    liveAgentContext.Status.ShouldBe(ConversationStatus.Streaming);

    await SetShownAsync(serviceProvider, interactiveHtmlRenderer, show: true, () => agentAsk).ConfigureAwait(false);
    agentAsk.ShouldNotBeNull();
    await InteractiveHtmlRenderer.InvokeAfterRenderAsync(agentAsk, firstRender: true).ConfigureAwait(false);
    askAgentSession.ConversationAgentContext.ShouldBeSameAs(liveAgentContext);
    askAgentSession.BuiltPath.ShouldBe("/");

    navigatingChatClient.Continue();
    await turn.WaitAsync(Timeout).ConfigureAwait(false);

    liveAgentContext.Status.ShouldBe(ConversationStatus.Idle);
    askAgentSession.AskConversationThread.ShouldNotBeNull();
    askAgentSession.AskConversationThread.TurnCount.ShouldBe(2);
    IReadOnlyList<ChatResponseUpdate> committed = askAgentSession.AskConversationThread.GetUpdates();
    committed.SelectMany(chatResponseUpdate => chatResponseUpdate.Contents).OfType<FunctionCallContent>()
      .Count(functionCallContent => functionCallContent.Name == AgentNavigate.ToolName)
      .ShouldBe(1);
    string committedText = string.Join(" ", committed.Select(chatResponseUpdate => chatResponseUpdate.Text));
    committedText.ShouldContain("Opened the new role page.");

    await InteractiveHtmlRenderer.InvokeAfterRenderAsync(agentAsk).ConfigureAwait(false);
    askAgentSession.BuiltPath.ShouldBe("/Admin/Roles/New");
    askAgentSession.BuiltAgentEditMode.ShouldBe(AgentEditMode.AskBeforeEditing);
    askAgentSession.BuiltTools.Single(aiTool => aiTool.Name == "Prefill_Role_CreateRole")
      .ShouldBeOfType<ApprovalRequiredAIFunction>();
    askAgentSession.ConversationAgentContext.ShouldNotBeSameAs(liveAgentContext);

    Task second = Task.CompletedTask;
    void SendAgain() => second = askAgentSession.ConversationAgentContext!.SendMessageAsync("Fill in the role.");
    await interactiveHtmlRenderer.Dispatcher.InvokeAsync(SendAgain).ConfigureAwait(false);
    await second.WaitAsync(Timeout).ConfigureAwait(false);

    navigatingChatClient.NavigateOffers.ShouldBe(1);
    navigatingChatClient.SecondTurn.ShouldNotBeNull();
    navigatingChatClient.SecondTurn.SelectMany(chatMessage => chatMessage.Contents).OfType<FunctionCallContent>()
      .ShouldContain(functionCallContent => functionCallContent.Name == AgentNavigate.ToolName);
    string instructions = navigatingChatClient.SecondTurnInstructions.ShouldNotBeNull();
    int pageAt = instructions.IndexOf(AgentAskInstructions.PageHeading, StringComparison.Ordinal);
    pageAt.ShouldBeGreaterThanOrEqualTo(0);
    using (JsonDocument pageJsonDocument = JsonDocument.Parse(instructions[(pageAt + AgentAskInstructions.PageHeading.Length)..]))
    {
      string[] listed = [.. pageJsonDocument.RootElement.GetProperty("tools").EnumerateArray().Select(static tool => tool.GetString()!)];
      listed.ShouldBe([.. askAgentSession.BuiltTools.Select(static aiTool => aiTool.Name)], "the instructions list the wire names offered");
      listed.ShouldContain("Prefill_Role_CreateRole");
      listed.ShouldAllBe(static name => CatalogToolName.IsWireName(name));
    }

    string history = string.Join(" ", navigatingChatClient.SecondTurn.Select(chatMessage => chatMessage.Text));
    history.ShouldContain("Opened the new role page.");
    history.ShouldContain("Fill in the role.");

    await serviceProvider.GetRequiredService<AskDiagnostics>().FlushAsync().ConfigureAwait(false);
    string lines = DiagnosticText(sessionHost.RecordingRuntime);
    lines.ShouldContain("event=tool-start");
    lines.ShouldContain("toolName=navigate");
    lines.ShouldContain("event=tool-outcome");
    lines.ShouldContain("event=status");
    lines.ShouldContain("status=Idle");
    lines.ShouldContain("event=agent-built");
    lines.ShouldContain("path=/Admin/Roles/New");
    lines.ShouldContain("Prefill.Role.CreateRole");
  }

  public static async Task Prefill_After_Navigation_Should_Run_In_Automatic_Mode_And_Hand_Off_When_Approval_Is_Required()
  {
    using SessionHost sessionHost = new(new NavigatingChatClient());
    using IServiceScope serviceScope = sessionHost.CreateScope();
    IServiceProvider serviceProvider = serviceScope.ServiceProvider;
    await PrepareAsync(serviceProvider).ConfigureAwait(false);
    NavigationManager navigationManager = serviceProvider.GetRequiredService<NavigationManager>();
    PageAgentRoute pageAgentRoute = serviceProvider.GetRequiredService<PageAgentRoute>();
    IAuthorizationService authorizationService = serviceProvider.GetRequiredService<IAuthorizationService>();
    AuthenticationState authenticationState = await serviceProvider.GetRequiredService<AuthenticationStateProvider>()
      .GetAuthenticationStateAsync()
      .ConfigureAwait(false);

    await serviceProvider.GetRequiredService<ISender<ClientPipeline>>()
      .Send(new AgentSurfaceState.SetEditModeActionSet.Action(AgentEditMode.AutomaticallyEdit))
      .ConfigureAwait(false);
    navigationManager.NavigateTo("/");
    pageAgentRoute.Observe("/");
    using (CatalogAgentFunctions homeCatalogAgentFunctions = CatalogAgentFunctions.Create(await SelectAsync(serviceProvider, authenticationState, authorizationService, "/")))
    {
      AIFunction prefillAIFunction = homeCatalogAgentFunctions.Tools.Single(aiTool => aiTool.Name == "Prefill_Role_CreateRole")
        .ShouldBeAssignableTo<AIFunction>();
      prefillAIFunction.ShouldNotBeOfType<ApprovalRequiredAIFunction>();
      navigationManager.NavigateTo("/Admin/Roles/New");
      pageAgentRoute.Observe("/Admin/Roles/New");
      object? drafted = await prefillAIFunction.InvokeAsync(Arguments(serviceProvider)).ConfigureAwait(false);
      string draftedText = drafted.ShouldNotBeNull().ToString() ?? "";
      draftedText.ShouldContain("Drafted = True");
    }

    await serviceProvider.GetRequiredService<ISender<ClientPipeline>>()
      .Send(new AgentSurfaceState.SetEditModeActionSet.Action(AgentEditMode.AskBeforeEditing))
      .ConfigureAwait(false);
    navigationManager.NavigateTo("/");
    pageAgentRoute.Observe("/");
    using CatalogAgentFunctions askingCatalogAgentFunctions = CatalogAgentFunctions.Create(
      await SelectAsync(serviceProvider, authenticationState, authorizationService, "/", AgentEditMode.AskBeforeEditing));
    AIFunction wrappedOffPageAIFunction = askingCatalogAgentFunctions.Tools.Single(aiTool => aiTool.Name == "Prefill_Role_CreateRole")
      .ShouldBeAssignableTo<AIFunction>();
    wrappedOffPageAIFunction.ShouldNotBeOfType<ApprovalRequiredAIFunction>();
    navigationManager.NavigateTo("/Admin/Roles/New");
    pageAgentRoute.Observe("/Admin/Roles/New");
    object? handoff = await wrappedOffPageAIFunction.InvokeAsync(Arguments(serviceProvider)).ConfigureAwait(false);
    string handoffText = handoff.ShouldNotBeNull().ToString()!;
    handoffText.ShouldContain(CatalogAgentFunctions.ArrivalNeedsApprovalError);
    handoffText.ShouldNotContain(CatalogAgentFunctions.ApprovalRequiredError);
  }

  public static async Task New_Conversation_And_Host_Disposal_Should_Dispose_The_Previous_Agent()
  {
    using HeldChatClient heldChatClient = new();
    using SessionHost sessionHost = new(heldChatClient);
    using IServiceScope serviceScope = sessionHost.CreateScope();
    IServiceProvider serviceProvider = serviceScope.ServiceProvider;
    await PrepareAsync(serviceProvider).ConfigureAwait(false);
    AskAgentSession askAgentSession = serviceProvider.GetRequiredService<AskAgentSession>();
    (InteractiveHtmlRenderer interactiveHtmlRenderer, HtmlRootComponent _, AgentAsk agentAsk) = await MountAsync(serviceProvider).ConfigureAwait(false);
    await using (interactiveHtmlRenderer)
    {
      await InteractiveHtmlRenderer.InvokeAfterRenderAsync(agentAsk, firstRender: true).ConfigureAwait(false);
      askAgentSession.ConversationAgentContext.ShouldNotBeNull();
      AgentContext firstAgentContext = askAgentSession.ConversationAgentContext;
      AIFunction pageContextAIFunction = askAgentSession.BuiltTools.Single(aiTool => aiTool.Name == PageAgentContext.ToolName)
        .ShouldBeAssignableTo<AIFunction>();

      Task turn = Task.CompletedTask;
      void Send() => turn = firstAgentContext.SendMessageAsync("Hold this turn.");
      await interactiveHtmlRenderer.Dispatcher.InvokeAsync(Send).ConfigureAwait(false);
      await heldChatClient.StartedTaskCompletionSource.Task.WaitAsync(Timeout).ConfigureAwait(false);
      firstAgentContext.Status.ShouldBe(ConversationStatus.Streaming);

      await serviceProvider.GetRequiredService<ISender<ClientPipeline>>()
        .Send(new AgentSurfaceState.NewConversationActionSet.Action())
        .ConfigureAwait(false);
      await InteractiveHtmlRenderer.InvokeAfterRenderAsync(agentAsk).ConfigureAwait(false);
      askAgentSession.ConversationAgentContext.ShouldNotBeNull();
      askAgentSession.ConversationAgentContext.ShouldNotBeSameAs(firstAgentContext);
      askAgentSession.AskConversationThread.ShouldNotBeNull();
      askAgentSession.AskConversationThread.TurnCount.ShouldBe(0);
      string schemaDetail = pageContextAIFunction.GetType().FullName
        + " same=" + askAgentSession.BuiltTools.Contains(pageContextAIFunction);
      Action readSchema = () => _ = pageContextAIFunction.JsonSchema.GetRawText();
      Should.Throw<ObjectDisposedException>(readSchema, schemaDetail);
      await AwaitCancelledTurnAsync(turn).ConfigureAwait(false);
      heldChatClient.CancelledTaskCompletionSource.Task.IsCompleted.ShouldBeTrue();
    }

    using HeldChatClient closingHeldChatClient = new();
    using SessionHost closeSessionHost = new(closingHeldChatClient);
    using IServiceScope closeServiceScope = closeSessionHost.CreateScope();
    IServiceProvider closeServiceProvider = closeServiceScope.ServiceProvider;
    await PrepareAsync(closeServiceProvider).ConfigureAwait(false);
    AskAgentSession closeAskAgentSession = closeServiceProvider.GetRequiredService<AskAgentSession>();
    AgentAsk? closedAgentAsk = null;
    Action<AgentAsk?> closeCapture = agentAsk => closedAgentAsk = agentAsk;
    (InteractiveHtmlRenderer closeInteractiveHtmlRenderer, HtmlRootComponent _, AgentAsk closeAgentAsk) =
      await MountAsync(closeServiceProvider, closeCapture).ConfigureAwait(false);
    await using (closeInteractiveHtmlRenderer)
    {
      await InteractiveHtmlRenderer.InvokeAfterRenderAsync(closeAgentAsk, firstRender: true).ConfigureAwait(false);
      AgentContext streamingAgentContext = closeAskAgentSession.ConversationAgentContext.ShouldNotBeNull();
      Task turn = Task.CompletedTask;
      void Send() => turn = streamingAgentContext.SendMessageAsync("Still going.");
      await closeInteractiveHtmlRenderer.Dispatcher.InvokeAsync(Send).ConfigureAwait(false);
      await closingHeldChatClient.StartedTaskCompletionSource.Task.WaitAsync(Timeout).ConfigureAwait(false);

      await closeServiceProvider.GetRequiredService<ISender<ClientPipeline>>()
        .Send(new AgentSurfaceState.CloseAskPanelActionSet.Action())
        .ConfigureAwait(false);
      await SetShownAsync(closeServiceProvider, closeInteractiveHtmlRenderer, show: false, () => closedAgentAsk).ConfigureAwait(false);
      closeAskAgentSession.AgentUIAgent.ShouldBeNull();
      await AwaitCancelledTurnAsync(turn).ConfigureAwait(false);
      closingHeldChatClient.CancelledTaskCompletionSource.Task.IsCompleted.ShouldBeTrue();
    }

    using HeldChatClient circuitHeldChatClient = new();
    using SessionHost circuitSessionHost = new(circuitHeldChatClient);
    using IServiceScope circuitServiceScope = circuitSessionHost.CreateScope();
    IServiceProvider circuitServiceProvider = circuitServiceScope.ServiceProvider;
    await PrepareAsync(circuitServiceProvider).ConfigureAwait(false);
    AskAgentSession circuitAskAgentSession = circuitServiceProvider.GetRequiredService<AskAgentSession>();
    (InteractiveHtmlRenderer circuitInteractiveHtmlRenderer, HtmlRootComponent _, AgentAsk circuitAgentAsk) =
      await MountAsync(circuitServiceProvider).ConfigureAwait(false);
    AgentContext circuitConversationAgentContext;
    AIFunction circuitPageAIFunction;
    Task circuitTurn;
    await using (circuitInteractiveHtmlRenderer)
    {
      await InteractiveHtmlRenderer.InvokeAfterRenderAsync(circuitAgentAsk, firstRender: true).ConfigureAwait(false);
      circuitConversationAgentContext = circuitAskAgentSession.ConversationAgentContext.ShouldNotBeNull();
      circuitPageAIFunction = circuitAskAgentSession.BuiltTools.Single(aiTool => aiTool.Name == PageAgentContext.ToolName)
        .ShouldBeAssignableTo<AIFunction>();
      circuitTurn = Task.CompletedTask;
      void SendCircuit() => circuitTurn = circuitConversationAgentContext.SendMessageAsync("Outlive the panel.");
      await circuitInteractiveHtmlRenderer.Dispatcher.InvokeAsync(SendCircuit).ConfigureAwait(false);
      await circuitHeldChatClient.StartedTaskCompletionSource.Task.WaitAsync(Timeout).ConfigureAwait(false);
      circuitTurn.IsCompleted.ShouldBeFalse();
    }

    circuitHeldChatClient.CancelledTaskCompletionSource.Task.IsCompleted.ShouldBeFalse();
    circuitAskAgentSession.ConversationAgentContext.ShouldBeSameAs(circuitConversationAgentContext);
    circuitServiceScope.Dispose();
    await AwaitCancelledTurnAsync(circuitTurn).ConfigureAwait(false);
    circuitHeldChatClient.CancelledTaskCompletionSource.Task.IsCompleted.ShouldBeTrue();
    circuitAskAgentSession.AgentUIAgent.ShouldBeNull();
    circuitAskAgentSession.BuiltTools.ShouldBeEmpty();
    Action readCircuitSchema = () => _ = circuitPageAIFunction.JsonSchema.GetRawText();
    Should.Throw<ObjectDisposedException>(readCircuitSchema, circuitPageAIFunction.GetType().FullName);
  }

  private static async Task PrepareAsync(IServiceProvider serviceProvider)
  {
    await serviceProvider.GetRequiredService<ISender<ClientPipeline>>()
      .Send(new AgentSurfaceState.LoadChatConfigurationActionSet.Action())
      .ConfigureAwait(false);
    serviceProvider.GetRequiredService<IStore>().GetState<AgentSurfaceState>().ChatCatalogAgentReadiness
      .ShouldBe(CatalogAgentReadiness.Configured);
    await serviceProvider.GetRequiredService<ISender<ClientPipeline>>()
      .Send(new AgentSurfaceState.OpenAskPanelActionSet.Action())
      .ConfigureAwait(false);
  }

  private static async Task<(InteractiveHtmlRenderer Renderer, HtmlRootComponent Root, AgentAsk Ask)> MountAsync(
    IServiceProvider serviceProvider,
    Action<AgentAsk?>? capture = null)
  {
    AgentAsk? agentAsk = null;
    Action<AgentAsk?> remember = componentAgentAsk =>
    {
      agentAsk = componentAgentAsk;
      capture?.Invoke(componentAgentAsk);
    };
    InteractiveHtmlRenderer interactiveHtmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    HtmlRootComponent htmlRootComponent = await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() =>
      interactiveHtmlRenderer.BeginRenderingComponent(
        typeof(RemountHost),
        ParameterView.FromDictionary(Parameters(remember)))).ConfigureAwait(false);
    await htmlRootComponent.QuiescenceTask.ConfigureAwait(false);
    agentAsk.ShouldNotBeNull();
    return (interactiveHtmlRenderer, htmlRootComponent, agentAsk);
  }

  private static async Task SetShownAsync(
    IServiceProvider serviceProvider,
    InteractiveHtmlRenderer interactiveHtmlRenderer,
    bool show,
    Func<AgentAsk?> current)
  {
    AgentAsk? beforeAgentAsk = current();
    RemountSignal remountSignal = serviceProvider.GetRequiredService<RemountSignal>();
    await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() => remountSignal.Set(show)).ConfigureAwait(false);
    DateTime deadline = DateTime.UtcNow.Add(Timeout);
    while (ReferenceEquals(current(), beforeAgentAsk))
    {
      DateTime.UtcNow.ShouldBeLessThan(deadline, show ? "panel did not remount" : "panel did not unmount");
      await Task.Delay(20).ConfigureAwait(false);
    }
  }

  private static Dictionary<string, object?> Parameters(Action<AgentAsk?> capture) =>
    new()
    {
      [nameof(RemountHost.Capture)] = capture,
    };

  private static string DiagnosticText(RecordingRuntime recordingRuntime)
  {
    List<string> lines = [];
    foreach ((string identifier, object?[] arguments) in recordingRuntime.Calls)
    {
      if (identifier == AskDiagnostics.HookName
        && arguments.Length == 2
        && arguments[1] is string message)
      {
        lines.Add(message);
      }
    }

    return string.Join('\n', lines);
  }

  private static async Task AwaitCancelledTurnAsync(Task turn)
  {
    try
    {
      await turn.WaitAsync(Timeout).ConfigureAwait(false);
    }
    catch (OperationCanceledException)
    {
    }
  }

  private static void ApprovePending(AgentContext conversationAgentContext)
  {
    foreach (ConversationTurn conversationTurn in conversationAgentContext.Turns)
    {
      foreach (ContentBlock contentBlock in conversationTurn.ResponseBlocks)
      {
        if (contentBlock is FunctionApprovalBlock functionApprovalBlock && functionApprovalBlock.Status == ApprovalStatus.Pending)
        {
          functionApprovalBlock.Approve();
          return;
        }
      }
    }

    throw new InvalidOperationException("No pending navigate approval.");
  }

  private static Task<IReadOnlyList<CatalogAgentTool>> SelectAsync(
    IServiceProvider serviceProvider,
    AuthenticationState authenticationState,
    IAuthorizationService authorizationService,
    string path,
    AgentEditMode agentEditMode = AgentEditMode.AutomaticallyEdit) =>
    CatalogAgentToolSet.SelectAsync(
      authenticationState.User,
      authorizationService,
      serviceProvider.GetRequiredService<IActionCatalog>().Entries,
      path,
      agentEditMode,
      CancellationToken.None);

  private static AIFunctionArguments Arguments(IServiceProvider serviceProvider) =>
    new(new Dictionary<string, object?>
    {
      ["name"] = "Ada Lovelace",
      ["description"] = "Computes.",
    })
    {
      Services = serviceProvider,
    };

}
