# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 9c055bf6cdf1c17fdcfac392f2c7faf1b749f5be..9c10894470040cc7d9f255eac2940230adad8c55
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: .github/scripts/nightly-alert.py:60

Violation. Repeat failures do not reach Steven. Trigger (produced): the nightly fails while the incident issue is already open, as in the 29-night streak. `report` then sends a PATCH to issues/{n} with the same title and assignee and a new body. To my knowledge GitHub notifies on assignment, comments and state changes, not on a body edit. I could not open the GitHub docs to confirm this, and work.md records only that the assignee is eligible (204), not that an update notifies. Impact: Steven gets one notification for the whole streak, although the task says a failed nightly must reach Steven. The edit also overwrites the previous night's variants and tests. Fix: when the issue exists, also post a comment to issues/{n}/comments with the run link, conclusion, variants and tests. `api` picks PATCH for every path that starts with `issues/`, so the comment call needs POST. Record in work.md how the notification works. Recurrence: make test-nightly-alert.py assert that each repeated failure, cancellation and timeout posts a comment.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-infrastructure/global-usings.cs

Violation. The recorded all-green matrix does not cover the code this branch merges into, and the nightly stays red after the merge. Trigger (produced): scheduled run 51801946209 on master a0cd8770a (2026-12-25) fails SmokeNoPostgres at build with CS0246, `ChatKeyMergeStep` not found, at in-memory-identity-stores-module-infrastructure.cs(52,52). Task 678 registers that type unconditionally, but on origin/master `global using TimeWarp.Architecture.Features.AgentChats;` (global-usings.cs:45) sits inside the `#if(postgres)` block. This branch is 26 commits behind, so run 51801758633 on 0012c8948 never compiled that code. I found no to-do, in-progress or backlog card on origin/master that tracks the break. Impact: NoPostgres apps do not compile, and the first nightly after the merge fails. Fix: merge origin/master, move that using out of the `#if(postgres)` block, run the NoPostgres variant with its app tests, then repeat the hosted nightly matrix on the merged head and record the link. Recurrence: the NoPostgres pull request check that work.md describes would have caught this. Add this break as evidence there. Adding the check still needs Steven's agreement.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: source/libraries/timewarp-identity/settings/scope-instructions-rules.cs:31

Opportunity. The same defect fixed here for llms.txt, auth.md and the Ask support link remains in the built-in Ask scope text. `ScopeInstructionsRules.Default` tells the model to suggest `[Feedback](/Feedback) to reach the site's team`. Trigger (produced): a NoPostgres app with a host chat key, scope mode InstructionsOnly and no edited scope text. `AnswerScope.InstructionsFor` sends that default when it declines an out-of-scope request. Impact: the assistant links people to a page the app does not have. The text predates this branch and lives in the TimeWarp.Identity package, which has no postgres flag, and its Design region says the wording was measured. Fix: let the app supply the variant's default, so that without Postgres the Feedback clause is dropped, both in the relay and in the `DefaultScopeInstructions` values the settings contracts return. If that is too wide for this task, file a follow-up task and record its id in work.md. Recurrence: a test without Postgres that the effective default does not contain `/Feedback`.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: .github/scripts/nightly-alert.py:29

Opportunity. The parser reads only names matching `Smoke\w+` from a `Template smoke FAILED — ` line. template-smoke-runner.cs also writes that line for the dotted-name app (Contoso.Shop), for the template UserSecretsId values, for generated apps that share an ingress-port, and for generated apps that share a UserSecretsId. Trigger (produced): any of those checks fails in a nightly. Impact: the issue says `No variant or test failures reported in the available logs.` although the log names the cause. Fix: when a FAILED line has no `Smoke…` name, add the text after the dash to the issue as the failure. Recurrence: add a `Template smoke FAILED — Contoso.Shop` case to test-nightly-alert.py.

## Reviewer summary

Round 1 review of 9c1089447, effort 2, general axis. The diagnosis and the test fixes hold up. Four findings are open: two bugs, one suggestion and one nit. The walk needs a fix pass.

What I checked:
- **Hosted proof.** Run 51801758633 succeeded on 0012c8948. Only the kanban task.md and work.md changed after that commit.
- **Flags.** Every project with a new `#if postgres` region defines `postgres`, so no test silently disappears in this repository.
- **Weakened assertions.** The setup-command check removed from the CtrlK test is still covered by the assistant-off and Ask readiness tests.
- **Packing.** The template package project includes only the setup action and the app workflow from `.github`. The locally generated SmokeDefault app has no alert files.
- **Goal restatement.** It matches the task, so there is no misread to record.

Findings:
- **M1 (bug):** the alert notifies Steven when it opens the issue, but each later failure only rewrites the issue body. As far as I know GitHub does not notify on a body edit. I could not open the GitHub docs to confirm that, and work.md does not settle it either.
- **M2 (bug):** the green matrix predates task 678 on master. In the newest scheduled nightly (51801946209, 2026-12-25) the NoPostgres app no longer compiles, and nothing in this branch fixes that. Merging as is leaves the nightly red.
- **M3 (suggestion):** the built-in Ask scope text still points people to `/Feedback` in apps without that page.
- **M4 (nit):** failures the smoke reports without a `Smoke…` name produce an issue that says no failures were reported.

Commands I ran: the offline alert test (it passed), and the alert's log parser on two real failed nightly logs, to check for wrong or missing variant names. On the 2026-12-24 log it named all seven failed variants and their tests. I ran no build, test suite or audit, and I changed no files in the repository.

Risks that are not findings: nothing in CI runs the offline alert test, and the picker and dark-theme causes are recorded as inferred, not traced.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
