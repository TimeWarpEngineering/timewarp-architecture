#region Purpose
// SaveDraft stores one non-secret form snapshot for the current principal.
#endregion

#region Design
// Task 544. The pause dispatcher sends this, not each keystroke. The post-processor then
// writes the whole state to session storage. A key that names an API-key form is ignored.
// A principal that is not the one SessionChanged last adopted is ignored, so a late pause
// cannot write the previous person's text after a sign-out. An empty principal is ignored
// too: ClearDrafts leaves that id empty, and a form that still renders must not store
// text under it.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

partial class FormDraftState
{
  public static class SaveDraftActionSet
  {
    [CommandPaletteOptOut("Pause save of a non-secret form draft. The form runs it.")]
    public sealed class Action : IBaseAction
    {
      public string Form { get; }

      public string PrincipalId { get; }

      public string DraftJson { get; }

      public string BaselineJson { get; }

      public Action(string form, string principalId, string draftJson, string baselineJson)
      {
        ArgumentException.ThrowIfNullOrWhiteSpace(form);
        ArgumentNullException.ThrowIfNull(principalId);
        ArgumentNullException.ThrowIfNull(draftJson);
        ArgumentNullException.ThrowIfNull(baselineJson);
        Form = form;
        PrincipalId = principalId;
        DraftJson = draftJson;
        BaselineJson = baselineJson;
      }
    }

    internal sealed class Handler(IStore store) : BaseHandler<Action>(store)
    {
      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        ArgumentNullException.ThrowIfNull(action);
        cancellationToken.ThrowIfCancellationRequested();
        if (IsSecretForm(action.Form))
        {
          return ValueTask.CompletedTask;
        }

        if (string.IsNullOrEmpty(action.PrincipalId)
          || !string.Equals(FormDraftState.PrincipalId, action.PrincipalId, StringComparison.Ordinal))
        {
          return ValueTask.CompletedTask;
        }

        FormDraftState.Put(action.Form, new FormDraftEntry(action.DraftJson, action.BaselineJson));
        return ValueTask.CompletedTask;
      }
    }
  }
}
