#region Purpose
// Retry or cancel a job, or pause or resume a schedule.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Jobs.Application;

using static TimeWarp.Architecture.Features.Admin.Jobs.ManageJob;

public sealed partial class ManageJob
{
  public sealed class Handler(IJobAdministration jobAdministration) : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(Command command, CancellationToken cancellationToken) =>
      new Response
      {
        JobOperation = command.JobOperation,
        Changed = await jobAdministration.ApplyAsync(command.Key, command.JobOperation, cancellationToken).ConfigureAwait(false)
      };
  }
}
