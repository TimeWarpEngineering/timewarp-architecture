# Round 2 — general
**Date:** 2026-12-02
**Scope reviewed:** fix delta `c617e71e5` ("address round 1 review findings M1-M7"): `page-nav-collector.cs`, `page-emitter.cs`, `page-model.cs`, `page-source-generator.cs`, `page-source-generator-nav-tests.cs`, `page-source-generator-registry-tests.cs`, `narrow-shell-playwright-tests.cs`, `.template.config/template.json`, `evidence/readme.md`, and the task.md `## Results` / `### Gates` update. Each round 1 finding was re-checked against that diff and the recorded gates.

## Summary

The fix pass covers all seven round 1 findings. The generator no longer hard-codes `NavPlacement` values. It takes the member name from the `[NavGroupIn]` argument's enum symbol and emits `NavPlacement.<Member>`. An undefined value now gets its own TWE020 message, and a test covers it. The deleted Design-region rationale is back. The const-`Description` / const-`Order` registry test is back. The outside-click dismissal assertion is restored in the Playwright test. The matrix smoke was run and found a missing `!postgres` exclude for a feedback-only test file, which is now fixed. One new nit: the evidence disclosure list is incomplete.

## Re-verification of round 1

- **M1 (bug):** fixed. `narrow-shell-playwright-tests.cs:318-324` clicks `h1`, expects `desktopMenuList` hidden, then reopens the menu and clicks Agent links. The recorded Playwright run passed 2/2.
- **M2:** fixed. `page-nav-collector.cs:127-146` checks that the argument is an enum, finds the member by its constant value, and reports `undefined {Enum} value N` when no member matches. `PlacementLiteral` and the `int Placement` field are gone (searched: no remaining references). `PageNavModel.PlacementMemberName` is a string, so incremental-cache equality still holds. `Should_Report_TWE020_With_Distinct_Message_For_Undefined_NavPlacement_Value` checks the new text and checks that the old "missing [NavGroupIn" text is absent.
- **M3:** fixed. `page-source-generator.cs:45-80` restores the stacked-`[Page]` rationale, the alias-only `[Parameter]` reason, the TWE010 shape-normalization rules, the `AgentActions` resolution and task 537 note, and why a held Diagnostic broke caching.
- **M4:** fixed. `Should_Read_Description_And_Nav_Order_From_Constants` checks a const `Description` and a const `[Nav]` `Order` (200) in the emitted registry row.
- **M5:** fixed. `### Gates` records `template-smoke --matrix`: six variants passed. `SmokeNoPostgres` failed on `feedback-list-dirty-tests.cs`, which tests the postgres-only `FeedbackListPage` (task 543) but was not in the `!postgres` exclude list. The exclude was added (`template.json:162`) and `--variant SmokeNoPostgres` was re-run green. This is a correct boyscout fix of a gap that was already on master.
- **M6:** fixed. The Purpose and Design regions now describe the task 556 assertions: Account entries absent from the sidebar and drawer, their order in the account menu, the `postgres`-conditional Feedback entry, outside-click dismissal, and RouteState navigation.
- **M7:** fixed. `evidence/readme.md` now has a "Capture disclosures" block that names the missing api/grpc backends, the captures taken before async loads finished, and the scrolled `nav-menu.png`.

## Issues

### Issue 1 — Severity: nit
- File: kanban/in-progress/556-pages-declare-their-menu-with-a-typed-nav-attribute-and-the-account-menu-is-generated/evidence/readme.md:7
- Description: The disclosure names five captures taken before the profile loaded (principals, roles, counter, settings, profile-page). Six more also show the unloaded "Account" sidebar card and a blank header avatar: `services-page.png`, `test-page.png`, `design-system-page.png`, `claims-page.png`, `feedback-list-page.png`, and `passkeys-page.png`. Also, `settings-page.png` and `profile-page.png` show the profile loaded; only their page cards are still loading.
- Suggestion: Say "several per-page captures" without an exhaustive list, or list every affected file.
- Status: open
