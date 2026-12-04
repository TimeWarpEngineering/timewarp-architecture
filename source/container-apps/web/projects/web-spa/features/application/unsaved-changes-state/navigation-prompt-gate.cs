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

internal sealed class NavigationPromptGate
{
  private readonly object Gate = new();
  private bool Confirming;
  private TaskCompletionSource? ReleaseTaskCompletionSource;

  public bool IsWaiting
  {
    get
    {
      lock (Gate)
      {
        return ReleaseTaskCompletionSource is { Task.IsCompleted: false };
      }
    }
  }

  public void NoteApplied(bool confirming)
  {
    TaskCompletionSource? releaseTaskCompletionSource = null;
    lock (Gate)
    {
      Confirming = confirming;
      if (!confirming && ReleaseTaskCompletionSource is not null)
      {
        releaseTaskCompletionSource = ReleaseTaskCompletionSource;
        ReleaseTaskCompletionSource = null;
      }
    }

    releaseTaskCompletionSource?.TrySetResult();
  }

  public Task WaitUntilQuietAsync()
  {
    lock (Gate)
    {
      if (!Confirming)
      {
        return Task.CompletedTask;
      }

      ReleaseTaskCompletionSource ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
      return ReleaseTaskCompletionSource.Task;
    }
  }
}
