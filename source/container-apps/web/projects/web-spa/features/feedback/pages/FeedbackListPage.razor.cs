#region Purpose
// Registers the feedback list route and the authorize policy.
#endregion

#region Design
// Navigable so the shell and the Ctrl-K page list can offer it. Policy matches the three
// feedback endpoints (feedback.file.self). The detail route is a separate page and is not navigable.
// Screenshots (task 303-001): "Capture this page" dispatches ScreenshotState.CaptureForFeedback,
// which records the capture it took as ForFeedback (only that action sets it, so an agent capture
// landing during the click cannot be uploaded in its place), and the page uploads ForFeedback.
// "Attach capture of {path}" offers the latest capture from another route (the page the person
// came from). Both upload through UploadOneAsync, the same limits, validation and
// UploadFeedbackAttachment action as a picked or pasted file, and show the usual removable preview.
// Capture and upload stay two actions sequenced by the page: ScreenshotState (platform tier)
// cannot reach Feedback's upload, a handler never dispatches another action, and the client-side
// limits, preview and markdown link live in UploadOneAsync, shared with paste and the file picker.
// File picker (task 511): a hidden FluentInputFile (no drop zone) opens from the outline
// "Choose files" FluentButton through AnchorId, so the browser's own file widget never shows.
// OnInputFileChange hands the native change event to OnFilesAsync, which skips FluentInputFile's
// own reading; Mode is Buffer only so the component never tries a temporary folder. aria-label and
// data-qa pass through to the hidden input, so tests still call setInputFiles on FeedbackFile.
// Task 543: the filing draft (kind, title, body, email copy) reports dirty against the empty
// draft (complaint, no title, no body, email copy off). A successful submit resets only fields
// unchanged since dispatch. Immediate binding includes the focused field before blur.
// Attachment rows are store state and do not count. A markdown link
// written into the body does, because the body changed. DisposeAsync clears the key and then
// releases the store subscription.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

[Page("/Feedback", Policy = PermissionIds.FeedbackFileSelf, Navigable = true, Description = "File feedback and review the filings you submitted.", AgentActions = [typeof(FeedbackState.SubmitFeedbackActionSet.Action), typeof(FeedbackState.ListMyFeedbackActionSet.Action), typeof(FeedbackState.OpenFeedbackActionSet.Action)])]
[Nav(NavGroup.Account, Order = 4)]
[Nav(NavGroup.Footer, Order = 1)]
[Authorize(Policy = PermissionIds.FeedbackFileSelf)]
partial class FeedbackListPage;
