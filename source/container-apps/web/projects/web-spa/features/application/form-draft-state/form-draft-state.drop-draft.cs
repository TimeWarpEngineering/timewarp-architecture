#region Purpose
// DropDraft removes one form's snapshot when the server baseline moved or the form is clean.
#endregion

#region Design
// Task 544. Restore dispatches this when the loaded server snapshot does not match the
// stored baseline, and the pause dispatcher dispatches it when the working copy matches
// the baseline again. The post-processor then overwrites session storage.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

partial class FormDraftState
{
  internal static class DropDraftActionSet
  {
    [CommandPaletteOptOut("Drops one form draft. The form runs it.")]
    internal sealed class Action : IBaseAction
    {
      public string Form { get; }

      public Action(string form)
      {
        ArgumentException.ThrowIfNullOrWhiteSpace(form);
        Form = form;
      }
    }

    internal sealed class Handler(IStore store) : BaseHandler<Action>(store)
    {
      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        ArgumentNullException.ThrowIfNull(action);
        cancellationToken.ThrowIfCancellationRequested();
        FormDraftState.Remove(action.Form);
        return ValueTask.CompletedTask;
      }
    }
  }
}
