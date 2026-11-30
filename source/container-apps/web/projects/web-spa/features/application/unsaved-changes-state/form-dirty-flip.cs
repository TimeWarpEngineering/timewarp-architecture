#region Purpose
// Decides when an editor dispatches SetFormDirty for one boolean.
#endregion

#region Design
// Task 543. FormPrefillScope inlines the same rule: the first clean observation does not
// dispatch, a repeat of the current bit does not dispatch, and a throw leaves the previous
// bit in place because the caller assigns the returned value only after the dispatch returns.
// Editors call this from OnAfterRender or from the input handler, never from BuildRenderTree.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

/// <summary>The flip rule for one form key.</summary>
internal static class FormDirtyFlip
{
  /// <summary>
  /// Dispatches <paramref name="setDirty"/> when <paramref name="dirty"/> differs from
  /// <paramref name="reported"/>, except the first time the form is clean.
  /// </summary>
  public static async Task<bool?> ReportAsync(
    bool? reported,
    bool dirty,
    bool disposed,
    Func<bool, Task> setDirty)
  {
    ArgumentNullException.ThrowIfNull(setDirty);
    if (disposed || reported == dirty)
    {
      return reported;
    }

    if (!dirty && reported != true)
    {
      return false;
    }

    await setDirty(dirty);
    return dirty;
  }
}
