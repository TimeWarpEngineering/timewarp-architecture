#region Purpose
// ClearDrafts drops every snapshot and the principal id.
#endregion

#region Design
// Task 544. Sign-out awaits this action before SignOutJsModule.SignOutAsync. An in-place
// Initialize on the live object does not run PersistentStatePostProcessor, so the next
// circuit would load the previous JSON. This action is what the post-processor follows.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

partial class FormDraftState
{
  public static class ClearDraftsActionSet
  {
    [CommandPaletteOptOut("Clears form drafts on sign-out. Sign-out runs it.")]
    public sealed class Action : IBaseAction;

    internal sealed class Handler(IStore store) : BaseHandler<Action>(store)
    {
      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        ArgumentNullException.ThrowIfNull(action);
        cancellationToken.ThrowIfCancellationRequested();
        FormDraftState.Initialize();
        return ValueTask.CompletedTask;
      }
    }
  }
}
