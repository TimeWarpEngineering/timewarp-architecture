#region Purpose
// The Ask panel shows dotted catalog tool names while the model is offered and calls wire aliases.
#endregion

#region Design
// Task 614. The session host offers Screenshot.CaptureScreenshot as Screenshot_CaptureScreenshot.
// A scripted client calls the alias; the approval card renders the dotted name; the person rejects;
// the panel is closed, the session released, and the panel reopened, so the rebuilt agent restores
// the thread. The restored card still shows the dotted name, and every request the model saw used
// wire names, including the replayed call. This file is a project test, not a standalone runfile.
#endregion

namespace AskAgentSession_;

internal partial class AskAgentSession_Should_
{
  [Proves(typeof(AskAgentSession), nameof(AskAgentSession.DisplayToolName))]
  public static async Task Approval_Card_Should_Show_The_Dotted_Name_Live_And_Restored_While_The_Model_Gets_Aliases()
  {
    using AliasCallChatClient aliasCallChatClient = new(CaptureWireName);
    using SessionHost sessionHost = new(aliasCallChatClient);
    using IServiceScope serviceScope = sessionHost.CreateScope();
    IServiceProvider serviceProvider = serviceScope.ServiceProvider;
    await PrepareAsync(serviceProvider).ConfigureAwait(false);
    AskAgentSession askAgentSession = serviceProvider.GetRequiredService<AskAgentSession>();
    askAgentSession.DisplayToolName(CaptureWireName).ShouldBe(CaptureCatalogName);
    askAgentSession.DisplayToolName(AgentSiteMap.ToolName).ShouldBe(AgentSiteMap.ToolName);
    askAgentSession.DisplayToolName("Nope_Missing").ShouldBe("Nope_Missing");
    AgentAsk? agentAsk = null;
    (InteractiveHtmlRenderer interactiveHtmlRenderer, HtmlRootComponent htmlRootComponent, AgentAsk mountedAgentAsk) =
      await MountAsync(serviceProvider, componentAgentAsk => agentAsk = componentAgentAsk).ConfigureAwait(false);
    agentAsk = mountedAgentAsk;
    await using (interactiveHtmlRenderer)
    {
      await InteractiveHtmlRenderer.InvokeAfterRenderAsync(agentAsk, firstRender: true).ConfigureAwait(false);
      AgentContext liveAgentContext = askAgentSession.ConversationAgentContext.ShouldNotBeNull();
      Task turn = Task.CompletedTask;
      void Send() => turn = liveAgentContext.SendMessageAsync("Take a screenshot.");
      await interactiveHtmlRenderer.Dispatcher.InvokeAsync(Send).ConfigureAwait(false);

      DateTime deadline = DateTime.UtcNow.Add(Timeout);
      while (liveAgentContext.Status != ConversationStatus.AwaitingInput)
      {
        DateTime.UtcNow.ShouldBeLessThan(deadline, "the capture call did not ask for approval");
        await Task.Delay(20).ConfigureAwait(false);
      }

      string pending = await MarkupAsync(interactiveHtmlRenderer, htmlRootComponent, "AgentApprove").ConfigureAwait(false);
      pending.ShouldContain($">{CaptureCatalogName}</strong>");
      pending.ShouldNotContain(CaptureWireName);
      int cardAt = pending.IndexOf("data-qa=\"AgentApproval\"", StringComparison.Ordinal);
      Console.WriteLine("ASK-ALIAS-PROOF card=" + pending[cardAt..Math.Min(pending.Length, cardAt + 240)]);

      await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() => RejectPending(liveAgentContext)).ConfigureAwait(false);
      await turn.WaitAsync(Timeout).ConfigureAwait(false);
      liveAgentContext.Status.ShouldBe(ConversationStatus.Idle);

      await SetShownAsync(serviceProvider, interactiveHtmlRenderer, show: false, () => agentAsk).ConfigureAwait(false);
      askAgentSession.Release();
      askAgentSession.ConversationAgentContext.ShouldBeNull();
      await SetShownAsync(serviceProvider, interactiveHtmlRenderer, show: true, () => agentAsk).ConfigureAwait(false);
      agentAsk.ShouldNotBeNull();
      await InteractiveHtmlRenderer.InvokeAfterRenderAsync(agentAsk, firstRender: true).ConfigureAwait(false);
      askAgentSession.ConversationAgentContext.ShouldNotBeNull().ShouldNotBeSameAs(liveAgentContext);

      string restored = await MarkupAsync(interactiveHtmlRenderer, htmlRootComponent, "AgentApprovalStatus").ConfigureAwait(false);
      restored.ShouldContain($">{CaptureCatalogName}</strong>");
      restored.ShouldNotContain(CaptureWireName);
    }

    aliasCallChatClient.OfferedToolNames.ShouldNotBeEmpty();
    aliasCallChatClient.OfferedToolNames.ShouldAllBe(static name => CatalogToolName.IsWireName(name));
    aliasCallChatClient.OfferedToolNames.ShouldContain(CaptureWireName);
    aliasCallChatClient.CalledToolNames.ShouldContain(CaptureWireName, "the replayed call keeps the alias");
    aliasCallChatClient.CalledToolNames.ShouldNotContain(CaptureCatalogName);
  }

  private const string CaptureWireName = "Screenshot_CaptureScreenshot";

  private const string CaptureCatalogName = "Screenshot.CaptureScreenshot";

  private static async Task<string> MarkupAsync(
    InteractiveHtmlRenderer interactiveHtmlRenderer,
    HtmlRootComponent htmlRootComponent,
    string dataQa)
  {
    DateTime deadline = DateTime.UtcNow.Add(Timeout);
    while (true)
    {
      string markup = await interactiveHtmlRenderer.Dispatcher.InvokeAsync(htmlRootComponent.ToHtmlString).ConfigureAwait(false);
      if (markup.Contains($"data-qa=\"{dataQa}\"", StringComparison.Ordinal))
      {
        return markup;
      }

      DateTime.UtcNow.ShouldBeLessThan(deadline, $"{dataQa} did not render");
      await Task.Delay(20).ConfigureAwait(false);
    }
  }

  private static void RejectPending(AgentContext conversationAgentContext)
  {
    foreach (ConversationTurn conversationTurn in conversationAgentContext.Turns)
    {
      foreach (ContentBlock contentBlock in conversationTurn.ResponseBlocks)
      {
        if (contentBlock is FunctionApprovalBlock functionApprovalBlock && functionApprovalBlock.Status == ApprovalStatus.Pending)
        {
          functionApprovalBlock.Reject("Declined.");
          return;
        }
      }
    }

    throw new InvalidOperationException("No pending approval.");
  }
}
