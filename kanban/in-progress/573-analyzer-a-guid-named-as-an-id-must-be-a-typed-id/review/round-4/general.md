# Round 4 — general
**Date:** 2026-12-07
**Scope reviewed:** CI fix delta `6b150e821` (`open-api-request-agent-human-link-tests.cs` and the Results note in `task.md`), prior M1 and M2 on the current skill pages and `FeedbackItemPage.razor`, and the eleven screenshots under `evidence/`. Recorded gates in `task.md` cover this file (`./bin/dev build`, and the test failed on `format` before the change and passed after). Gates were not re-run.

## Summary

`HumanPrincipalId_Should_Be_A_Described_Uuid_With_An_Example` reads `type` and `format` from the component named by the property's `$ref`, and still requires the description and the example on the property. `HumanPrincipalId_Should_Be_Required` is unchanged. That matches OpenAPI for a `PrincipalId`: `OpenApiTypedId` puts `type: string` and `format: uuid` on the component, and the Results note for CI run 47695361583 says the document already did this. The dedicated typed-id suite still asserts `format: uuid` on the `PrincipalId` component. M1 and M2 stay fixed. The eleven evidence pages were opened again; titles, placement, and copy still match the records they show. The implementer restatement matches the task. No new issues.

## Resolved prior

### M1 — Severity: suggestion — Status: fixed
- File: skills/tw-web-api-contracts/SKILL.md:86
- Description: The attribute table still shows `{RoleId:RoleId}` and `{Date:datetime}`, and says `guid` is for a value that is not an id (TWA0056). The checklist says `{RoleId:RoleId}` for an id and never `{…Id:guid}`. `references/route-grammar.md` uses `{ItemId:ItemId}` and says TWA0056 reports a handwritten `{…Id:guid}`. The OpenAPI commit did not edit these files.
- Suggestion: none remaining
- Status: fixed

### M2 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackItemPage.razor:42
- Description: `PageHeading` is the loaded item title. Receipt, Kind, Status, and Link stay labeled, and the permalink text is "Permalink". `evidence/feedback-item-page.png` shows the heading "Picker and paste". The OpenAPI commit did not edit this page.
- Suggestion: none remaining
- Status: fixed

## Issues

No new issues.
