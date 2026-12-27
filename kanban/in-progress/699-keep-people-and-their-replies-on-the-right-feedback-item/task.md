# Keep people and their replies on the right feedback item

## Description

The feedback pages can show the wrong item, move a person away from the page they chose, and lose what they type.

Findings: RR-spa-features-01, RR-spa-app-08, RR-spa-features-02, from the repository review in task 663.

## Propagation

likely

## Evidence

The cited code was read on master on 2026-12-25. Nothing has been reproduced by running it.

- **Wrong item (features-01).** `feedback-state.open-feedback.cs:85-92` clears the open item only on a 404. When another item fails to open in any other way, the previous one stays on screen, and `FeedbackItemPage.razor:59-96` sends the reply to that previous item. If the request throws, the admin page does the same.
- **Pulled back (app-08).** `feedback-state.open-feedback.cs:73-77` and `feedback-state.list-my-feedback.cs:65-68` navigate when they succeed. If the person has already left, a late answer pulls them back. On a feedback page, an agent can also move them without asking.
- **Lost input (features-02).** `Section` removes its content while its action runs. After one report is sent, the paste listener (`FeedbackListPage.razor:80-86`) stays on a removed element, so a picture pasted into the next report is ignored. On the review page (`FeedbackAdminListPage.razor:138`), the search box loses focus and keystrokes.

Read first, in `kanban/in-progress/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/`: `rr-spa-features-01.md`, `rr-spa-app-08.md`, `rr-spa-features-02.md`. They correct the original claims and list the counterexamples already ruled out.

## Requirements

- Start by reproducing each finding with a failing test. If one does not reproduce, record why and change nothing for it.
- Never show or reply to an item whose id is not the one in the address. When opening fails, for any reason, show an error and no item.
- State handlers rebuild from before the action when a request throws, so clearing inside the same action is undone. Clear before it, or turn the exception into a normal failure.
- Delete both navigations. The command palette goes to `/Feedback` itself.
- Keep the report form in place while it sends, with the spinner beside it. Remove the loading swap from the filter section only. Do not change `Section` for every page.

## Checklist

- [ ] Reproduce each finding and record the result.
- [ ] Tests for the filer and admin pages: open A, then fail to open B with a 500 and with a thrown request. No item is shown and nothing can be sent to A.
- [ ] Test: leave before each answer arrives. The address stays where the person went.
- [ ] Browser test: send one report, then paste a picture into the next.
- [ ] Browser test: type in the review search, pause, and keep typing in the same focused box.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

- These also cover RR-spa-features-06 and RR-spa-features-10, which the review folded into app-08 and features-02.
- Feedback is only in apps with Postgres. Keep the tests out of the variants that do not contain it. 694 fixes that problem for older tests.

## Session

- Created: fdc653bf-ebac-493e-9e49-98a6d18b882b (2026-12-25)
