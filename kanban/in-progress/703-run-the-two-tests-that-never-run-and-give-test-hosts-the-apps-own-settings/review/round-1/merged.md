# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 32a87860c79c2d6672e2ebea0603cd7572c87126..bdd85b76b647a9f3ac8576871a38e8d77774302e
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
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tests/tools/dev-cli-tests/workflow-path-fixture.cs:11

Violation. A check is silenced by rewording the code it scans. Rule: TestSources_Should_.Not_Reference_Kanban_As_A_Path (tests/container-apps/web/web-spa-playwright-tests/screenshot-path-guard-tests.cs) fails on any string literal under tests/ that starts with kanban as a path segment. Trigger (produced): the guard already failed on the simulated Git paths in green-key-tests.cs, release-packages-tests.cs, template-package-paths-tests.cs and workflow-path-classes-tests.cs. This change builds the same strings from KanbanExclusion[1..^2], so the regex no longer matches. The inputs have the same values, so the only effect is that the guard passes. Impact: the guard's false positive on classifier inputs is still there, and the next plain literal fails the nightly Playwright suite again. The repo now also has a shared KanbanPrefix that lets any dev CLI test build a real kanban path unseen. The fixture's Purpose says it keeps paths aligned with the push exclusion and does not mention the guard. Fix: restore the plain literals in the four files, delete workflow-path-fixture.cs and its global using, and correct the false positive in the guard itself. For example, exempt the named dev CLI classifier test files, whose kanban strings are classifier inputs and never opened, and state that reason in the guard's Design region. If that is out of scope for this task, revert these edits and record the existing failure for its own task. Recurrence: an explicit exemption in the guard, with its reason, keeps every other test file covered.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/program-104-sunny-paths-tests.cs:10

Opportunity. A Design region is out of date because of this change. Lines 10-11 say the paid surfaces are PostConfigured because 'test host config layering re-applies Enabled:false from base appsettings otherwise'. The host no longer layers a base appsettings.json from the test output, and the new Should_Use_Web_Development_Settings_Without_A_Test_Override test shows both Enabled flags stay true. The same claim was corrected in invoke-metered-capability-tests.cs but missed here. Trigger (produced): anyone reading this region for intent. Impact: it gives a false reason for the PostConfigure and describes host behavior that was removed. Fix: reword it as in the metered file, saying the PostConfigure pins the paid surfaces' settings independently of the Development defaults. Keep the PostConfigure itself. Recurrence: none practical beyond searching for the old layering claim when the host's layering changes.

## Reviewer summary

I reviewed task 703 at bdd85b76b (round 1, general axis). The core work is correct, but two findings are open, so it needs a fix pass.

What holds up: both OpenAPI registration tests now return Task, and the recorded run shows both executing. The shared test host no longer loads whichever appsettings.json was copied to the test output. It reads an optional appsettings.<assembly>.test.json, placed after the environment JSON and before environment variables. New tests cover the Development flags, the single base settings source and the override order. The metered PostConfigure is kept, and the Jaribu change is described for a separate task. The implementer restatement matches the task, so there is no misread to record.

Open findings:
- M1 (bug): four dev CLI test files had their "kanban/..." literals rewritten through a sliced constant, so the screenshot path guard's regex no longer matches them. The guard's false positive was hidden, not fixed.
- M2 (suggestion): the Design region in program-104-sunny-paths-tests.cs still describes the settings layering this change removed.

I ran no build, test or audit; this review relies on the diff, the code it reaches and the recorded results. Those record a clean build and audit. All 71 Playwright cases passed only across the initial run plus targeted retries: two failures passed when rerun alone, and the third was the guard failure behind M1. I added a short round 1 note to Results in work.md and left it unstaged. There is no disposition yet.

## Reviewer detail

fix pass needed for open findings M1, M2
