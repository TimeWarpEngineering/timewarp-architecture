#region Purpose
// Contract for the signed-in filer's own feedback list, plus whether an email copy can be offered.
#endregion

#region Design
// EmailCopyAvailable is true only when the caller's profile already has an email. The list
// handler does not create a profile row. The form uses the flag to show "email me a copy"
// and does not ask the filer to add an address.
// Items omit the body; opening an item loads it. Status (task 314) is the item's current
// triage status, so the filer's list shows where each filing stands.
// Task 345: Search keeps the filer's items whose title contains the term (case-insensitive);
// the query string carries it, and [ReferenceableResource] makes this the "my-feedback" @ type
// in Ask, so a filer can reference their own filings and nothing else.
// Clone: Immutable (get-only members), so a State clone can share the instance.
// SessionOrAgentToken (task 409): a linked agent acting for the human reaches this contract;
// the policy uses the human's permissions limited by the grant (AuthenticationSchemeNames Design).
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.FeedbackFileSelf,
  AuthenticationSchemes = AuthenticationSchemeNames.SessionOrAgentToken
)]
[ReferenceableResource(ListMyFeedback.ReferencePrefix, "My feedback", IdProperty = nameof(ListMyFeedback.Item.FeedbackItemId), LabelProperty = nameof(ListMyFeedback.Item.Title))]
public static partial class ListMyFeedback
{
  public const string ReferencePrefix = "my-feedback";

  public const int MaxSearchLength = 200;

  [ApiRoute("api/feedback", HttpVerb.Get)]
  [Operation("feedback.list-mine", Description = "List the current user's feedback items, optionally filtered by a search.", Group = "feedback")]
  public sealed partial class Query : IApiRequest, IQueryStringRouteProvider, IQuery<OneOf<Response, SharedProblemDetails>>
  {
    [Description("Optional text; keeps items whose title contains it, ignoring case.")]
    public string? Search { get; set; }

    public string GetRouteWithQueryString()
    {
      if (string.IsNullOrWhiteSpace(Search))
      {
        return GetRoute();
      }

      var parametersNameValueCollection = new NameValueCollection
      {
        { nameof(Search), Search.Trim() },
      };
      return $"{GetRoute()}?{this.GetQueryString(parametersNameValueCollection)}";
    }
  }

  public sealed class Validator : AbstractValidator<Query>
  {
    public Validator()
    {
      RuleFor(query => query.Search).MaximumLength(MaxSearchLength);
    }
  }

  public sealed class Item : ICloneable
  {
    public object Clone() => this;

    [Description("The feedback item's unique identifier.")]
    public FeedbackItemId FeedbackItemId { get; }
    [Description("App-rooted page path the handler builds from the item id.")]
    [Computed]
    public string Permalink { get; }
    [Description("What kind of feedback the item is.")]
    public FeedbackKind FeedbackKind { get; }
    [Description("The item's title.")]
    public string Title { get; }
    [Description("When the item was filed.")]
    public DateTimeOffset FiledAt { get; }
    [Description("The item's current triage status.")]
    public FeedbackStatus FeedbackStatus { get; }

    public Item(
      FeedbackItemId feedbackItemId,
      string permalink,
      FeedbackKind feedbackKind,
      string title,
      DateTimeOffset filedAt,
      FeedbackStatus feedbackStatus = FeedbackStatus.New)
    {
      if (feedbackItemId.IsEmpty)
      {
        throw new ArgumentException("FeedbackItemId cannot be empty.", nameof(feedbackItemId));
      }

      FeedbackItemId = feedbackItemId;
      Permalink = Guard.Against.NullOrWhiteSpace(permalink);
      if (!Enum.IsDefined(feedbackKind))
      {
        throw new ArgumentException("Kind must be a defined feedback kind.", nameof(feedbackKind));
      }

      FeedbackKind = feedbackKind;
      Title = Guard.Against.NullOrWhiteSpace(title);
      FiledAt = filedAt;
      if (!Enum.IsDefined(feedbackStatus))
      {
        throw new ArgumentException("Status must be a defined feedback status.", nameof(feedbackStatus));
      }

      FeedbackStatus = feedbackStatus;
    }
  }

  public sealed class Response : BaseResponse
  {
    [Description("The caller's feedback items.")]
    public IReadOnlyList<Item> Items { get; }
    [Description("Whether the caller's profile has an email. The handler reads it from the profile slice.")]
    [Computed]
    public bool EmailCopyAvailable { get; }

    public Response(IReadOnlyList<Item> items, bool emailCopyAvailable)
    {
      Items = Guard.Against.Null(items);
      EmailCopyAvailable = emailCopyAvailable;
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory()
  {
    var feedbackItemId = FeedbackItemId.From(Guid.Parse("11111111-1111-1111-1111-111111111111"));
    Item[] items =
    [
      new Item(
        feedbackItemId,
        $"/Feedback/{feedbackItemId.Value:D}",
        FeedbackKind.Complaint,
        "Mock complaint",
        DateTimeOffset.Parse("2026-10-09T00:00:00Z"),
        FeedbackStatus.UnderReview)
    ];
    return apiRequest =>
    {
      string? search = (apiRequest as Query)?.Search?.Trim();
      Item[] matches = string.IsNullOrEmpty(search)
        ? items
        : [.. items.Where(item => item.Title.Contains(search, StringComparison.OrdinalIgnoreCase))];
      return new Response(matches, emailCopyAvailable: false);
    };
  }
}
