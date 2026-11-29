#region Purpose
// OpenLeavePrompt raises the shell flag that paints the leave question.
#endregion

#region Design
// Task 542 decision 4C. The location-changing listener dispatches this, then waits on
// LeavePromptSessions. The shell dialog subscribes to the flag. Not an ApiHandler, and
// opted out of the palette: navigation raises the question, a person does not.
// The handler class is unsealed so the Jaribu host can register a subclass that throws.
// That is the prompt-path fault. The listener has no test-only flag.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

partial class UnsavedChangesState
{
  public static class OpenLeavePromptActionSet
  {
    [CommandPaletteOptOut("Leave question. Navigation raises it.")]
    public sealed class Action : IBaseAction
    {
      public int PromptId { get; }

      public Action(int promptId)
      {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(promptId);
        PromptId = promptId;
      }
    }

    internal class Handler(IStore store) : BaseHandler<Action>(store)
    {
      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        ArgumentNullException.ThrowIfNull(action);
        _ = cancellationToken;
        UnsavedChangesState.OpenPrompt(action.PromptId);
        return ValueTask.CompletedTask;
      }
    }
  }
}
