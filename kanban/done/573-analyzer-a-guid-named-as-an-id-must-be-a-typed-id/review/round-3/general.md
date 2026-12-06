# Round 3 — general
**Date:** 2026-12-07
**Scope reviewed:** CI fix delta `e7ffa7d32` (`resource-reference-registry-generator-tests.cs` and the Results note in `task.md`), prior M1 and M2 on the current skill pages and `FeedbackItemPage.razor`, and the eleven screenshots under `evidence/`. Recorded gates in `task.md` cover the fixture (`./bin/dev build` and `timewarp-architecture-sourcegenerator-tests`). Gates were not re-run.

## Summary

The registry-generator fixture now emits `gadget` with id type `GadgetId` and expects `ListSprockets`, whose item id is `System.Guid`, to be skipped. That follows TWA0033: `ReferenceableResourceShape.IsTypedId` accepts a value type with a `Guid` `Value` and a static `From(Guid)`, which the fixture's `GadgetId` has, and it rejects `System.Guid`. `ListWidgets` still uses `Item[]` and is emitted, so the skip is the id type. The Results section states the contract change. M1 and M2 stay fixed. The eleven evidence pages were opened again; titles, placement, and copy still match the records they show. No new issues.

## Resolved prior

### M1 — Severity: suggestion — Status: fixed
- File: skills/tw-web-api-contracts/SKILL.md:86
- Description: The attribute table still shows `{RoleId:RoleId}` and `{Date:datetime}`, and says `guid` is for a value that is not an id (TWA0056). The checklist at line 433 says `{RoleId:RoleId}` for an id and never `{…Id:guid}`. `references/route-grammar.md` line 22 uses `{ItemId:ItemId}`. The CI commit did not edit these files.
- Suggestion: none remaining
- Status: fixed

### M2 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackItemPage.razor:42
- Description: `PageHeading` is the loaded item title. Receipt, Kind, Status, and Link stay labeled, and the permalink text is "Permalink". `evidence/feedback-item-page.png` shows the heading "Picker and paste". The CI commit did not edit this page.
- Suggestion: none remaining
- Status: fixed

## Issues

No new issues.
