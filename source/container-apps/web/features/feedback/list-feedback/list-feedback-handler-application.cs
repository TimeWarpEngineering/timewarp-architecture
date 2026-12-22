#region Purpose
// Lists every principal's feedback for administrators, filtered and paged.
#endregion

#region Design
// Status filter: an explicit Status wins; otherwise closed statuses are excluded unless
// IncludeClosed (FeedbackStatusRules.IsClosed is the one copy of "closed"). Enums map by name
// onto the domain. The page window is computed here; the store returns the matching total.
// SortBy and SortDescending pass through to the store, which sorts before it pages.
// Task 336: owner display names come from FeedbackOwnerNames in one batch over the page's
// distinct owners (never per row), and only with the caller's admin.profiles.read.
// Severity null is every severity. Unset is passed through as a real filter (task 378).
// ActivityFrom passes through to the store (task 520); it needs no scope beyond feedback.read.
// AppVersion and PagePath (task 521) copy from the item; feedback.read is enough to see them.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Application;

using static TimeWarp.Architecture.Features.Feedback.ListFeedback;
using ContractStatus = TimeWarp.Architecture.Features.Feedback.FeedbackStatus;
using DomainSeverity = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackSeverity;
using DomainStatus = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackStatus;

public sealed class ListFeedback
{
  public sealed class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private readonly IFeedbackStore FeedbackStore;
    private readonly FeedbackOwnerNames FeedbackOwnerNames;

    public Handler(IFeedbackStore feedbackStore, FeedbackOwnerNames feedbackOwnerNames)
    {
      FeedbackStore = feedbackStore;
      FeedbackOwnerNames = feedbackOwnerNames;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Query request,
      CancellationToken cancellationToken)
    {
      List<DomainStatus>? statuses = null;
      if (request.FeedbackStatus is { } feedbackStatus)
      {
        if (FeedbackContractMap.ToDomain(feedbackStatus) is not { } mappedFeedbackStatus)
        {
          return FeedbackProblems.InvalidStatus();
        }

        statuses = [mappedFeedbackStatus];
      }
      else if (!request.IncludeClosed)
      {
        statuses =
        [
          .. Enum.GetValues<ContractStatus>()
            .Where(feedbackStatus => !FeedbackStatusRules.IsClosed(feedbackStatus))
            .Select(FeedbackContractMap.ToDomain)
            .OfType<DomainStatus>()
        ];
      }

      Domain.FeedbackKind? feedbackKind = null;
      if (request.FeedbackKind is { } requestedFeedbackKind)
      {
        feedbackKind = FeedbackContractMap.ToDomain(requestedFeedbackKind);
        if (feedbackKind is null)
        {
          return new SharedProblemDetails
          {
            Title = "Invalid kind",
            Status = 400,
            Detail = "Kind must be a defined feedback kind."
          };
        }
      }

      DomainSeverity? feedbackSeverity = null;
      if (request.FeedbackSeverity is { } requestedFeedbackSeverity)
      {
        if (FeedbackContractMap.ToDomain(requestedFeedbackSeverity) is not { } mappedFeedbackSeverity)
        {
          return FeedbackProblems.InvalidSeverity();
        }

        feedbackSeverity = mappedFeedbackSeverity;
      }

      int pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);
      int page = Math.Clamp(request.Page, 1, MaxPage);
      FeedbackPage resultFeedbackPage = await FeedbackStore
        .ListAllAsync(
          new FeedbackListFilter(
            statuses,
            feedbackKind,
            request.FiledFrom,
            request.FiledTo,
            (page - 1) * pageSize,
            pageSize,
            request.SortByFeedbackListSortColumn,
            request.SortDescending,
            request.Search,
            feedbackSeverity,
            request.ActivityFrom),
          cancellationToken)
        .ConfigureAwait(false);

      IReadOnlyDictionary<PrincipalId, string> ownerNames = await FeedbackOwnerNames
        .FindManyAsync(resultFeedbackPage.Items.Select(static feedbackItem => feedbackItem.OwnerPrincipalId), cancellationToken)
        .ConfigureAwait(false);
      Item[] items =
      [
        .. resultFeedbackPage.Items.Select(feedbackItem => new Item(
          feedbackItemId: feedbackItem.Id,
          ownerPrincipalId: feedbackItem.OwnerPrincipalId,
          feedbackKind: FeedbackContractMap.ToContract(feedbackItem.FeedbackKind),
          feedbackStatus: FeedbackContractMap.ToContract(feedbackItem.FeedbackStatus),
          title: feedbackItem.Title,
          filedAt: feedbackItem.FiledAt,
          lastActivityAt: feedbackItem.LastActivityAt,
          ownerDisplayName: ownerNames.GetValueOrDefault(feedbackItem.OwnerPrincipalId),
          feedbackSeverity: FeedbackContractMap.ToContract(feedbackItem.FeedbackSeverity),
          appVersion: feedbackItem.AppVersion,
          pagePath: feedbackItem.PagePath))
      ];
      return new Response(totalCount: resultFeedbackPage.TotalCount, items: items, page: page, pageSize: pageSize);
    }
  }
}
