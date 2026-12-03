#region Purpose
// AnswerLeavePrompt records Stay or Leave and completes the listener's wait.
#endregion

#region Design
// Task 542. The shell buttons dispatch this. A prompt id that is not the open one is a late
// answer (the token was cancelled, or a newer question replaced it) and is ignored: the
// flag stays as it is and the wait is not completed again. Not an ApiHandler.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

partial class UnsavedChangesState
{
  internal static class AnswerLeavePromptActionSet
  {
    [CommandPaletteOptOut("Answers the leave question. The dialog buttons run it.")]
    internal sealed class Action : IBaseAction
    {
      public int PromptId { get; }

      public bool Leave { get; }

      public Action(int promptId, bool leave)
      {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(promptId);
        PromptId = promptId;
        Leave = leave;
      }
    }

    internal sealed class Handler(IStore store) : BaseHandler<Action>(store)
    {
      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        ArgumentNullException.ThrowIfNull(action);
        _ = cancellationToken;
        if (!UnsavedChangesState.TryClosePrompt(action.PromptId))
        {
          return ValueTask.CompletedTask;
        }

        LeavePromptSessions.TryComplete(Store, action.PromptId, action.Leave);
        return ValueTask.CompletedTask;
      }
    }
  }
}
