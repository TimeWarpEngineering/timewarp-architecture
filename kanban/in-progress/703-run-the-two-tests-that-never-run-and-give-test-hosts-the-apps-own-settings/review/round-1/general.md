# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 32a87860c79c2d6672e2ebea0603cd7572c87126..bdd85b76b647a9f3ac8576871a38e8d77774302e
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tests/tools/dev-cli-tests/workflow-path-fixture.cs:11

Violation. A check is silenced by rewording the code it scans. Rule: TestSources_Should_.Not_Reference_Kanban_As_A_Path (tests/container-apps/web/web-spa-playwright-tests/screenshot-path-guard-tests.cs) fails on any string literal under tests/ that starts with kanban as a path segment. Trigger (produced): the guard already failed on the simulated Git paths in green-key-tests.cs, release-packages-tests.cs, template-package-paths-tests.cs and workflow-path-classes-tests.cs. This change builds the same strings from KanbanExclusion[1..^2], so the regex no longer matches. The inputs have the same values, so the only effect is that the guard passes. Impact: the guard's false positive on classifier inputs is still there, and the next plain literal fails the nightly Playwright suite again. The repo now also has a shared KanbanPrefix that lets any dev CLI test build a real kanban path unseen. The fixture's Purpose says it keeps paths aligned with the push exclusion and does not mention the guard. Fix: restore the plain literals in the four files, delete workflow-path-fixture.cs and its global using, and correct the false positive in the guard itself. For example, exempt the named dev CLI classifier test files, whose kanban strings are classifier inputs and never opened, and state that reason in the guard's Design region. If that is out of scope for this task, revert these edits and record the existing failure for its own task. Recurrence: an explicit exemption in the guard, with its reason, keeps every other test file covered.

### M2 — Severity: suggestion — Status: open

- Location: tests/container-apps/web/web-server-integration-tests/features/program-104-sunny-paths-tests.cs:10

Opportunity. A Design region is out of date because of this change. Lines 10-11 say the paid surfaces are PostConfigured because 'test host config layering re-applies Enabled:false from base appsettings otherwise'. The host no longer layers a base appsettings.json from the test output, and the new Should_Use_Web_Development_Settings_Without_A_Test_Override test shows both Enabled flags stay true. The same claim was corrected in invoke-metered-capability-tests.cs but missed here. Trigger (produced): anyone reading this region for intent. Impact: it gives a false reason for the PostConfigure and describes host behavior that was removed. Fix: reword it as in the metered file, saying the PostConfigure pins the paid surfaces' settings independently of the Development defaults. Keep the PostConfigure itself. Recurrence: none practical beyond searching for the old layering claim when the host's layering changes.

## Reviewer notes

I reviewed the full product diff, the shared host and its callers, the web-server settings files, both task 663 challenges, and the recorded Results and validation steps.

Host settings: the override name comes from the hosted assembly name, and both renamed files match web-server. The file is inserted right after the environment JSON, so environment variables, command-line arguments and the in-memory overrides still win. The copied appsettings.json from another server is no longer read. The web-spa-integration-tests project does not use this host, so leaving its appsettings.json in place is correct. No template.json entry names the renamed files.

Tests: both registration methods return Task with their assertions unchanged. The new tests check the Development flags, a single base appsettings.json source, and that an environment variable provider follows the test file. The metered PostConfigure is unchanged and its new comment is accurate. The missing-signature check is left to Jaribu and described in Results, as the task asked.

Record: Results cover reproduction, the build, the shared-host suites, the Playwright retries and the audit. The restatement matches the task.

Problems: the dev CLI test edits avoid the screenshot path guard instead of correcting it (M1), and one Design region still describes the removed layering (M2).
