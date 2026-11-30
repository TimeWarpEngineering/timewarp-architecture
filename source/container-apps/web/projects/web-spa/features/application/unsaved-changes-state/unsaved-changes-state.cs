#region Purpose
// Circuit-scoped dirty bits for edit forms, plus the flag that paints the leave question.
#endregion

#region Design
// Task 542, RFC 541 decision 1A. One map of form key to dirty. AnyDirty is true when any key
// is present. Editors dispatch SetFormDirty only on a flip; this state still ignores a write
// that does not change the bit. Keys are FormSuggestionState.KeyFor(typeof(TSubmit)) for
// forms inside FormPrefillScope, and the same KeyFor of the submit action for the editors
// that are not in a scope (role permissions, role agent scopes, principal roles, principal
// agent scopes, feedback filing, and the two API-key fields). Dispose of the editor removes
// its key. The API-key value is never a property of this state.
// The leave question is a flag, not IConfirmationService (decision 4C). OpenLeavePrompt sets
// it, AnswerLeavePrompt or CancelLeavePrompt clears it, and the shell dialog unmounts with
// the flag so a cancelled navigation cannot leave a second box up (B3). The waiting task
// lives on LeavePromptSessions, keyed by the store, because a TaskCompletionSource is not
// state and must not be cloned. DevTools sees this type through StateJsonContext.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

/// <summary>Which edit forms on this circuit have unsaved changes, and whether the leave question is up.</summary>
[StateAccess]
public sealed partial class UnsavedChangesState : State<UnsavedChangesState>
{
  private Dictionary<string, bool> DirtyForms = new(StringComparer.Ordinal);

  /// <summary>Dirty form keys. A missing key is clean.</summary>
  public IReadOnlyDictionary<string, bool> Forms => DirtyForms;

  /// <summary>True when any form key is dirty.</summary>
  public bool AnyDirty => DirtyForms.Count > 0;

  /// <summary>True while the shell is showing the leave question.</summary>
  public bool LeavePromptOpen { get; private set; }

  /// <summary>Id of the leave question that is up, or 0 when none is.</summary>
  public int LeavePromptId { get; private set; }

  /// <summary>True when <paramref name="form"/> is in the dirty map.</summary>
  public bool IsDirty(string form)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(form);
    return DirtyForms.ContainsKey(form);
  }

  /// <inheritdoc />
  public override void Initialize()
  {
    DirtyForms = new Dictionary<string, bool>(StringComparer.Ordinal);
    LeavePromptOpen = false;
    LeavePromptId = 0;
  }

  internal void SetDirty(string form, bool dirty)
  {
    if (dirty)
    {
      if (DirtyForms.ContainsKey(form))
      {
        return;
      }

      Dictionary<string, bool> next = new(DirtyForms, StringComparer.Ordinal)
      {
        [form] = true
      };
      DirtyForms = next;
      return;
    }

    if (!DirtyForms.ContainsKey(form))
    {
      return;
    }

    Dictionary<string, bool> cleared = new(DirtyForms, StringComparer.Ordinal);
    cleared.Remove(form);
    DirtyForms = cleared;
  }

  internal void OpenPrompt(int promptId)
  {
    LeavePromptOpen = true;
    LeavePromptId = promptId;
  }

  internal bool TryClosePrompt(int promptId)
  {
    if (!LeavePromptOpen || LeavePromptId != promptId)
    {
      return false;
    }

    LeavePromptOpen = false;
    return true;
  }
}
