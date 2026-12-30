#region Purpose
// Admin contract: list every principal's feedback, filtered and paged.
#endregion

#region Design
// Task 314, policy moved to feedback.read (task 378) on the human session schemes and the
// agent-token scheme. Administrator holds feedback.read, so the admin UI keeps working.
// Closed items (Completed,
// Declined) are hidden unless IncludeClosed is true or Status names one explicitly. FiledFrom
// is inclusive and FiledTo exclusive. Page is 1-based and capped at MaxPage so the row offset
// cannot overflow; PageSize defaults to 25 and is capped at MaxPageSize. GET carries its filters in the query string (IQueryStringRouteProvider), so the
// client builds the URL from the contract. Items omit the body; opening an item loads it.
// SortBy and SortDescending (task 327) order the whole match set before the page window, so a
// sort is correct across pages. They default to FiledAt descending, the newest-first view.
// Callers with admin.profiles.read see OwnerDisplayName. Without a profile row, the owner
// gets their registered name or, if none exists, a generated name. Other callers receive
// null for OwnerDisplayName. Owner stays
// unsortable: the store pages in the database and the name lives in another slice, so a name
// sort would have to load every match; the 403 rule of task 328 would apply if it is added.
// Task 345: Search keeps items whose title contains the term (case-insensitive), and
// [ReferenceableResource] makes the list the "feedback" @ type in Ask, labelled by title.
// The @ picker authorizes feedback.read. An Administrator still sees it. The in-app Ask
// agent is not granted a triage scope.
// Severity (task 378) is optional. Omitted returns every severity. Unset is a real filter
// (the unreviewed queue), so the property is nullable: a non-nullable enum would collapse
// the two. Items include Severity. The filer's list does not.
// Query remarks are the OpenAPI description a reviewer reads: list Status = New, and
// moving status off New is the processed marker so the next pull skips that item.
// Task 520: ActivityFrom (inclusive) keeps items whose LastActivityAt is at or after it, so a
// poller holding feedback:read finds an older item that changed (a filer reply, a status or
// severity change, an admin reply, a note) without opening every item. It ANDs with the other
// filters like FiledFrom does. Items carry LastActivityAt; SortBy accepts LastActivityAt.
// Task 521: Items carry AppVersion and PagePath (null on older items), so an intake tool reading
// many app instances can tell which build and page each filing came from without opening it.
// MaxPage: Largest Page whose row offset, (Page - 1) * MaxPageSize, still fits in an int.
// Clone: Immutable (get-only members), so a State clone can share the instance.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.FeedbackRead,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession + "," + AuthenticationSchemeNames.AgentToken
)]
[ReferenceableResource(ListFeedback.ReferencePrefix, "Feedback items", IdProperty = nameof(ListFeedback.Item.FeedbackItemId), LabelProperty = nameof(ListFeedback.Item.Title))]
public static partial class ListFeedback
{
  public const string ReferencePrefix = "feedback";

  public const int DefaultPageSize = 25;
  public const int MaxPageSize = 100;
  public const int MaxSearchLength = 200;

  public const int MaxPage = (int.MaxValue / MaxPageSize) + 1;

