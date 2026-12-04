#region Purpose
// The in-flight leave question's wait, keyed by the circuit store.
#endregion

#region Design
// Task 542. The location-changing listener creates a wait, the answer action completes it,
// and cancellation abandons it with null. The wait is not state: a clone must not copy a
// TaskCompletionSource, and a handler must not take a lock the listener holds. Keying by
// IStore keeps one wait per circuit without a DI registration every test host would need.
// Completing a wait that is already done, or that belongs to a different id, does nothing,
// so a late answer cannot unblock a newer question.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

internal static class LeavePromptSessions
{
  private static readonly ConditionalWeakTable<IStore, Slot> SlotsConditionalWeakTable = new();

  public static int Begin(IStore store)
  {
    ArgumentNullException.ThrowIfNull(store);
    Slot slot = SlotsConditionalWeakTable.GetOrCreateValue(store);
    lock (slot.Gate)
    {
      slot.ActiveId++;
      slot.ActiveTaskCompletionSource = new TaskCompletionSource<bool?>(TaskCreationOptions.RunContinuationsAsynchronously);
      return slot.ActiveId;
    }
  }

  public static Task<bool?> Answer(IStore store, int promptId)
  {
    ArgumentNullException.ThrowIfNull(store);
    Slot slot = SlotsConditionalWeakTable.GetOrCreateValue(store);
    lock (slot.Gate)
    {
      if (slot.ActiveTaskCompletionSource is null || slot.ActiveId != promptId)
      {
        return Task.FromResult<bool?>(null);
      }

      return slot.ActiveTaskCompletionSource.Task;
    }
  }

  public static bool TryComplete(IStore store, int promptId, bool leave)
  {
    ArgumentNullException.ThrowIfNull(store);
    Slot slot = SlotsConditionalWeakTable.GetOrCreateValue(store);
    TaskCompletionSource<bool?>? activeTaskCompletionSource;
    lock (slot.Gate)
    {
      if (slot.ActiveTaskCompletionSource is null || slot.ActiveId != promptId || slot.ActiveTaskCompletionSource.Task.IsCompleted)
      {
        return false;
      }

      activeTaskCompletionSource = slot.ActiveTaskCompletionSource;
    }

    return activeTaskCompletionSource.TrySetResult(leave);
  }

  public static void Abandon(IStore store, int promptId)
  {
    ArgumentNullException.ThrowIfNull(store);
    Slot slot = SlotsConditionalWeakTable.GetOrCreateValue(store);
    TaskCompletionSource<bool?>? activeTaskCompletionSource;
    lock (slot.Gate)
    {
      if (slot.ActiveTaskCompletionSource is null || slot.ActiveId != promptId || slot.ActiveTaskCompletionSource.Task.IsCompleted)
      {
        return;
      }

      activeTaskCompletionSource = slot.ActiveTaskCompletionSource;
    }

    activeTaskCompletionSource.TrySetResult(null);
  }

  private sealed class Slot
  {
    public object Gate { get; } = new();

    public int ActiveId { get; set; }

    public TaskCompletionSource<bool?>? ActiveTaskCompletionSource { get; set; }
  }
}
