#region Purpose
// CancelLeavePrompt drops the leave-question flag so the shell dialog unmounts.
#endregion

#region Design
// Task 542 bug B3. The location-changing listener dispatches this when the token is
// cancelled or the prompt path throws. Clearing the flag removes the dialog markup.
// A prompt id that is no longer open is ignored. Not an ApiHandler.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

partial class UnsavedChangesState
{
  internal static class CancelLeavePromptActionSet
  {
    [CommandPaletteOptOut("Closes the leave question when navigation is cancelled. The listener runs it.")]
    internal sealed class Action : IBaseAction
    {
      public int PromptId { get; }

      public Action(int promptId)
      {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(promptId);
        PromptId = promptId;
      }
    }

    internal sealed class Handler(IStore store) : BaseHandler<Action>(store)
    {
      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        ArgumentNullException.ThrowIfNull(action);
        _ = cancellationToken;
        UnsavedChangesState.TryClosePrompt(action.PromptId);
        return ValueTask.CompletedTask;
      }
    }
  }
}
