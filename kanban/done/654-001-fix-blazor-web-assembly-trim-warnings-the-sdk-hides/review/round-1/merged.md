# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: cc3170ad48d998496b34f6a011eb71811e28ae8b..90045e8765731dfc62460d2131f30af6d27dfff6
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/container-apps/web/projects/web-spa/components/page-agent-context.cs:246

Opportunity. The (JsonNode?) casts are what keep JsonArray.Add off its generic reflection overload, but nothing in the source or build says so. Trigger: a later edit adds JsonArray.Add(someString) or drops a cast that looks redundant. Impact: the IL2026 warning returns, and an ordinary publish hides it because the Blazor SDK suppresses trim warnings. Fix: ban the generic JsonArray.Add overload for web-spa with a message that names the JsonNode cast. Recurrence: that banned-symbol entry. Wontfix rationale: the task Notes exclude turning WebAssembly trim warnings into errors while residuals remain, current behavior is correct, and a repository-wide ban would also hit foundation-server and timewarp-402 call sites outside this task.

## Reviewer summary

Round 1 review of task 654-001 at 90045e876. The change is correct and nothing is open. One nit is recorded as wontfix, so the disposition is accepted-exceptions.

What the change does: JSON array appends in web-spa now bind the non-generic JsonArray.Add(JsonNode) overload. WebMCP discovery, WebMCP arguments, relay arguments, Ask Tag picks and sorted draft arrays use source-generated metadata. InputSelectNumber and the design-system SampleType carry the member-preservation annotations the framework asks for. No suppressions were added and the root NoWarn is unchanged.

I read the diff, the serializer options being replaced, the callers and the existing tests, and expect the same JSON as before. I ran no gates and no targeted command. The recorded residual lists add up to the recorded totals: 38 repository linker rows and 332 other rows, with the seven task ids at 37 and 240.

Recorded gates: dev build passed with 0 warnings and 0 errors, the diagnostic publish exited 0, and the audit passed 46 checks. Roslyn trim warnings fell from 57 to 33 and repository linker warnings from 61 to 37.

Risks: no test run is recorded for this change. The 27 related test files are not standalone runfiles, so the implementer left them to CI as the walk rules allow. The SPA integration files run in pull request CI. The two Playwright files run only nightly, although work.md says CI runs them; I noted that in the review disposition. The remaining 37 repository and 240 dependency warnings are unresolved trim risks, not proof that the app is trim-clean.

The implementer restatement matches the task, so I recorded no misread. I added the review disposition to work.md and left it unstaged for the host.
