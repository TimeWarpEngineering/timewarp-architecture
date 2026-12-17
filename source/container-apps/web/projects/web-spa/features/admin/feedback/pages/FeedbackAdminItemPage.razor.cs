#region Purpose
// Registers the Admin/Feedback/{id} route and authorize policy; markup and behavior live in FeedbackAdminItemPage.razor.
#endregion

#region Design
// Not navigable: the list page is the entry. Read policy loads the thread; the manage controls
// sit inside an AuthorizeView on admin.feedback.manage and the endpoints enforce the same policy.
// The facts list shows the app version and page path recorded at filing (task 521), or
// "Not recorded" for items filed before them or without a page.
// The route token stays a Guid: the Blazor router binds only built-in route parameter types, so
// it cannot hand the page a FeedbackItemId. The page converts it once with FeedbackItemId.From when it sends the
// action, after the empty-id check; the action, contract and server all carry the typed id.
// Task 409: a thread entry a linked agent made for its author is marked "by linked agent <id>";
// an item filed by a linked agent shows "Filed by" with the agent id.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Feedback;

[Page("/Admin/Feedback/{FeedbackItemId:Guid}", Policy = PermissionIds.AdminFeedbackRead)]
[Authorize(Policy = PermissionIds.AdminFeedbackRead)]
partial class FeedbackAdminItemPage;
