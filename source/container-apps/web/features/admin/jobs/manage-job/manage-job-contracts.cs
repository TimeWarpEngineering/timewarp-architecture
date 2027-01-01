#region Purpose
// Retry or cancel a job, or pause or resume a schedule.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Jobs;

[ApiEndpoint]
[EndpointAuthorize(Policy = PermissionIds.AdminJobsManage, AuthenticationSchemes = AuthenticationSchemeNames.SessionOrAgentToken)]
public static partial class ManageJob
{
  public enum JobOperation { None, Retry, CancelPending, CancelLeased, Pause, Resume }

  [ApiRoute("api/admin/jobs", HttpVerb.Post)]
  [Operation("jobs.manage", Description = "Retry or cancel a job, or pause or resume a schedule.", Group = "admin.jobs")]
  [NotAggregate("Guarded transitions on queue and schedule rows.")]
  public sealed partial class Command : IAuthApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("Job or schedule key.")]
    public Guid Key { get; set; }
    [Description("Transition to request.")]
    public JobOperation JobOperation { get; set; }
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.Key).NotEmpty();
      RuleFor(command => command.JobOperation).IsInEnum().NotEqual(JobOperation.None);
    }
  }

  public sealed class Response : BaseResponse
  {
    [Description("Whether the row still matched and was updated.")]
    public bool Changed { get; init; }
    [Description("Transition requested by the operator.")]
    public JobOperation JobOperation { get; init; }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() => _ => new Response();
}
