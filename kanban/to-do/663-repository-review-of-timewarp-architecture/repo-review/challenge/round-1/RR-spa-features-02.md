# RR-spa-features-02 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-features-02 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

RR-spa-features-02 Revise

The violation holds. `Section` renders a spinner in place of `ChildContent` while `LoadingActionType` is active (`Section.razor:25-26`, `:45-65`, and the same branch at `:81-100`). `[TrackAction]` stays active for the whole handler: `ActiveActionBehavior` records the action, awaits the rest of the pipeline, and clears it in `finally`. `IsAnyActive` matches that action type.

Paste fails after one real submit on the same page. The details box is inside the submit section (`FeedbackListPage.razor:426-520`, host at `:447`). `OnAfterRenderAsync` registers the listener once (`:80-86`). `Register` in `feedback-paste.ts:39-110` binds paste only on that element and the textarea in its shadow root. The observer watches that same node, so a new box built after the spinner is unseen. `SubmitFeedback` does not navigate (`feedback-state.submit-feedback.cs:6-7`, `:106-125`), and `SubmitAsync` clears the draft and stays (`FeedbackListPage.razor:392-399`). The image never reaches `ReceivePastedImage`, so `ReceivePasteRejected` never runs. A client-side validation failure never dispatches the action, so that attempt still pastes. Leaving the page disposes the component; the next visit attaches again. The file button and Capture this page do not use this listener.

The search box is replaced when a paused query fetches. `FilterBar` publishes 300 ms after the last key (`FilterBar.razor:29`, `SearchDebouncer` cancels the prior wait). `OnSearchChanged` stores the filter, then `FetchFeedbackList` (`FeedbackAdminListPage.razor:80-86`, `:138`). `SetFilter` is not tracked. The fetch is (`feedback-admin-state.fetch-feedback-list.cs:20`), so only the fetch unmounts the bar. Dispose cancels any keystrokes still waiting on the debouncer. The new box shows the stored search and is not focused. The page Design already kept the grid out of this swap because it destroys component state (`FeedbackAdminListPage.razor.cs:24-25`). The grid’s own `Loading` remains (`FeedbackAdminListPage.razor:179`).

The merged remedy does not fix the search half. Keeping the markup and disabling it still drops focus: a disabled field cannot remain the active element, and keystrokes during that time are discarded. The submit button is already disabled by `IsBusy` (`FeedbackListPage.razor:512`). Fourteen Razor files pass `LoadingActionType`; several of those sections use the swap so the previous payload is not shown during the fetch. Changing `Section` for all of them is a wider edit than these two controls need.

Corrected claim: **Violation.** `Section` removes its child content while the named action is in flight. On Feedback, that destroys the details box, and the one-time paste listener stays on the removed element, so the next paste on that page is ignored with no message. On Feedback review, the same swap removes the filter bar when a paused search fetches, so the box loses focus and keystrokes still in the debounce, or typed while the bar is gone, are dropped. Trigger (produced): file feedback and paste an image into the next report without leaving the page, or pause while typing a title on the review page and keep typing through the fetch. Fix: leave the file-feedback form mounted, with the spinner beside it and the details box enabled. Remove `LoadingActionType` from the filter section only. Recurrence: a browser test that submits once and pastes, and one that types, pauses, and types again in the same focused box.

ORACLE_RESULT: Done

Status: complete
