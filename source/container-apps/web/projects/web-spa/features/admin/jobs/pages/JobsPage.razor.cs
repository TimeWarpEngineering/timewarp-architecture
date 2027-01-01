#region Purpose
// Register the Postgres job queue for administrators with read access.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Jobs;

[Page("/admin/jobs", Policy = PermissionIds.AdminJobsRead, Navigable = true, Description = "Inspect jobs and recurring schedules.")]
[Nav(NavGroup.Admin, Order = 10)]
[Authorize(Policy = PermissionIds.AdminJobsRead)]
partial class JobsPage;
