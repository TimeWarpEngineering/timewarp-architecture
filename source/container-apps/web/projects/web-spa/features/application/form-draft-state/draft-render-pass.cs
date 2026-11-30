#region Purpose
// Runs one editor's draft pass again when another render arrives while it is awaiting.
#endregion

#region Design
// Task 544, review round 2. FormPrefillScope, the role page, the principal page, and the
// feedback page each await inside one after-render pass: the session read, SetFormDirty,
// or DropDraft when a form goes back to clean. A render that arrives during that await
// used to return and never run. The dirty dispatch renders nothing, so nothing later
// caught up: the form showed an edit, UnsavedChangesState stayed clean, and the draft
// was never noted. The leave prompt reads only AnyDirty, so the edit was lost.
// RunAsync keeps the in-flight pass and sets a rerun flag for the overlapping call.
// The flag is a loop, so the pass sees the latest copy when the await returns. The
// flag can also be set after the loop has already decided to stop; StateHasChanged
// then schedules the pass the loop missed. Calls stay on the renderer dispatcher.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

/// <summary>One after-render draft pass that does not drop an overlapping render.</summary>
internal sealed class DraftRenderPass
{
  private bool Running;
  private bool Queued;

  /// <summary>
  /// Runs <paramref name="pass"/>. Returns false when a pass is already awaiting, after
  /// remembering to run it again. Returns true when this call finished the pass.
  /// </summary>
  public async Task<bool> RunAsync(Func<Task> pass, Func<bool> disposed, Action requestRender)
  {
    ArgumentNullException.ThrowIfNull(pass);
    ArgumentNullException.ThrowIfNull(disposed);
    ArgumentNullException.ThrowIfNull(requestRender);
    if (Running)
    {
      Queued = true;
      return false;
    }

    Running = true;
    try
    {
      do
      {
        Queued = false;
        await pass();
      }
      while (Queued && !disposed());
    }
    finally
    {
      Running = false;
      if (Queued && !disposed())
      {
        Queued = false;
        requestRender();
      }
    }

    return true;
  }
}
