#region Purpose
// The approval cards' keyboard default (task 616): Approve for every tool but a destructive contract, one focus request per pending approval, Escape rejects, and a restored thread moves no focus.
#endregion

#region Design
// The default is AgentApprovalFocus over the real catalog plus ClearChatTarget, the [Destructive]
// contract the template ships (its action is not a catalog action, so the entry is built the way
// generated code does, as CatalogAgent_Should's hints test does). Built-ins, a non-destructive
// action by alias or dotted name, a Prefill name, and an unknown name all focus Approve.
// The Ask case runs the panel the way the tool-name test does: a scripted client calls the
// approval-required capture tool, and the after-render the circuit would run consumes the focus
// request once. RecordingRuntime records the module call (module:FocusApproval), which is the
// browser step approval-focus.ts takes. Enter on the card does nothing; Escape rejects with the
// same answer as Reject. Close, release, and reopen restore the thread, and that restored card
// asks for no focus. The browser behavior itself (what gets focus, the composer guard) is the
// Playwright proof in ask-approval-focus-playwright-tests.cs.
// The WebMCP case renders the banner over a catalog that holds only ClearChatTarget: navigate
// gets approve and one focus request per call id, Escape answers the gate with a rejection, and
// the destructive tool gets none. This file is a project test, not a standalone runfile.
#endregion

namespace AskAgentSession_;

internal partial class AskAgentSession_Should_
{
  private const string FocusApprovalCall = "module:FocusApproval";

  [Proves(typeof(AgentApprovalFocus), nameof(AgentApprovalFocus.DefaultFor))]
  public static Task Approval_Default_Should_Be_Approve_Unless_The_Contract_Is_Destructive()
  {
    using AliasCallChatClient aliasCallChatClient = new(CaptureWireName);
    using SessionHost sessionHost = new(aliasCallChatClient);
    using IServiceScope serviceScope = sessionHost.CreateScope();
    IActionCatalog actionCatalog = serviceScope.ServiceProvider.GetRequiredService<IActionCatalog>();
    AgentApprovalFocus agentApprovalFocus = new([.. actionCatalog.Entries, ClearChatTargetEntry()]);

    agentApprovalFocus.DefaultFor(AgentNavigate.ToolName).ShouldBe(AgentApprovalFocus.ApproveDefault);
    agentApprovalFocus.DefaultFor(AgentSiteMap.ToolName).ShouldBe(AgentApprovalFocus.ApproveDefault);
    agentApprovalFocus.DefaultFor(PageAgentContext.ToolName).ShouldBe(AgentApprovalFocus.ApproveDefault);
    agentApprovalFocus.DefaultFor(CaptureWireName).ShouldBe(AgentApprovalFocus.ApproveDefault);
    agentApprovalFocus.DefaultFor(CaptureCatalogName).ShouldBe(AgentApprovalFocus.ApproveDefault);
    agentApprovalFocus.DefaultFor("Nope_Missing").ShouldBe(AgentApprovalFocus.ApproveDefault);
    agentApprovalFocus.DefaultFor(null).ShouldBe(AgentApprovalFocus.ApproveDefault);
    foreach (ActionCatalogEntry actionCatalogEntry in actionCatalog.Entries)
    {
      if (FormPrefill.IsEditFormSubmit(actionCatalogEntry.ActionType))
      {
        string prefillName = FormPrefill.ToolName(actionCatalogEntry.Name);
        agentApprovalFocus.DefaultFor(CatalogToolName.ToWire(prefillName)).ShouldBe(AgentApprovalFocus.ApproveDefault, prefillName);
      }
    }

    agentApprovalFocus.IsDestructive(ClearChatTargetName).ShouldBeTrue();
    agentApprovalFocus.DefaultFor(ClearChatTargetName).ShouldBe(AgentApprovalFocus.NoDefault);
    agentApprovalFocus.DefaultFor(CatalogToolName.ToWire(ClearChatTargetName)).ShouldBe(AgentApprovalFocus.NoDefault);
    agentApprovalFocus.DefaultFor(ClearChatTargetName).ShouldBe(AgentApprovalFocus.NoDefault, "a cached answer is the same answer");
    return Task.CompletedTask;
  }

