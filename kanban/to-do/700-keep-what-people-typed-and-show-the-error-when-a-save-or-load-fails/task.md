# Keep what people typed and show the error when a save or load fails

## Description

Several pages treat a failed save as a success. The form closes or resets, and the person loses what they typed. Some pages also show an empty list when the list failed to load.

Findings: RR-spa-core-01, RR-spa-features-03, RR-spa-features-09, RR-spa-features-11, from the repository review in task 663.

## Propagation

likely

## Evidence

The cited code was read on master on 2026-12-25. Nothing has been reproduced by running it.

- **Expired session (core-01).** In the browser-side app, `identity-session-authentication-state-provider.cs` treats an expired or unreadable session as signed out, and `ApiHandler` then skips the action without a message. Saving AI settings wipes the pasted API key, and a reply can lose its draft.
- **Failed saves (features-03).** `ProfilePage.razor:147-151`, `RoleEditForm.razor:67-74`, `AgentLinksPage.razor:87-91` and `AddPasskeyPrompt.razor:90-98` reset or close whatever the result. Answering No to clearing the AI settings (`AiPage.razor:501-505`, `ProfilePage.razor:182-185`) also drops unsaved edits.
- **Expired agent access (features-09).** `AgentLinksPage.razor` describes an expired permission as current. Its editor preselects "Keep", which the server refuses because the date is in the past.
- **Failed loads (features-11).** Agent links, my feedback and roles show an empty list when the first load fails. Agent links can then look as if no agent has access.

Read first, in `kanban/in-progress/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/`: `rr-spa-core-01.md`, `rr-spa-features-03.md`, `rr-spa-features-09.md`, `rr-spa-features-11.md`. They correct the original claims and list the counterexamples already ruled out.

## Requirements

- Start by reproducing each finding with a failing test. If one does not reproduce, record why and change nothing for it.
- A person's own save always reaches the server, so an expired session gives the normal error. Background loads may still be skipped. "Could not read the session" is not the same as "signed out".
- Close or reset a form only after a success that the save itself recorded. A failure flag alone is not enough: it misses No, and it is rolled back when the request throws.
- Solve this once, with a result that says success, skipped or failed, instead of a separate flag on each page.
- An expired agent permission says Expired and is not described as current. The editor then offers a new period instead of Keep. A stored permission that the person no longer holds stays selected and visible.
- A list that has never loaded shows an error, not "none yet". A list that has loaded keeps its rows when a later load fails, and shows the error.

## Checklist

- [ ] Reproduce each finding and record the result.
- [ ] Test each form with a refused save and with a thrown request. The input stays and an error shows.
- [ ] Test: the session read fails during a save and during a second reply. The key and the draft stay.
- [ ] Test: answer No to clearing the AI settings. Unsaved edits stay.
- [ ] Test an expired agent permission: the text, the default choice and a successful save.
- [ ] Test a failed first load and a failed later load for each of the three lists.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

- The failed feedback item page belongs to 699. This task covers only the feedback list.

## Session

- Created: fdc653bf-ebac-493e-9e49-98a6d18b882b (2026-12-25)
