#region Purpose
// Keep the latest operator snapshot until refresh or sign-out.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Jobs;

[StateAccess]
public sealed partial class JobsState : State<JobsState>
{
  public ListJobs.Response? SnapshotResponse { get; private set; }
  public string? Error { get; private set; }

  public override void Initialize()
  {
    SnapshotResponse = null;
    Error = null;
  }
}
