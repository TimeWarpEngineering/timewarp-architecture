#region Purpose
// SubmitFeedbackActionSet: files one item and keeps the id and permalink on the state.
#endregion

#region Design
// Visibility Both so the in-app assistant and WebMCP can file as the signed-in user. Submit is
// not on the read-only allow-list, so it stays approval-gated. The handler does not navigate;
// the receipt stays on the form. On success the handler puts the new item at the top of Items
// (built from the response; FiledAt is the client's clock, the list shows no time), so a human,
// in-app assistant, or WebMCP submit all refresh "Your filings" the same way and the page does not
// re-list. The agent payload is the API response (id and permalink included).
// includeDraftAttachments stays false unless the feedback form passes true, so another
// submit (for example a thumbs rating) does not file the user's pending uploads.
// A 400 that lists UnavailableAttachmentIdsExtension (a pending upload expired or was removed)
// drops exactly those ids from DraftAttachments before the problem notification is published,
// so the next submit files the rest. The notification text says to attach the file again.
// Task 521: GetRequest sends PagePath, the page the filer was on (FeedbackPagePath: the current
// page, or the newest visit before the feedback pages). The visits are NavigationHistory, not
// RouteState.Routes: RouteState truncates its stack when /Feedback is opened a second time, which
// drops the page the filer just left. The app version is the server's.
// [UntrustedAgentResult]: the agent result echoes the filing's title and body, text a person wrote.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

using static SubmitFeedback;

partial class FeedbackState
{
  public static class SubmitFeedbackActionSet
  {
    [CatalogAction
    (
      Description = "File feedback (bug report, feature request, complaint, or other) and return its id and permalink.",
      Permissions = [PermissionIds.FeedbackFileSelf],
      Visibility = ActionVisibility.Both
    )]
    [TrackAction]
    [UntrustedAgentResult]
    public sealed class Action : IBaseAction
    {
      public Action(
        FeedbackKind feedbackKind,
        string title,
        string body,
        bool emailCopy = false,
        bool includeDraftAttachments = false)
      {
        FeedbackKind = feedbackKind;
        Title = title;
        Body = body;
        EmailCopy = emailCopy;
        IncludeDraftAttachments = includeDraftAttachments;
      }

      public FeedbackKind FeedbackKind { get; }
      public string Title { get; }
      public string Body { get; }
      public bool EmailCopy { get; }
      public bool IncludeDraftAttachments { get; }
    }

    internal sealed class Handler : DefaultApiHandler<Action, Command, Response>
    {
      private readonly AgentCallOutcome AgentCallOutcome;
      private readonly NavigationManager NavigationManager;
      private readonly NavigationHistory NavigationHistory;

      public Handler
      (
        IStore store,
        IWebServerApiService webServerApiService,
        ILogger<Handler> logger,
        IPublisher<ClientPipeline> publisher,
        AgentCallOutcome agentCallOutcome,
        NavigationManager navigationManager,
        NavigationHistory navigationHistory,
        IValidator<Command>? validator = null,
        AuthenticationStateProvider? authenticationStateProvider = null
      ) : base(store, webServerApiService, logger, publisher, validator, authenticationStateProvider)
      {
        AgentCallOutcome = agentCallOutcome;
        NavigationManager = navigationManager;
        NavigationHistory = navigationHistory;
      }

      protected override Task<Command?> GetRequest(Action action, CancellationToken cancellationToken)
      {
        List<FeedbackAttachmentId> attachmentIds = action.IncludeDraftAttachments
          ? FeedbackState.DraftAttachments.Select(draftAttachment => draftAttachment.FeedbackAttachmentId).ToList()
          : [];
        return Task.FromResult<Command?>(new Command
        {
          FeedbackKind = action.FeedbackKind,
          Title = action.Title,
          Body = action.Body,
          EmailCopy = action.EmailCopy,
          AttachmentIds = attachmentIds,
          PagePath = FeedbackPagePath.From(
            new Uri(NavigationManager.BaseUri),
            new Uri(NavigationManager.Uri),
            NavigationHistory.Visits),
        });
      }

      protected override Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        FeedbackState.LastReceiptResponse = response;
        var linked = response.AttachmentIds.ToHashSet();
        FeedbackState.DraftAttachments = FeedbackState.DraftAttachments
          .Where(draftAttachment => !linked.Contains(draftAttachment.FeedbackAttachmentId))
          .ToList();
        ListMyFeedback.Item filedItem = new(
          response.FeedbackItemId,
          response.Permalink,
          response.FeedbackKind,
          response.Title,
          DateTimeOffset.UtcNow);
        FeedbackState.Items =
        [
          filedItem,
          .. FeedbackState.Items.Where(item => item.FeedbackItemId != response.FeedbackItemId),
        ];
        AgentCallOutcome.Set(response);
        return Task.CompletedTask;
      }

      protected override Task HandleError(SharedProblemDetails sharedProblemDetails, CancellationToken cancellationToken)
      {
        HashSet<FeedbackAttachmentId> unavailable = UnavailableIds(sharedProblemDetails);
        if (unavailable.Count > 0)
        {
          FeedbackState.DraftAttachments = FeedbackState.DraftAttachments
            .Where(draftAttachment => !unavailable.Contains(draftAttachment.FeedbackAttachmentId))
            .ToList();
        }

        return base.HandleError(sharedProblemDetails, cancellationToken);
      }

      internal static HashSet<FeedbackAttachmentId> UnavailableIds(SharedProblemDetails sharedProblemDetails)
      {
        HashSet<FeedbackAttachmentId> ids = [];
        if (!sharedProblemDetails.Extensions.TryGetValue(UnavailableAttachmentIdsExtension, out object? value))
        {
          return ids;
        }

        if (value is JsonElement { ValueKind: JsonValueKind.Array } array)
        {
          foreach (JsonElement element in array.EnumerateArray())
          {
            if (element.ValueKind == JsonValueKind.String && element.TryGetGuid(out Guid id) && id != Guid.Empty)
            {
              ids.Add(FeedbackAttachmentId.From(id));
            }
          }
        }
        else if (value is IEnumerable<FeedbackAttachmentId> list)
        {
          ids.UnionWith(list);
        }

        return ids;
      }
    }
  }
}