  [Proves(typeof(AskAgentSession), nameof(AskAgentSession.ApprovalDefault))]
  public static async Task Ask_Card_Should_Ask_For_Approve_Focus_Once_Reject_On_Escape_And_Not_Refocus_A_Restored_Thread()
  {
    using AliasCallChatClient aliasCallChatClient = new(CaptureWireName);
    using SessionHost sessionHost = new(aliasCallChatClient);
    using IServiceScope serviceScope = sessionHost.CreateScope();
    IServiceProvider serviceProvider = serviceScope.ServiceProvider;
    await PrepareAsync(serviceProvider).ConfigureAwait(false);
    AskAgentSession askAgentSession = serviceProvider.GetRequiredService<AskAgentSession>();
    askAgentSession.ApprovalDefault(CaptureWireName).ShouldBe(AgentApprovalFocus.ApproveDefault);
    RecordingRuntime recordingRuntime = sessionHost.RecordingRuntime;
    AgentAsk? agentAsk = null;
    (InteractiveHtmlRenderer interactiveHtmlRenderer, HtmlRootComponent htmlRootComponent, AgentAsk mountedAgentAsk) =
      await MountAsync(serviceProvider, componentAgentAsk => agentAsk = componentAgentAsk).ConfigureAwait(false);
    agentAsk = mountedAgentAsk;
    await using (interactiveHtmlRenderer)
    {
      await InteractiveHtmlRenderer.InvokeAfterRenderAsync(agentAsk, firstRender: true).ConfigureAwait(false);
      FocusRequests(recordingRuntime).ShouldBe(0, "an idle panel asks for no approval focus");
      AgentContext liveAgentContext = askAgentSession.ConversationAgentContext.ShouldNotBeNull();
      Task turn = Task.CompletedTask;
      void Send() => turn = liveAgentContext.SendMessageAsync("Take a screenshot.");
      await interactiveHtmlRenderer.Dispatcher.InvokeAsync(Send).ConfigureAwait(false);

      DateTime deadline = DateTime.UtcNow.Add(Timeout);
      while (FocusRequests(recordingRuntime) == 0)
      {
        DateTime.UtcNow.ShouldBeLessThan(deadline, "the pending approval asked for no focus");
        await AfterRenderAsync(interactiveHtmlRenderer, agentAsk).ConfigureAwait(false);
        await Task.Delay(20).ConfigureAwait(false);
      }

      liveAgentContext.Status.ShouldBe(ConversationStatus.AwaitingInput);
      LastFocusSelector(recordingRuntime).ShouldBe(".twe-agent-ask [data-approval-card]");
      await AfterRenderAsync(interactiveHtmlRenderer, agentAsk).ConfigureAwait(false);
      await AfterRenderAsync(interactiveHtmlRenderer, agentAsk).ConfigureAwait(false);
      FocusRequests(recordingRuntime).ShouldBe(1, "one pending approval asks for focus once");

      string pending = await MarkupAsync(interactiveHtmlRenderer, htmlRootComponent, "AgentApprove").ConfigureAwait(false);
      pending.ShouldContain("data-approval-card=\"true\"");
      pending.ShouldContain($"data-approval-default=\"{AgentApprovalFocus.ApproveDefault}\"");
      pending.ShouldContain("data-approval-approve=\"true\"");
      pending.ShouldContain("tabindex=\"-1\"");

      FunctionApprovalBlock functionApprovalBlock = PendingApproval(liveAgentContext);
      await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() =>
        agentAsk.OnApprovalKeyDown(new KeyboardEventArgs { Key = "a" }, functionApprovalBlock)).ConfigureAwait(false);
      functionApprovalBlock.Status.ShouldBe(ApprovalStatus.Pending, "only Escape answers the card");
      await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() =>
        agentAsk.OnApprovalKeyDown(new KeyboardEventArgs { Key = "Escape" }, functionApprovalBlock)).ConfigureAwait(false);
      await turn.WaitAsync(Timeout).ConfigureAwait(false);
      functionApprovalBlock.Status.ShouldBe(ApprovalStatus.Rejected);
      liveAgentContext.Status.ShouldBe(ConversationStatus.Idle);
      askAgentSession.AskConversationThread.ShouldNotBeNull()
        .ApprovalAnswer(functionApprovalBlock.ApprovalRequest.RequestId).ShouldBe(false, "Escape records the same answer as Reject");

