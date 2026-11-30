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

/// <summary>One leave-question wait per store.</summary>
internal static class LeavePromptSessions
{
  private static readonly ConditionalWeakTable<IStore, Slot> Slots = new();

  public static int Begin(IStore store)
  {
    ArgumentNullException.ThrowIfNull(store);
    Slot slot = Slots.GetOrCreateValue(store);
    lock (slot.Gate)
    {
      slot.ActiveId++;
      slot.Active = new TaskCompletionSource<bool?>(TaskCreationOptions.RunContinuationsAsynchronously);
      return slot.ActiveId;
    }
  }

  public static Task<bool?> Answer(IStore store, int promptId)
  {
    ArgumentNullException.ThrowIfNull(store);
    Slot slot = Slots.GetOrCreateValue(store);
    lock (slot.Gate)
    {
      if (slot.Active is null || slot.ActiveId != promptId)
      {
        return Task.FromResult<bool?>(null);
      }

      return slot.Active.Task;
    }
  }

  public static bool TryComplete(IStore store, int promptId, bool leave)
  {
    ArgumentNullException.ThrowIfNull(store);
    Slot slot = Slots.GetOrCreateValue(store);
    TaskCompletionSource<bool?>? active;
    lock (slot.Gate)
    {
      if (slot.Active is null || slot.ActiveId != promptId || slot.Active.Task.IsCompleted)
      {
        return false;
      }

      active = slot.Active;
    }

    return active.TrySetResult(leave);
  }

  public static void Abandon(IStore store, int promptId)
  {
    ArgumentNullException.ThrowIfNull(store);
    Slot slot = Slots.GetOrCreateValue(store);
    TaskCompletionSource<bool?>? active;
    lock (slot.Gate)
    {
      if (slot.Active is null || slot.ActiveId != promptId || slot.Active.Task.IsCompleted)
      {
        return;
      }

      active = slot.Active;
    }

    active.TrySetResult(null);
  }

  private sealed class Slot
  {
    public object Gate { get; } = new();

    public int ActiveId { get; set; }

    public TaskCompletionSource<bool?>? Active { get; set; }
  }
}
