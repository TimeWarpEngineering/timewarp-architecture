#region Purpose
// Holds FilterBar's search timer so a pause in typing raises one callback.
#endregion

#region Design
// The wait lives here, not on the page. A page-level timer would be local UI state, and a
// per-keystroke callback would fetch once per character. The page only dispatches an action
// when this type publishes. TimeProvider is the clock so a test completes the wait without
// sleeping. Each schedule cancels the previous wait. An immediate schedule (cleared text)
// publishes without waiting. Cancel drops a pending wait without publishing; FilterBar
// uses that when the text matches the last published value. Dispose cancels the pending
// wait and drops later schedules. FilterBar sends the publish through ComponentBase.InvokeAsync.
#endregion

namespace TimeWarp.Architecture.Components;

internal sealed class SearchDebouncer : IDisposable
{
  private readonly TimeProvider ClockTimeProvider;
  private CancellationTokenSource? PendingCancellationTokenSource;
  private int Disposed;

  public SearchDebouncer(TimeProvider clockTimeProvider)
  {
    ClockTimeProvider = clockTimeProvider;
  }

  public async Task ScheduleAsync(string text, TimeSpan delay, bool immediate, Func<string, Task> publish)
  {
    CancelPending();
    if (Volatile.Read(ref Disposed) != 0)
    {
      return;
    }

    if (immediate || delay <= TimeSpan.Zero)
    {
      await publish(text);
      return;
    }

    CancellationTokenSource cancellationTokenSource = new();
    CancellationToken cancellationToken = cancellationTokenSource.Token;
    PendingCancellationTokenSource = cancellationTokenSource;
    try
    {
      await Task.Delay(delay, ClockTimeProvider, cancellationToken);
      if (Volatile.Read(ref Disposed) != 0 || cancellationToken.IsCancellationRequested)
      {
        return;
      }

      if (ReferenceEquals(PendingCancellationTokenSource, cancellationTokenSource))
      {
        PendingCancellationTokenSource = null;
      }

      await publish(text);
    }
    catch (OperationCanceledException)
    {
    }
    finally
    {
      if (ReferenceEquals(PendingCancellationTokenSource, cancellationTokenSource))
      {
        PendingCancellationTokenSource = null;
      }

      cancellationTokenSource.Dispose();
    }
  }

  public void Cancel() => CancelPending();

  public void Dispose()
  {
    if (Interlocked.Exchange(ref Disposed, 1) != 0)
    {
      return;
    }

    PendingCancellationTokenSource?.Cancel();
    PendingCancellationTokenSource?.Dispose();
    PendingCancellationTokenSource = null;
  }

  private void CancelPending()
  {
    if (PendingCancellationTokenSource is null)
    {
      return;
    }

    CancellationTokenSource cancellationTokenSource = PendingCancellationTokenSource;
    PendingCancellationTokenSource = null;
    cancellationTokenSource.Cancel();
  }
}
