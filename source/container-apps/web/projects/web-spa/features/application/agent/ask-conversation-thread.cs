#region Purpose
// In-memory transcript of one Ask conversation, kept outside the panel so a rebuilt agent restores it.
#endregion

#region Design
// UIAgent writes a turn here only after it finishes streaming: AppendUserMessage, AppendUpdate for
// every later message and response update, then CompleteTurn. GetUpdates returns committed turns
// only, so a turn cut off by close or navigation is not replayed. UIAgent.RestoreAsync rebuilds
// both the model history and the rendered blocks from GetUpdates, so the model sees prior turns.
// The relay holds no server-side conversation, so IsStateful is false and ConversationId is null.
// An approval request that was never answered (the panel closed while it waited) is left out of
// GetUpdates: replaying it would draw a Pending card nobody can answer and would send the model a
// request with no response. Answered approvals are replayed; ApprovalAnswer reports the recorded
// decision so the restored card shows it instead of Approve and Reject buttons.
// Memory only, scoped to the WASM app (the circuit). A reload starts empty.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public sealed class AskConversationThread : IConversationThread
{
  private readonly List<ChatResponseUpdate> Committed = [];
  private readonly List<ChatResponseUpdate> Pending = [];

  public string ThreadId { get; } = Guid.CreateVersion7().ToString();

  public bool IsStateful => false;

  public string? ConversationId => null;

  public int TurnCount { get; private set; }

  public void AppendUserMessage(ChatMessage message)
  {
    ArgumentNullException.ThrowIfNull(message);
    Pending.Clear();
    Pending.Add
    (
      new ChatResponseUpdate
      {
        Role = message.Role,
        MessageId = message.MessageId,
        Contents = [.. message.Contents],
      }
    );
  }

  public void AppendUpdate(ChatResponseUpdate update)
  {
    ArgumentNullException.ThrowIfNull(update);
    Pending.Add(update);
  }

  public void CompleteTurn()
  {
    Committed.AddRange(Pending);
    Pending.Clear();
    TurnCount++;
  }

  public IReadOnlyList<ChatResponseUpdate> GetUpdates()
  {
    HashSet<string> answered = AnsweredRequestIds();
    List<ChatResponseUpdate> updates = [];
    foreach (ChatResponseUpdate chatResponseUpdate in Committed)
    {
      bool dangling = false;
      foreach (AIContent aiContent in chatResponseUpdate.Contents)
      {
        if (aiContent is ToolApprovalRequestContent toolApprovalRequestContent && !answered.Contains(toolApprovalRequestContent.RequestId))
        {
          dangling = true;
          break;
        }
      }

      if (!dangling)
      {
        updates.Add(chatResponseUpdate);
        continue;
      }

      List<AIContent> kept = [];
      foreach (AIContent contentAIContent in chatResponseUpdate.Contents)
      {
        if (contentAIContent is ToolApprovalRequestContent requestToolApprovalRequestContent && !answered.Contains(requestToolApprovalRequestContent.RequestId))
        {
          continue;
        }

        kept.Add(contentAIContent);
      }

      if (kept.Count == 0)
      {
        continue;
      }

      ChatResponseUpdate trimmedChatResponseUpdate = chatResponseUpdate.Clone();
      trimmedChatResponseUpdate.Contents = kept;
      updates.Add(trimmedChatResponseUpdate);
    }

    return updates;
  }

  public bool? ApprovalAnswer(string requestId)
  {
    foreach (ChatResponseUpdate chatResponseUpdate in Committed)
    {
      foreach (AIContent aiContent in chatResponseUpdate.Contents)
      {
        if (aiContent is ToolApprovalResponseContent toolApprovalResponseContent
          && string.Equals(toolApprovalResponseContent.RequestId, requestId, StringComparison.Ordinal))
        {
          return toolApprovalResponseContent.Approved;
        }
      }
    }

    return null;
  }

  private HashSet<string> AnsweredRequestIds()
  {
    HashSet<string> answered = [];
    foreach (ChatResponseUpdate chatResponseUpdate in Committed)
    {
      foreach (AIContent aiContent in chatResponseUpdate.Contents)
      {
        if (aiContent is ToolApprovalResponseContent toolApprovalResponseContent)
        {
          answered.Add(toolApprovalResponseContent.RequestId);
        }
      }
    }

    return answered;
  }
}
