#region Purpose
// SetFormDirty records one form's dirty bit when that bit changes.
#endregion

#region Design
// Task 542. Editors dispatch this on a flip only. The handler also no-ops when the stored
// bit already matches, so a duplicate dispatch does not publish a new snapshot. Not an
// ApiHandler: it never takes ApiHandlerSemaphores. Opted out of the palette because a
// person does not set the bit; the form does.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

partial class UnsavedChangesState
{
  internal static class SetFormDirtyActionSet
  {
    [CommandPaletteOptOut("Editors report a dirty-bit flip. A person never runs it.")]
    internal sealed class Action : IBaseAction
    {
      public string Form { get; }

      public bool Dirty { get; }

      public Action(string form, bool dirty)
      {
        ArgumentException.ThrowIfNullOrWhiteSpace(form);
        Form = form;
        Dirty = dirty;
      }
    }

    internal sealed class Handler(IStore store) : BaseHandler<Action>(store)
    {
      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        ArgumentNullException.ThrowIfNull(action);
        _ = cancellationToken;
        if (UnsavedChangesState.IsDirty(action.Form) == action.Dirty)
        {
          return ValueTask.CompletedTask;
        }

        UnsavedChangesState.SetDirty(action.Form, action.Dirty);
        return ValueTask.CompletedTask;
      }
    }
  }
}
