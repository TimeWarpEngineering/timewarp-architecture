#region Purpose
// List jobs by status and the next scheduled runs.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Jobs.Application;

using static TimeWarp.Architecture.Features.Admin.Jobs.ListJobs;

public sealed partial class ListJobs
{
  public sealed class Handler(IJobAdministration jobAdministration) : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(Query query, CancellationToken cancellationToken) =>
      await jobAdministration.ListAsync(query.Status, query.Offset, cancellationToken).ConfigureAwait(false);
  }
}
