# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 51aa08544508b96dbf6aca51c505128900ae7be9..2a676466b8105084a4a326dc792010251171dc1c
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 0 | 3 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/app-features.cs:38

Violation. The dev CLI treated a freshly generated PostgreSQL app as an app without PostgreSQL, because the feature marker was the migrations folder that generated apps no longer ship. Fixed in d9d99016b: the marker is now the context file, and run, publish, deploy, deploy migrate and add-migration stop without history and name `dev db init`. The round 3 delta does not touch this code.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/role-migration-seed-tests.cs:45

Violation. A shipped test compared the first migration with the current role seed, so a normal incremental seed change made it fail for good. Fixed in d9d99016b: the test is deleted, and the pending-model check and role store tests still cover the seed. Unchanged in round 3.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-identity/settings/entra-tenant-ids.cs:15

Opportunity. Design regions described deleted migrations and tests as current. Fixed in d9d99016b: every place listed in round 1 is rewritten. Two other mentions are recorded as M6. Unchanged in round 3.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-slice-isolation/SKILL.md:205

Opportunity. Skills told an agent to add an incremental migration before initialization. Fixed in d9d99016b: the skills separate the steps before and after `dev db init`, and add-migration refuses to run without history. Unchanged in round 3.

### M5 — Severity: nit — Status: wontfix

- Axis: general
- Location: documentation/developer/guides/split-postgres-baseline.py:1

Opportunity. The baseline refresh depends on a Python script that splits generated EF output on exact text, while the org convention is a C# runfile or a dev verb. Fix: a small runfile, or an audit exception that removes the split. Wontfix rationale: the script is maintainer-only, is excluded from the template pack, raises an error when a marker is missing, and does not affect generated apps.

### M6 — Severity: nit — Status: wontfix

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/ef-payment-state-tests.cs:6

Opportunity. Two Design regions still mention deleted migrations: ef-payment-state-tests.cs:6 names 'the committed AddPaymentState migration', and source/libraries/timewarp-identity/credentials/credential.cs:42 describes a migration that moves agent-key labels. Fix: say 'the committed migrations' in the first and delete the sentence in the second. Wontfix rationale: comment text only, no behavior or instruction depends on it. Correct it the next time either file is edited.

### M7 — Severity: nit — Status: wontfix

- Axis: general
- Location: tools/dev-cli/services/app-features.cs:52

Opportunity. The recorded `dev template-smoke --matrix` run predates the round 1 fixes, which change dev CLI files that ship to generated apps. Now narrower: the template-smoke job passed in PR CI run 51392402281 at 6b9a7e64c, which includes those fixes, so the default variant is covered. Only the flag-off variants have no run. Fix: rerun `dev template-smoke --matrix` and record it. Wontfix rationale: the nightly run covers the matrix, and round 2 found no flag-off compile problem by reading. The round 3 delta touches only a test and a comment in template-only files.

## Reviewer summary

Round 3 review of task 668 at 2a676466b. The delta is one product commit, 1f0f6dfdf, which fixes the red CI on PR #890. The fix is correct, I raise no new finding, and nothing is open.

**What was red:** in run 51392402281 one test failed, RawInitLiteral_Should_AppearOnlyInGitNewRepo. It treated the new `dev db init` route and its smoke call as raw `git init` calls. The template-smoke, integration, publish and skill-lint jobs all passed in that run.

**The fix:** the test now ignores two exact database expressions, each only in its own file. A raw `git init` call in either file, or anywhere else in tracked C#, still fails the test. This is a narrow exception with a stated reason, not a weakened check.

**CI has not run on the fix yet.** GitHub shows no checks for 1f0f6dfdf because the PR conflicts with master. The only conflicting file is this task's `work.md`. The local branch tip merges cleanly with current master in a trial merge, so CI should start once the host pushes it. Do not treat the PR as ready until that run is green.

**Master moved on:** task 666 landed there. Its only change to a stored settings type is comment text, so by reading, the consolidated baseline migration still matches the model.

**Remaining risk:** the template variants without web or PostgreSQL have not been smoked since the round 1 fixes and wait for the nightly matrix (M7).

I ran no build, test or audit commands and relied on the recorded Results, the CI log and read-only git. The implementer's restatement matches the task, so there is no misread to record. I added round 3 to the review section of `work.md`. The disposition stays accepted-exceptions (M5, M6, M7).