  [ApiRoute("api/admin/feedback", HttpVerb.Get)]
  [Operation
  (
    "feedback.list",
    Description = "List feedback items for triage, filtered and sorted.",
    Details =
      "Lists feedback items for an administrator or an agent with feedback:read. A reviewer lists "
        + "Status = New. Moving an item's status off New is the processed marker: the next list with "
        + "Status = New does not return that item. To find older items that changed since a time, "
        + "pass ActivityFrom: it returns items whose LastActivityAt (the newest thread entry, or the "
        + "filing when there is none) is at or after it.",
    Group = "feedback"
  )]
  public sealed partial class Query : IApiRequest, IQueryStringRouteProvider, IQuery<OneOf<Response, SharedProblemDetails>>
  {
    [Description("Only items in this status. Omit for any status, with closed items hidden unless IncludeClosed is true.")]
    public FeedbackStatus? FeedbackStatus { get; set; }
    [Description("Only items with this severity. Unset selects items not yet reviewed. Omit for any severity.")]
    public FeedbackSeverity? FeedbackSeverity { get; set; }
    [Description("Only items of this kind. Omit for any kind.")]
    public FeedbackKind? FeedbackKind { get; set; }
    [Description("Inclusive lower bound on when the item was filed.")]
    public DateTimeOffset? FiledFrom { get; set; }
    [Description("Exclusive upper bound on when the item was filed.")]
    public DateTimeOffset? FiledTo { get; set; }
    [Description("Inclusive lower bound on LastActivityAt: items with any thread activity (or a filing) at or after this time.")]
    public DateTimeOffset? ActivityFrom { get; set; }
    [Description("True to include closed items (Completed and Declined), which are otherwise hidden.")]
    public bool IncludeClosed { get; set; }
    [Description("The 1-based page number.")]
    public int Page { get; set; } = 1;
    [Description("The number of items per page.")]
    public int PageSize { get; set; } = DefaultPageSize;
    [Description("The column the whole match set is ordered by before paging.")]
    public FeedbackListSortColumn SortByFeedbackListSortColumn { get; set; } = FeedbackListSortColumn.FiledAt;
    [Description("True for descending order, false for ascending.")]
    public bool SortDescending { get; set; } = true;
    [Description("Optional text; keeps items whose title contains it, ignoring case.")]
    public string? Search { get; set; }

    public string GetRouteWithQueryString()
    {
      var parametersNameValueCollection = new NameValueCollection
      {
        { nameof(FeedbackStatus), FeedbackStatus?.ToString() },
        { nameof(FeedbackSeverity), FeedbackSeverity?.ToString() },
        { nameof(FeedbackKind), FeedbackKind?.ToString() },
        { nameof(FiledFrom), FiledFrom?.ToString("O", CultureInfo.InvariantCulture) },
        { nameof(FiledTo), FiledTo?.ToString("O", CultureInfo.InvariantCulture) },
        { nameof(ActivityFrom), ActivityFrom?.ToString("O", CultureInfo.InvariantCulture) },
        { nameof(IncludeClosed), IncludeClosed ? "true" : null },
        { nameof(Page), Page.ToString(CultureInfo.InvariantCulture) },
        { nameof(PageSize), PageSize.ToString(CultureInfo.InvariantCulture) },
        { nameof(SortByFeedbackListSortColumn), SortByFeedbackListSortColumn.ToString() },
        { nameof(SortDescending), SortDescending ? "true" : "false" },
        { nameof(Search), string.IsNullOrWhiteSpace(Search) ? null : Search.Trim() },
      };
      return $"{GetRoute()}?{this.GetQueryString(parametersNameValueCollection)}";
    }
  }

  public sealed class Validator : AbstractValidator<Query>
  {
    public Validator()
    {
      RuleFor(query => query.FeedbackStatus).IsInEnum();
      RuleFor(query => query.FeedbackSeverity).IsInEnum();
      RuleFor(query => query.FeedbackKind).IsInEnum();
      RuleFor(query => query.Page).InclusiveBetween(1, MaxPage);
      RuleFor(query => query.PageSize).InclusiveBetween(1, MaxPageSize);
      RuleFor(query => query.SortByFeedbackListSortColumn).IsInEnum();
      RuleFor(query => query.Search).MaximumLength(MaxSearchLength);
      RuleFor(query => query.FiledTo)
        .GreaterThan(query => query.FiledFrom)
        .When(query => query.FiledFrom is not null && query.FiledTo is not null);
    }
  }

  public sealed class Item : ICloneable
  {
    public object Clone() => this;

    [Description("The feedback item's unique identifier.")]
    public FeedbackItemId FeedbackItemId { get; }
    [Description("The principal that filed the item.")]
    public PrincipalId OwnerPrincipalId { get; }
    [Description("What kind of feedback the item is.")]
    public FeedbackKind FeedbackKind { get; }
    [Description("The item's current triage status.")]
    public FeedbackStatus FeedbackStatus { get; }
    [Description("The item's review severity.")]
    public FeedbackSeverity FeedbackSeverity { get; }
    [Description("The item's title.")]
    public string Title { get; }
    [Description("When the item was filed.")]
    public DateTimeOffset FiledAt { get; }
    [Description("FiledAt, then the time of the newest thread entry (task 520).")]
    public DateTimeOffset LastActivityAt { get; }
    [Description("The app's informational version when the item was filed (task 521). Null on older items.")]
    public string? AppVersion { get; }
    [Description("The app path the filer was on, without query or fragment (task 521). Null when not sent.")]
    public string? PagePath { get; }
    [Description("The owner's profile display name (task 336). The handler reads it from the profile slice.")]
    [Computed]
    public string? OwnerDisplayName { get; }

