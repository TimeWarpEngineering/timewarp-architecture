#region Purpose
// Tells sign-out when the shell lock has applied ConfirmExternalNavigation in the browser.
#endregion

#region Design
// Task 542 review M3. NavigationLock enables and disables beforeunload in OnAfterRender, after
// the parameter has changed. Sign-out Initializes the dirty bits and re-renders subscribers,
// then waits here before the form POST. A cancelled beforeunload cannot undo the chrome reset
// that already ran, so the prompt is not offered: sign-out discards unsaved edits the same way
// it discards agent drafts. The wait is not state. A clone must not copy it, and a host with
// no lock never notes a prompt, so WaitUntilQuietAsync returns immediately.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

/// <summary>One in-flight wait for the shell lock to drop the browser navigation prompt.</summary>
internal sealed class NavigationPromptGate
{
  private readonly object Gate = new();
  private bool Confirming;
  private TaskCompletionSource? Release;

  /// <summary>True while sign-out is waiting for the lock to apply a clean registry.</summary>
  public bool IsWaiting
  {
    get
    {
      lock (Gate)
      {
        return Release is { Task.IsCompleted: false };
      }
    }
  }

  /// <summary>Records the value the shell lock just applied. False releases a waiter.</summary>
  public void NoteApplied(bool confirming)
  {
    TaskCompletionSource? release = null;
    lock (Gate)
    {
      Confirming = confirming;
      if (!confirming && Release is not null)
      {
        release = Release;
        Release = null;
      }
    }

    release?.TrySetResult();
  }

  /// <summary>Completes when the lock is not currently asking the browser to prompt.</summary>
  public Task WaitUntilQuietAsync()
  {
    lock (Gate)
    {
      if (!Confirming)
      {
        return Task.CompletedTask;
      }

      Release ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
      return Release.Task;
    }
  }
}
