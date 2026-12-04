#region Purpose
// SetFilter and SetPage actions: change what the admin feedback list asks the server for.
#endregion

#region Design
// Pure state edits. The page dispatches FetchFeedbackList after either one. A filter change
// resets Page to 1 so a narrower result never lands on an empty page. Search is the list
// query's existing title filter. The action takes "" rather than null: the ActionSet method
// generator drops nullable annotations, so a null default would not compile. Blank becomes
// null on state; otherwise the trimmed text.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Feedback;

partial class FeedbackAdminState
{
  public static class SetFilterActionSet
  {
    public sealed class Action : IBaseAction
    {
      public Action(
        FeedbackStatus? feedbackStatus,
        FeedbackKind? feedbackKind,
        bool includeClosed,
        FeedbackSeverity? feedbackSeverity = null,
        string search = "")
      {
        FeedbackStatus = feedbackStatus;
        FeedbackKind = feedbackKind;
        IncludeClosed = includeClosed;
        FeedbackSeverity = feedbackSeverity;
        Search = search;
      }

      public FeedbackStatus? FeedbackStatus { get; }
      public FeedbackKind? FeedbackKind { get; }
      public bool IncludeClosed { get; }
      public FeedbackSeverity? FeedbackSeverity { get; }
      public string Search { get; }
    }

    internal class Handler(IStore store) : BaseHandler<Action>(store)
    {
      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        FeedbackAdminState.FeedbackStatus = action.FeedbackStatus;
        FeedbackAdminState.FeedbackKind = action.FeedbackKind;
        FeedbackAdminState.IncludeClosed = action.IncludeClosed;
        FeedbackAdminState.FeedbackSeverity = action.FeedbackSeverity;
        FeedbackAdminState.Search = string.IsNullOrWhiteSpace(action.Search) ? null : action.Search.Trim();
        FeedbackAdminState.Page = 1;
        return default;
      }
    }
  }

  public static class SetPageActionSet
  {
    public sealed class Action : IBaseAction
    {
      public Action(int page)
      {
        Page = page;
      }

      public int Page { get; }
    }

    internal class Handler(IStore store) : BaseHandler<Action>(store)
    {
      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        FeedbackAdminState.Page = Math.Max(1, action.Page);
        return default;
      }
    }
  }
}
