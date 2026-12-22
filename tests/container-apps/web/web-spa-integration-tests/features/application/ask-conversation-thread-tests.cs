#region Purpose
// Review M1/M2: the Ask transcript survives a rebuilt agent, and the model gets the history.
#endregion

#region Design
// No host needed: UIAgent and AgentContext are plain classes. An echo IChatClient records the
// messages it is sent. One agent runs a turn on a thread; a second agent built on the same thread
// restores it through AgentContext.RestoreAsync (the panel's path) and its next request must carry
// the first prompt and answer. Generations map to threads through AskConversationThreads. An
// approval request never answered is left out of the replay; an answered one is replayed and its
// recorded decision is reported.
#endregion

namespace CatalogAgent_;

internal partial class CatalogAgent_Should
{
  public static async Task Rebuilt_Agent_Restores_Turns_And_Sends_The_History()
  {
    AskConversationThreads askConversationThreads = new();
    AskConversationThread askConversationThread = askConversationThreads.For(0);
    askConversationThreads.For(0).ShouldBeSameAs(askConversationThread);

    using EchoChatClient firstEchoChatClient = new();
    using (UIAgent uiAgent = new(firstEchoChatClient, uiAgentOptions => uiAgentOptions.Thread = askConversationThread))
    using (AgentContext agentContext = new(uiAgent))
    {
      await agentContext.SendMessageAsync("first question");
      agentContext.Status.ShouldBe(ConversationStatus.Idle);
    }

    askConversationThread.TurnCount.ShouldBe(1);

    using EchoChatClient secondEchoChatClient = new();
    using UIAgent rebuiltUIAgent = new(secondEchoChatClient, uiAgentOptions => uiAgentOptions.Thread = askConversationThreads.For(0));
    using AgentContext restoredAgentContext = new(rebuiltUIAgent);
    await restoredAgentContext.RestoreAsync();
    restoredAgentContext.Turns.Count.ShouldBe(1);

    await restoredAgentContext.SendMessageAsync("second question");
    string sent = string.Join("|", secondEchoChatClient.LastMessages.Select(chatMessage => $"{chatMessage.Role}:{chatMessage.Text}"));
    sent.ShouldContain("user:first question");
    sent.ShouldContain("assistant:echo first question");
    sent.ShouldContain("user:second question");
    askConversationThread.TurnCount.ShouldBe(2);

    AskConversationThread nextAskConversationThread = askConversationThreads.For(1);
    nextAskConversationThread.ShouldNotBeSameAs(askConversationThread);
    nextAskConversationThread.GetUpdates().ShouldBeEmpty();
  }

  public static Task Unanswered_Approval_Is_Not_Replayed_And_Answered_One_Reports_Its_Decision()
  {
    AskConversationThread askConversationThread = new();
    askConversationThread.AppendUserMessage(new ChatMessage(ChatRole.User, "change it"));
    askConversationThread.AppendUpdate(new ChatResponseUpdate(ChatRole.Assistant, "Let me ask."));
    askConversationThread.AppendUpdate(new ChatResponseUpdate
    {
      Role = ChatRole.Assistant,
      Contents = [new ToolApprovalRequestContent("req-1", new FunctionCallContent("call-1", "Counter.IncrementCounter"))],
    });
    askConversationThread.CompleteTurn();

    askConversationThread.ApprovalAnswer("req-1").ShouldBeNull();
    IReadOnlyList<ChatResponseUpdate> replay = askConversationThread.GetUpdates();
    replay.Count.ShouldBe(2);
    replay.SelectMany(chatResponseUpdate => chatResponseUpdate.Contents).OfType<ToolApprovalRequestContent>().ShouldBeEmpty();

    askConversationThread.AppendUserMessage(new ChatMessage(ChatRole.User, [new ToolApprovalResponseContent("req-1", approved: true, new FunctionCallContent("call-1", "Counter.IncrementCounter"))]));
    askConversationThread.AppendUpdate(new ChatResponseUpdate(ChatRole.Assistant, "Done."));
    askConversationThread.CompleteTurn();

    askConversationThread.ApprovalAnswer("req-1").ShouldBe(true);
    askConversationThread.GetUpdates().SelectMany(chatResponseUpdate => chatResponseUpdate.Contents).OfType<ToolApprovalRequestContent>().Count().ShouldBe(1);
    return Task.CompletedTask;
  }

  private sealed class EchoChatClient : IChatClient
  {
    public List<ChatMessage> LastMessages { get; } = [];

    public Task<ChatResponse> GetResponseAsync
    (
      IEnumerable<ChatMessage> messages,
      ChatOptions? options = null,
      CancellationToken cancellationToken = default
    )
    {
      LastMessages.Clear();
      LastMessages.AddRange(messages);
      string prompt = LastMessages.Last(chatMessage => chatMessage.Role == ChatRole.User).Text;
      return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "echo " + prompt)));
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync
    (
      IEnumerable<ChatMessage> messages,
      ChatOptions? options = null,
      [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
      ChatResponse chatResponse = await GetResponseAsync(messages, options, cancellationToken);
      foreach (ChatResponseUpdate chatResponseUpdate in chatResponse.ToChatResponseUpdates())
      {
        yield return chatResponseUpdate;
      }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
  }
}
