#region Purpose
// Holds one WebMCP tool call until the person approves or rejects that exact call in the shell.
#endregion

#region Design
// One slot, correlated by id. TryBegin hands the dispatcher a fresh call id and its own decision
// task; a second call while the slot is taken is refused (the dispatcher returns a "waiting for
// confirmation" error) so it can never overwrite the call the person is looking at. Complete
// resolves only the call with the matching id and frees the slot; a stale id is a no-op, so a
// late click cannot release a different call. Navigation cancels by completing the id with false.
// Continuations run asynchronously so Execute is not nested inside the resolve handler. The lock
// matters only for the multi-threaded test host; the browser is single-threaded.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public sealed class WebMcpApprovalGate
{
  private readonly Lock SyncLock = new();
  private WebMcpCallId? PendingId;
  private TaskCompletionSource<bool>? PendingDecisionTaskCompletionSource;

  public bool TryBegin(out WebMcpCallId callId, out Task<bool> decision)
  {
    lock (SyncLock)
    {
      if (PendingId is not null)
      {
        callId = default;
        decision = Task.FromResult(false);
        return false;
      }

      callId = WebMcpCallId.New();
      PendingId = callId;
      PendingDecisionTaskCompletionSource = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
      decision = PendingDecisionTaskCompletionSource.Task;
      return true;
    }
  }

  public bool Complete(WebMcpCallId callId, bool approved)
  {
    TaskCompletionSource<bool>? decisionTaskCompletionSource;
    lock (SyncLock)
    {
      if (PendingId != callId)
      {
        return false;
      }

      decisionTaskCompletionSource = PendingDecisionTaskCompletionSource;
      PendingId = null;
      PendingDecisionTaskCompletionSource = null;
    }

    decisionTaskCompletionSource?.TrySetResult(approved);
    return true;
  }
}