    public Item(
      FeedbackItemId feedbackItemId,
      PrincipalId ownerPrincipalId,
      FeedbackKind feedbackKind,
      FeedbackStatus feedbackStatus,
      string title,
      DateTimeOffset filedAt,
      DateTimeOffset lastActivityAt,
      string? ownerDisplayName = null,
      FeedbackSeverity feedbackSeverity = FeedbackSeverity.Unset,
      string? appVersion = null,
      string? pagePath = null)
    {
      if (feedbackItemId.IsEmpty)
      {
        throw new ArgumentException("FeedbackItemId cannot be empty.", nameof(feedbackItemId));
      }

      FeedbackItemId = feedbackItemId;
      OwnerPrincipalId = Guard.Against.Default(ownerPrincipalId);
      if (!Enum.IsDefined(feedbackKind))
      {
        throw new ArgumentException("Kind must be a defined feedback kind.", nameof(feedbackKind));
      }

      if (!Enum.IsDefined(feedbackStatus))
      {
        throw new ArgumentException("Status must be a defined feedback status.", nameof(feedbackStatus));
      }

      if (!Enum.IsDefined(feedbackSeverity))
      {
        throw new ArgumentException("Severity must be a defined feedback severity.", nameof(feedbackSeverity));
      }

      FeedbackKind = feedbackKind;
      FeedbackStatus = feedbackStatus;
      FeedbackSeverity = feedbackSeverity;
      Title = Guard.Against.NullOrWhiteSpace(title);
      FiledAt = filedAt;
      LastActivityAt = lastActivityAt;
      OwnerDisplayName = ownerDisplayName;
      AppVersion = appVersion;
      PagePath = pagePath;
    }
  }

  public sealed class Response : ListResponse<Item>
  {
    [Description("The 1-based page number of this result.")]
    public int Page { get; }
    [Description("The number of items per page used for this result.")]
    public int PageSize { get; }

    public Response(int totalCount, Item[] items, int page, int pageSize) : base(totalCount, items)
    {
      Page = page;
      PageSize = pageSize;
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory()
  {
    var ownerPrincipalId = PrincipalId.From(Guid.Parse("33333333-3333-3333-3333-333333333333"));
    Item[] items =
    [
      new(
        FeedbackItemId.From(Guid.Parse("11111111-1111-1111-1111-111111111111")),
        ownerPrincipalId,
        FeedbackKind.BugReport,
        FeedbackStatus.UnderReview,
        "Mock bug report",
        DateTimeOffset.Parse("2026-10-09T00:00:00Z"),
        DateTimeOffset.Parse("2026-10-09T03:00:00Z"),
        "Ada Lovelace",
        FeedbackSeverity.Medium,
        appVersion: "1.0.0-mock",
        pagePath: "/Counter"),
      new(
        FeedbackItemId.From(Guid.Parse("55555555-5555-5555-5555-555555555555")),
        ownerPrincipalId,
        FeedbackKind.FeatureRequest,
        FeedbackStatus.New,
        "Mock feature request",
        DateTimeOffset.Parse("2026-10-08T00:00:00Z"),
        DateTimeOffset.Parse("2026-10-08T00:00:00Z"),
        "Ada Lovelace",
        FeedbackSeverity.Unset),
    ];
    return apiRequest =>
    {
      string? search = (apiRequest as Query)?.Search?.Trim();
      Item[] matches = string.IsNullOrEmpty(search)
        ? items
        : [.. items.Where(item => item.Title.Contains(search, StringComparison.OrdinalIgnoreCase))];
      return new Response(matches.Length, matches, page: 1, DefaultPageSize);
    };
  }
}
