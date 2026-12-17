#region Purpose
// Registers the feedback permalink route. Not a nav destination.
#endregion

#region Design
// The list page is the navigable entry. This route is the permalink the receipt links to.
// Policy matches the read endpoint so another principal is stopped before the handler.
// The route token stays a Guid: the Blazor router binds only built-in route parameter types, so
// it cannot hand the page a FeedbackItemId. The page converts it once with FeedbackItemId.From when it sends the
// action, after the empty-id check; the action, contract and server all carry the typed id.
// Task 409: a thread entry a linked agent made for its author is marked "(by a linked agent)".
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

[Page("/Feedback/{FeedbackItemId:Guid}", Policy = PermissionIds.FeedbackFileSelf, AgentActions = [typeof(FeedbackState.SubmitFeedbackActionSet.Action), typeof(FeedbackState.ListMyFeedbackActionSet.Action), typeof(FeedbackState.OpenFeedbackActionSet.Action)])]
[Authorize(Policy = PermissionIds.FeedbackFileSelf)]
partial class FeedbackItemPage;
