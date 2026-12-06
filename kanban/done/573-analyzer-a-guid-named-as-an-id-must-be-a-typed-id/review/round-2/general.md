# Round 2 — general
**Date:** 2026-12-07
**Scope reviewed:** fix delta since round 1 (`61bbc242b`): `skills/tw-web-api-contracts/SKILL.md`, `skills/tw-web-api-contracts/references/route-grammar.md`, `FeedbackItemPage.razor` and its CSS, plus the eleven screenshots under `evidence/`. Recorded fix-pass results in `task.md` (build, the three Playwright files that open the item page, `lint-skills`). Gates were not re-run.

## Summary

Round 1's two suggestions are fixed on the delta. The contracts skill no longer teaches an id-named `{…Id:guid}` segment, and the filer feedback item page uses the item title as its heading and labels the receipt, kind, status, and permalink. The recorded build, Playwright runs, and skill lint cover that delta. The eleven evidence pages were opened again; the item page now matches its title, and the other pages are unchanged and still coherent. No new issues.

## Resolved prior

### M1 — Severity: suggestion — Status: fixed
- File: skills/tw-web-api-contracts/SKILL.md:86
- Description: The attribute table now shows `{RoleId:RoleId}` and `{Date:datetime}`, and says `guid` is only for a value that is not an id (TWA0056). The checklist at line 433 says `{RoleId:RoleId}` for an id and never `{…Id:guid}`. `references/route-grammar.md` line 22 uses `{ItemId:ItemId}`, and the kept-token example is `{Count:int}`. The later paragraph still mentions `{CredentialId:guid}` as the constraint the generator emits, then says TWA0056 reports a handwritten `{…Id:guid}` segment.
- Suggestion: none remaining
- Status: fixed

### M2 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackItemPage.razor:42
- Description: `PageHeading` is the loaded item title, and `TimeWarpPage` uses it, so the heading and the current breadcrumb read "Picker and paste". The card section stays "Feedback item". Receipt, Kind, Status, and Link are a definition list, and the permalink's text is "Permalink". `evidence/feedback-item-page.png` and `evidence/feedback-body.png` are that capture.
- Suggestion: none remaining
- Status: fixed

## Issues

No new issues.
