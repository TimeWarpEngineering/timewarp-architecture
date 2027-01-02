# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 2d7796c379e923762a46d58598fafd9a71e00350..7ffc765b1df20c8ed4a08e0525e8e6b2d6f0e04b
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: timewarp-templates/sync/plan.cs:88

Violation in round 1: a protected file that already matched the target still blocked the upgrade. Fixed in round 2: the `already` check runs before the Protected check and covers equal bytes, absent deletes and completed renames. The round 4 delta does not touch this code.

### M2 — Severity: bug — Status: fixed

- Location: timewarp-templates/sync/plan.cs:20

Violation in round 1: the protection patterns matched ordinary C#. Fixed in round 2: path names are anchored to whole segments, and source files match only quoted literals, private key blocks and UserSecretsId values. The round 4 delta does not touch this code.

### M3 — Severity: bug — Status: fixed

- Location: timewarp-templates/sync/ledger.cs:50

Violation in round 1: port created a ledger without a Baseline line. Fixed in round 2: port refuses unless exactly one Baseline line is present. The round 4 delta does not touch this code.

### M4 — Severity: suggestion — Status: fixed

- Location: timewarp-templates/sync/generation.cs:40

Opportunity in round 1: a release with a new template flag failed with a misleading message. Fixed in round 2 with a specific `needs a newer TimeWarp.Sync` message and an upgrade section in sync.md. The round 4 delta does not touch this code.

### M5 — Severity: suggestion — Status: fixed

- Location: timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj:82

Opportunity in round 1: nothing forced an engine version bump. Fixed in round 2: CheckSyncVersion fails the template pack when the engine changed since the nearest release tag and its version did not. The round 4 delta does not change the engine, so 1.0.1 stands.

### M6 — Severity: suggestion — Status: fixed

- Location: timewarp-templates/sync/ledger.cs:52

Opportunity in round 1: port accepted only a file changed by HEAD itself. Fixed in round 2: the evidence is the latest commit touching the file, and the working bytes must equal HEAD. The round 4 delta does not touch this code.

### M7 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/dev.cs:7

Opportunity in round 1: nothing shipped pointed to dev sync. Fixed in round 2: the ledger guide and the tw-dev-cli skill point to it, the Design region of dev.cs explains the bypass, and a missing .sync folder gives a clear message. The round 4 delta does not touch this code.

### M8 — Severity: bug — Status: fixed

- Location: timewarp-templates/sync/ledger.cs:20

Violation in round 2: port refused every task when any ledger row had a `|` in its text, and status and diff listed any line containing the word deferred. Fixed in 106d40e61 and confirmed in round 3: one shared reader honors escaped pipes, checks the cell count only on the target row, and picks deferred rows by the Disposition cell. The round 4 delta does not touch this code.

### M9 — Severity: nit — Status: wontfix

- Location: tools/dev-cli/services/workflow-path-classes.cs:18

Opportunity. The Design region lists the template content roots, but the fix added `.sync/` to TemplateRoots without naming it there. Trigger (produced): a maintainer reads the list, finds no `.sync/` folder in this repository, and may remove the entry as dead. Impact: reader confusion only; the package path test fails if the entry is removed. Fix: add `.sync/` to the list and say it is a path inside the template package, built from timewarp-templates/. Recurrence: TemplatePackageItems_Should_TriggerPullRequestSmokeAndMasterPush already enforces the real list. Wontfix rationale: comment only, behavior is enforced by a test, and it does not justify another fix pass. Add it on the next edit of that file.

## Reviewer notes

Reviewed the delta since round 3 (efb342ce2..7ffc765b1). The only product commit is fec3b6c6d; the rest is kanban content. I compared the fix with the failure log of CI run 53231599733, the package path test, the template pack project, the conformance test and its Design region, and the other dev-cli tests that read the changed filters.

Both failing tests are answered at their cause. The pack target emits five items: four land under `.sync/` and the last is `sync.md`. The new push filter entries and smoke path entries match all of them. The engine project now belongs to the template solution, and the one accepted unlisted path in the conformance test matches that test's stated rule, so no check was weakened. The line ending change in the template solution follows `.gitattributes`. I found no other test that the new entries would break.

The recorded validation covers the change: build, both previously failing tests and audit passed. I ran no gates and no targeted command against the product. CI has not run on this commit. One comment-only nit, M9, is recorded as wontfix. Nothing is open.