      await SetShownAsync(serviceProvider, interactiveHtmlRenderer, show: false, () => agentAsk).ConfigureAwait(false);
      askAgentSession.Release();
      await SetShownAsync(serviceProvider, interactiveHtmlRenderer, show: true, () => agentAsk).ConfigureAwait(false);
      agentAsk.ShouldNotBeNull();
      await InteractiveHtmlRenderer.InvokeAfterRenderAsync(agentAsk, firstRender: true).ConfigureAwait(false);
      string restored = await MarkupAsync(interactiveHtmlRenderer, htmlRootComponent, "AgentApprovalStatus").ConfigureAwait(false);
      restored.ShouldNotContain("data-qa=\"AgentApprove\"");
      await AfterRenderAsync(interactiveHtmlRenderer, agentAsk).ConfigureAwait(false);
      FocusRequests(recordingRuntime).ShouldBe(1, "a restored thread moves no focus");
    }
  }

  [Proves(typeof(AgentApprovalFocus), nameof(AgentApprovalFocus.DefaultFor))]
  public static async Task WebMcp_Banner_Should_Focus_Approve_For_Navigate_Reject_On_Escape_And_Give_A_Destructive_Tool_No_Default()
  {
    using AliasCallChatClient aliasCallChatClient = new(CaptureWireName);
    using SessionHost sessionHost = new(aliasCallChatClient, static serviceCollection =>
    {
      serviceCollection.AddSingleton<IActionCatalog>(new FocusActionCatalog([ClearChatTargetEntry()]));
      serviceCollection.AddScoped<WebMcpApprovalGate>();
    });
    using IServiceScope serviceScope = sessionHost.CreateScope();
    IServiceProvider serviceProvider = serviceScope.ServiceProvider;
    RecordingRuntime recordingRuntime = sessionHost.RecordingRuntime;
    WebMcpApprovalGate webMcpApprovalGate = serviceProvider.GetRequiredService<WebMcpApprovalGate>();
    AgentSurfaceState agentSurfaceState = serviceProvider.GetRequiredService<IStore>().GetState<AgentSurfaceState>();
    TimeWarp.Architecture.Components.WebMcpAgentSurface? webMcpAgentSurface = null;
    InteractiveHtmlRenderer interactiveHtmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    await using (interactiveHtmlRenderer)
    {
      HtmlRootComponent htmlRootComponent = await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() =>
        interactiveHtmlRenderer.BeginRenderingComponent(
          typeof(WebMcpSurfaceHost),
          ParameterView.FromDictionary(new Dictionary<string, object?>
          {
            [nameof(WebMcpSurfaceHost.Capture)] = (Action<TimeWarp.Architecture.Components.WebMcpAgentSurface>)(componentWebMcpAgentSurface => webMcpAgentSurface = componentWebMcpAgentSurface),
          }))).ConfigureAwait(false);
      await htmlRootComponent.QuiescenceTask.ConfigureAwait(false);
      TimeWarp.Architecture.Components.WebMcpAgentSurface mountedWebMcpAgentSurface = webMcpAgentSurface.ShouldNotBeNull();
      await AfterRenderAsync(interactiveHtmlRenderer, mountedWebMcpAgentSurface).ConfigureAwait(false);
      FocusRequests(recordingRuntime).ShouldBe(0, "no banner asks for no focus");

      webMcpApprovalGate.TryBegin(out WebMcpCallId navigateWebMcpCallId, out Task<bool> navigateDecision).ShouldBeTrue();
      await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() =>
        agentSurfaceState.ShowApproval(navigateWebMcpCallId, AgentNavigate.ToolName, "{\"url\":\"/Settings\"}")).ConfigureAwait(false);
      string navigateBanner = await MarkupAsync(interactiveHtmlRenderer, htmlRootComponent, "WebMcpApprove").ConfigureAwait(false);
      navigateBanner.ShouldContain($"data-approval-default=\"{AgentApprovalFocus.ApproveDefault}\"");
      navigateBanner.ShouldContain("data-approval-approve=\"true\"");
      await AfterRenderAsync(interactiveHtmlRenderer, mountedWebMcpAgentSurface).ConfigureAwait(false);
      await AfterRenderAsync(interactiveHtmlRenderer, mountedWebMcpAgentSurface).ConfigureAwait(false);
      FocusRequests(recordingRuntime).ShouldBe(1, "one call id asks for focus once");
      LastFocusSelector(recordingRuntime).ShouldBe(".twe-webmcp-approval[data-approval-card]");

      await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() =>
        mountedWebMcpAgentSurface.OnApprovalKeyDownAsync(new KeyboardEventArgs { Key = "Enter" }, navigateWebMcpCallId)).ConfigureAwait(false);
      navigateDecision.IsCompleted.ShouldBeFalse("Enter on the banner itself answers nothing");
      await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() =>
        mountedWebMcpAgentSurface.OnApprovalKeyDownAsync(new KeyboardEventArgs { Key = "Escape" }, navigateWebMcpCallId)).ConfigureAwait(false);
      (await navigateDecision.WaitAsync(Timeout).ConfigureAwait(false)).ShouldBeFalse("Escape rejects");
      agentSurfaceState.PendingWebMcpCallId.ShouldBeNull();

      webMcpApprovalGate.TryBegin(out WebMcpCallId clearWebMcpCallId, out Task<bool> clearDecision).ShouldBeTrue();
      await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() =>
        agentSurfaceState.ShowApproval(clearWebMcpCallId, ClearChatTargetName, "{}")).ConfigureAwait(false);
      string clearBanner = await MarkupAsync(interactiveHtmlRenderer, htmlRootComponent, "WebMcpApprove").ConfigureAwait(false);
      clearBanner.ShouldContain($"data-approval-default=\"{AgentApprovalFocus.NoDefault}\"");
      await AfterRenderAsync(interactiveHtmlRenderer, mountedWebMcpAgentSurface).ConfigureAwait(false);
      FocusRequests(recordingRuntime).ShouldBe(2, "a new call id asks again; the module focuses the banner, not a button");
      await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() =>
        agentSurfaceState.ResolveApproval(clearWebMcpCallId, approved: true)).ConfigureAwait(false);
      (await clearDecision.WaitAsync(Timeout).ConfigureAwait(false)).ShouldBeTrue("a click still approves a destructive tool");
    }
  }

  private const string ClearChatTargetName = "ChatTarget.ClearChatTarget";

  private static ActionCatalogEntry ClearChatTargetEntry() =>
    new
    (
      ClearChatTargetName,
      "Clear the stored site chat target.",
      [],
      ActionVisibility.Agent,
      typeof(ChatTargetState),
      typeof(ChatTargetState.ClearChatTargetActionSet.Action),
      [],
      "{}",
      static (_, _, _) => Task.CompletedTask,
      null
    );

  private static Task AfterRenderAsync(InteractiveHtmlRenderer interactiveHtmlRenderer, ComponentBase componentBase) =>
    interactiveHtmlRenderer.Dispatcher.InvokeAsync(() => InteractiveHtmlRenderer.InvokeAfterRenderAsync(componentBase));

  private static int FocusRequests(RecordingRuntime recordingRuntime) =>
    recordingRuntime.Calls.ToArray().Count(static call => call.Identifier == FocusApprovalCall);

  private static string? LastFocusSelector(RecordingRuntime recordingRuntime) =>
    recordingRuntime.Calls.ToArray().Last(static call => call.Identifier == FocusApprovalCall).Arguments.SingleOrDefault() as string;

  private static FunctionApprovalBlock PendingApproval(AgentContext conversationAgentContext)
  {
    foreach (ConversationTurn conversationTurn in conversationAgentContext.Turns)
    {
      foreach (ContentBlock contentBlock in conversationTurn.ResponseBlocks)
      {
        if (contentBlock is FunctionApprovalBlock functionApprovalBlock && functionApprovalBlock.Status == ApprovalStatus.Pending)
        {
          return functionApprovalBlock;
        }
      }
    }

    throw new InvalidOperationException("No pending approval.");
  }

  private sealed class FocusActionCatalog(IReadOnlyList<ActionCatalogEntry> entries) : IActionCatalog
  {
    public IReadOnlyList<ActionCatalogEntry> Entries { get; } = entries;

    public ActionCatalogEntry? Find(string name) => Entries.FirstOrDefault(actionCatalogEntry => actionCatalogEntry.Name == name);
  }

  private sealed class WebMcpSurfaceHost : ComponentBase
  {
    [Parameter] public Action<TimeWarp.Architecture.Components.WebMcpAgentSurface>? Capture { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<TimeWarp.Architecture.Components.WebMcpAgentSurface>(0);
      builder.AddComponentReferenceCapture(1, instance => Capture?.Invoke((TimeWarp.Architecture.Components.WebMcpAgentSurface)instance));
      builder.CloseComponent();
    }
  }
}
