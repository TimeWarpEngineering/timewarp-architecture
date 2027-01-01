#region Purpose
// Expose operator reads and guarded transitions without exposing worker credentials.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Jobs;

public interface IJobAdministration
{
  Task<ListJobs.Response> ListAsync(string status, int offset, CancellationToken cancellationToken);
  Task<bool> ApplyAsync(Guid key, ManageJob.JobOperation jobOperation, CancellationToken cancellationToken);
}
