# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 9c055bf6cdf1c17fdcfac392f2c7faf1b749f5be..9c10894470040cc7d9f255eac2940230adad8c55
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: .github/scripts/nightly-alert.py:60

Violation. Repeat failures do not reach Steven. Trigger (produced): the nightly fails while the incident issue is already open, as in the 29-night streak. `report` then sends a PATCH to issues/{n} with the same title and assignee and a new body. To my knowledge GitHub notifies on assignment, comments and state changes, not on a body edit. I could not open the GitHub docs to confirm this, and work.md records only that the assignee is eligible (204), not that an update notifies. Impact: Steven gets one notification for the whole streak, although the task says a failed nightly must reach Steven. The edit also overwrites the previous night's variants and tests. Fix: when the issue exists, also post a comment to issues/{n}/comments with the run link, conclusion, variants and tests. `api` picks PATCH for every path that starts with `issues/`, so the comment call needs POST. Record in work.md how the notification works. Recurrence: make test-nightly-alert.py assert that each repeated failure, cancellation and timeout posts a comment.

### M2 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-infrastructure/global-usings.cs

Violation. The recorded all-green matrix does not cover the code this branch merges into, and the nightly stays red after the merge. Trigger (produced): scheduled run 51801946209 on master a0cd8770a (2026-12-25) fails SmokeNoPostgres at build with CS0246, `ChatKeyMergeStep` not found, at in-memory-identity-stores-module-infrastructure.cs(52,52). Task 678 registers that type unconditionally, but on origin/master `global using TimeWarp.Architecture.Features.AgentChats;` (global-usings.cs:45) sits inside the `#if(postgres)` block. This branch is 26 commits behind, so run 51801758633 on 0012c8948 never compiled that code. I found no to-do, in-progress or backlog card on origin/master that tracks the break. Impact: NoPostgres apps do not compile, and the first nightly after the merge fails. Fix: merge origin/master, move that using out of the `#if(postgres)` block, run the NoPostgres variant with its app tests, then repeat the hosted nightly matrix on the merged head and record the link. Recurrence: the NoPostgres pull request check that work.md describes would have caught this. Add this break as evidence there. Adding the check still needs Steven's agreement.

### M3 — Severity: suggestion — Status: open

- Location: source/libraries/timewarp-identity/settings/scope-instructions-rules.cs:31

Opportunity. The same defect fixed here for llms.txt, auth.md and the Ask support link remains in the built-in Ask scope text. `ScopeInstructionsRules.Default` tells the model to suggest `[Feedback](/Feedback) to reach the site's team`. Trigger (produced): a NoPostgres app with a host chat key, scope mode InstructionsOnly and no edited scope text. `AnswerScope.InstructionsFor` sends that default when it declines an out-of-scope request. Impact: the assistant links people to a page the app does not have. The text predates this branch and lives in the TimeWarp.Identity package, which has no postgres flag, and its Design region says the wording was measured. Fix: let the app supply the variant's default, so that without Postgres the Feedback clause is dropped, both in the relay and in the `DefaultScopeInstructions` values the settings contracts return. If that is too wide for this task, file a follow-up task and record its id in work.md. Recurrence: a test without Postgres that the effective default does not contain `/Feedback`.

### M4 — Severity: nit — Status: open

- Location: .github/scripts/nightly-alert.py:29

Opportunity. The parser reads only names matching `Smoke\w+` from a `Template smoke FAILED — ` line. template-smoke-runner.cs also writes that line for the dotted-name app (Contoso.Shop), for the template UserSecretsId values, for generated apps that share an ingress-port, and for generated apps that share a UserSecretsId. Trigger (produced): any of those checks fails in a nightly. Impact: the issue says `No variant or test failures reported in the available logs.` although the log names the cause. Fix: when a FAILED line has no `Smoke…` name, add the text after the dash to the issue as the failure. Recurrence: add a `Template smoke FAILED — Contoso.Shop` case to test-nightly-alert.py.

## Reviewer notes

I reviewed the whole product diff against the task, the goal restatement, the diagnosis and the recorded results.

**Alert.** The workflow listens for completed CI/CD runs on master and reports only scheduled ones. It has its own job with contents read, actions read and issues write, so the test job stays read-only. Cancelled and timed-out runs are reported because anything other than success counts as failed. The offline test passes. On the 2026-12-24 log the parser named all seven failed variants and their tests. On the 2026-12-25 log it named every failed variant, and SmokeNoPostgres correctly had no test name because its build failed. The open and close paths are sound. The update path is probably silent (M1), and failures without a `Smoke…` name are lost (M4).

**Template output.** The `feedbackDiscoveryExample` switch matches the sentence in llms.txt. An empty `SupportUrl` hides the Support link in AskAnswerBar. The template package project packs only the setup action and app workflow from `.github`. One more place still advertises the missing page (M3).

**Tests.** The `#if postgres` regions sit in projects that define the constant, and they cover only features that variant lacks. The Ask test now checks the member message, and the privileged setup command stays covered elsewhere. The avatar test waits for `Member`, which appears only after the profile fetch fills the empty form, so it is a real synchronization point and not a longer timeout. The picker test keeps one file-chooser subscription for the page's lifetime and completes each chooser before the next key. The dark-theme tests wait for an interactive, signed-in Settings page before the role changes. The picker and dark-theme causes are recorded as inferences, and the hosted matrix passed with those fixes.

**Proof.** The hosted matrix is green on the last product commit, but master has since gained a NoPostgres compile break that the branch has not merged (M2).

Conclusion: the approach is right. M1 and M2 must be fixed for the task to meet its goal.
