# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: d0fb47dc1ea68d4cf1637c61fefc00a807d908f4..63c558ebee558a2cd0428db373d4dcd2815f86a9
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: kanban/in-progress/694-001-omit-the-feedback-link-from-default-ask-scope-instructions-without-postgres/work.md:40

Violation. In round 1 the no-Postgres variant had never been compiled or tested, although the checklist item for testing both variants was ticked. Fixed: work.md now records a passing `./bin/dev template-smoke --variant SmokeNoPostgres --app-tests` run (604 web Jaribu tests and all eight generated test projects, including 738 web server integration tests and 61 Playwright tests) and a passing `./bin/dev template-smoke --matrix` run over all eight variants. It also records that the task 131 template processing issue did not recur in the packed template. Verified by reading the record; the gates were not re-run.

### M2 — Severity: suggestion — Status: fixed

- Location: source/libraries/timewarp-identity/settings/scope-instructions-rules.cs:48

Opportunity. The one-argument Effective(string? stored) had no production caller and silently fell back to the Feedback text. Fixed: the overload is deleted, so the compiler makes every caller supply a default. A search of tracked files finds only the relay in answer-scope-application.cs:58 and the identity tests calling Effective, and both use two arguments. The identity test now runs for both Default and DefaultWithoutFeedback.

### M3 — Severity: nit — Status: fixed

- Location: source/libraries/timewarp-identity/settings/site-settings.cs:44

Opportunity. Design regions were stale or silent about the variant split. Fixed: site-settings.cs says empty means the app's default. scope-instructions-rules.cs describes both constants and says only Default was measured. assistant-scope-instructions-details-contracts.cs explains that TimeWarp.Identity has no postgres flag and that only apps with Postgres ship the Feedback page.

## Reviewer notes

Reviewed the fix delta 8749433be..63c558ebe, re-read the round 1 product diff for context, and checked every tracked use of ScopeInstructionsRules. The only code change in the delta is the removal of the one-argument Effective overload, and no caller is left on it. The relay, GetSiteSettings and UpdateAssistantScopeInstructions still share AssistantScopeDefaults.Instructions, so they agree in both variants, and explicit site text still takes precedence. The identity test keeps its null, empty, whitespace and explicit-text assertions and now runs them for both defaults, so no check was weakened. The Design region edits match the code. The recorded no-Postgres app-tests run and the full smoke matrix cover the #else branches that this repository does not compile. The restated goal matches the task. M1, M2 and M3 are fixed, and there are no new findings.
