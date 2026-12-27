# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 0f8c02dd161fbc2037328b24abdacce331fac4ed..974c31ffe9c6daed6803bf28f27fbecba620ca99
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:291

Violation. The new link goes from one principal's detail page to another on the same route, and the page's draft tracking does not handle that. Routes.razor has no key, so the router reuses the component and only PrincipalId changes. No earlier link did this; the page previously linked only back to the list. Trigger (produced): open a merged account and click 'Merged into'. OnParametersSetAsync awaits OpenPrincipal for the survivor, and the page renders during that await. TrackDraftsAsync then builds its storage key from the new PrincipalId, while RoleBaseline, RoleDraft, ScopeBaseline and ScopeDraft still belong to the retired account and both BaselineReady flags are still true. AppliedRoleEpoch equals RoleEpoch, so nothing is restored and FormDraftSession.NoteAsync(survivorKey, retiredBaseline, retiredDraft) runs. Impact: (1) if the retired page is clean, NoteAsync treats the survivor's form as clean and drops a draft already stored for the survivor, so that unsaved work is lost. (2) If the retired page has unsaved ticks and the admin chooses Leave, those ticks are queued under the survivor's key. If the load takes longer than the 400 ms pause, or fails, they are saved there. RestoreAsync then puts them on the survivor's form when both accounts have the same baseline, for example both Member. A ticked Administrator role could then be saved on the wrong account. Found by reading the code; not reproduced in a browser. Fix: in OnParametersSetAsync, when the requested principal changes and before awaiting OpenPrincipal, set RoleBaselineReady and ScopeBaselineReady to false and clear the four draft and baseline sets. CopyDrafts sets them again after the load. Recurrence: add a case to principal-detail-dirty-tests.cs that changes PrincipalId on a rendered page with a dirty role draft and a stored survivor draft. Assert that the survivor's stored draft is kept and restored, and that no retired-account draft is stored under the survivor's key.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/features/feedback/feedback-owner-names-application.cs:67

Opportunity, deletion. This change moved AdminViewAsync from FeedbackOwnerNames.FindAsync to ForThreadAsync, so FindAsync has no production caller. Its only callers are in feedback-owner-name-tests.cs, lines 180 and 184 (AgentToken_WithAdministratorRole_Should_NotReadOwnerNames). Trigger (produced): search for callers of FindAsync on FeedbackOwnerNames. Impact: dead code stays, and the test that an agent token cannot read names runs a path the app no longer uses instead of the one that now returns owner and survivor names. Fix: delete FindAsync and point that test at ForThreadAsync (or the admin get handler), asserting that the profile directory is not asked. In the same edit, update the file's Purpose and Design regions, which still describe owner names only, to say the class also resolves merged authors for a thread. Recurrence: the retargeted test covers the live path.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/feedback/pages/FeedbackAdminItemPage.razor:158

Opportunity. The merged-author text is a block div between the entry label and its timestamp. Trigger (produced): any entry with a merged author, visible in feedback-admin-item-page.png. The timestamp falls onto its own line, indented by the 0.5rem left margin of .admin-feedback-when, while the entry below it reads 'Filer reply 2026-12-24T19:49:46Z' on one line. A linked-agent note would be pushed down the same way. Impact: the merged entry looks misaligned and its header no longer matches the others. Fix: move the @if block below the admin-feedback-when span, so the label, agent note and time stay on one line and the author line follows. Recurrence: retake the feedback screenshots after the move.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalsPage.razor:101

Opportunity. When any listed account is merged, MultiLine is on for the whole grid and its rows have no vertical padding. Trigger (produced): a list with a merged account, visible in principals-page.png and principals-page-dark.png. Text sits directly against the row borders, including on the unmerged Grace Chen row. Impact: the rows run together and are hard to scan, and once an organization has one merge the full list always looks this way. This is the only FluentDataGrid in web-spa that uses MultiLine, so no shared style covers it. Fix: add a small vertical cell padding for multi-line rows through the existing ::deep rules in DataGridFrame.razor.css, limited to multi-line grids so the others do not change. Recurrence: a rule in the shared frame covers the next multi-line grid. Retake the principals screenshots.

## Evidence

- ai-page.png
- feedback-admin-item-page.png
- principal-detail-page.png
- principals-page.png
- principals-page-dark.png
- feedback-admin-item-page-dark.png

## Reviewer summary

Round 1 review of task 693 at 974c31ffe. The server side is sound. All three responses resolve merged accounts through task 678's ResolveSuccessorsAsync, once per page. Names are returned only with admin.profiles.read, recorded ids stay as they were, and the filer's copy carries neither author nor survivor. The goal restatement matches the task, so there is no misread to record.

Four findings are open:
- M1 (bug): the new "Merged into" link on the principal detail page is the first link from one principal's detail page to another. The router reuses the page, so while the survivor loads, the retired account's role and scope drafts are noted under the survivor's draft key. That drops a draft saved for the survivor. On a slow or failed load it can also carry unsaved role ticks from the retired account onto the survivor's form.
- M2 (suggestion): FeedbackOwnerNames.FindAsync now has no production caller, and the agent-token test still covers that dead path.
- M3 (nit): the merged-author line pushes the entry's timestamp onto its own indented line.
- M4 (nit): rows in the principals list have no vertical padding once the grid is multi-line.

I ran no build, test or audit and relied on the implementer's record: build with 0 warnings and 0 errors, 52 tests passed across four files, template-smoke passed, audit 50 checks with 0 failures. M1 comes from reading the code, not from reproducing it in a browser. The recorded tests cover the handlers only; none covers moving from one principal's detail page to another.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
