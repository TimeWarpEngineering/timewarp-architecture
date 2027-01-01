#region Purpose
// List jobs by status and the next scheduled runs.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Jobs;

[ApiEndpoint]
[EndpointAuthorize(Policy = PermissionIds.AdminJobsRead, AuthenticationSchemes = AuthenticationSchemeNames.SessionOrAgentToken)]
public static partial class ListJobs
{
  public const int PageSize = 50;
  public static IReadOnlyList<string> Statuses { get; } = ["pending", "leased", "dead", "cancelled", "succeeded"];

  public sealed record JobRow(Guid Key, string TypeName, string Status, int Attempt, DateTimeOffset NextRunAt, DateTimeOffset? FinishedAt, bool CancelRequested);
  public sealed record ScheduleRow(Guid Key, string TypeName, string Cron, string TimeZone, DateTimeOffset NextRunAt, bool Paused);

  [ApiRoute("api/admin/jobs", HttpVerb.Get)]
  [Operation("jobs.list", Description = "List jobs by status and the next scheduled runs.", Group = "admin.jobs")]
  public sealed partial class Query : IAuthApiRequest, IQueryStringRouteProvider, IQuery<OneOf<Response, SharedProblemDetails>>
  {
    [Description("Queue status to list.")]
    public string Status { get; set; } = "pending";
    [Description("Number of jobs to skip.")]
    public int Offset { get; set; }

    public string GetRouteWithQueryString()
    {
      NameValueCollection nameValueCollection = new()
      {
        { nameof(Status), Status },
        { nameof(Offset), Offset.ToString(System.Globalization.CultureInfo.InvariantCulture) }
      };
      return $"{GetRoute()}?{this.GetQueryString(nameValueCollection)}";
    }
  }

  public sealed class Validator : AbstractValidator<Query>
  {
    public Validator()
    {
      RuleFor(query => query.Status).Must(status => Statuses.Contains(status));
      RuleFor(query => query.Offset).GreaterThanOrEqualTo(0);
    }
  }

  public sealed class Response : BaseResponse
  {
    [Description("Jobs in the selected status.")]
    public JobRow[] Jobs { get; init; } = [];
    [Description("Recurring schedules including paused schedules.")]
    public ScheduleRow[] Schedules { get; init; } = [];
    [Description("Whether another page is available.")]
    public bool HasMore { get; init; }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() => _ => new Response();
}
