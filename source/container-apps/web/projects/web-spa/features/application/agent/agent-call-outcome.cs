#region Purpose
// Holds the payload a catalog action wants an agent caller to see after Execute returns.
#endregion

#region Design
// Execute returns no payload. AsyncLocal flows a distinct holder into the awaited handler,
// whose writes remain visible to the caller across continuations. A dispatch outside an
// agent invocation has no holder. Restore the outer call even when execution fails.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public sealed class AgentCallOutcome
{
  private sealed class Holder
  {
    public object? Result { get; set; }
  }

  private readonly AsyncLocal<Holder?> CurrentAsyncLocal = new();

  internal async Task<object?> CaptureAsync(Func<Task> execute)
  {
    Holder? previousHolder = CurrentAsyncLocal.Value;
    Holder holder = new();
    CurrentAsyncLocal.Value = holder;
    try
    {
      await execute();
      return holder.Result;
    }
    finally
    {
      CurrentAsyncLocal.Value = previousHolder;
    }
  }

  public void Set(object result)
  {
    ArgumentNullException.ThrowIfNull(result);
    if (CurrentAsyncLocal.Value is { } holder)
    {
      holder.Result = result;
    }
  }
}
