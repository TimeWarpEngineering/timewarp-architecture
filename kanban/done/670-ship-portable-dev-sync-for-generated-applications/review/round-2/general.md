# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 7beef7b8252dc7ffc2538cbf1fbdfd622f3f7d1e..7bd746ac8642b5245bbe860af91461bd3351a43e
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: timewarp-templates/sync/plan.cs:88

Violation in round 1: a protected file that already matched the target still blocked the upgrade. Fixed: the `already` check now runs before the Protected check. It covers equal bytes, a delete where both sides are absent, and a completed rename (source absent, destination equal to next). The fixture ports settings.json exactly without a keep entry and expects `already M settings.json`.

### M2 — Severity: bug — Status: fixed

- Location: timewarp-templates/sync/plan.cs:20

Violation in round 1: the protection patterns matched ordinary C#. Fixed: path names are anchored to whole segments, and source files match only quoted non-empty literals, private key blocks and UserSecretsId values. Targeted check, run to confirm this one bug: a read-only Python script applied the new patterns to git tag diffs over the shipped source roots. It flagged 70 of 1030 changed files from beta.41 to beta.46 (15 by path, 55 by content) and 16 of 196 from beta.55 to HEAD. The first range was about 27% in round 1. The fixture covers a CancellationToken default under data-protection/ that merges and a literal password that stays protected.

### M3 — Severity: bug — Status: fixed

- Location: timewarp-templates/sync/ledger.cs:17

Violation in round 1: port created a ledger without a Baseline line. Fixed: port no longer creates a ledger and refuses unless exactly one `Baseline: task NNN / commit <sha>` line is present, with a message that points to kanban/readme.md. The Baseline lines in the four org ledgers match the pattern. The fixture covers a missing ledger and a ledger with no Baseline line, and checks that neither is written.

### M4 — Severity: suggestion — Status: fixed

- Location: timewarp-templates/sync/generation.cs:40

Opportunity in round 1: a release with a new template flag failed with a misleading message. Fixed with the minimum option: a specific `needs a newer TimeWarp.Sync` message, a matching message for unknown baseline inputs, and an Upgrade the sync engine section in sync.md. The fixture has a release with an extra tenancy parameter and expects the message.

### M5 — Severity: suggestion — Status: fixed

- Location: timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj:82

Opportunity in round 1: nothing forced an engine version bump. Fixed: CheckSyncVersion fails the template pack when timewarp-templates/sync changed since the nearest release tag and its version did not. The template-smoke job now checks out full history so the tag is available. Shallow packs skip the check, and the smoke job is the gate. The engine and both launchers are at 1.0.1. The record includes a probe that rejected a changed engine with an unchanged version.

### M6 — Severity: suggestion — Status: fixed

- Location: timewarp-templates/sync/ledger.cs:20

Opportunity in round 1: port accepted only a file changed by HEAD itself. Fixed: the evidence commit is the latest commit touching the file, and the working bytes must still equal HEAD. That commit goes in the ledger Note, and sync.md describes it. The fixture records a port after later commits landed on top and checks the recorded hash.

### M7 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/dev.cs:7

Opportunity in round 1: nothing shipped pointed to dev sync. Fixed: kanban/readme.md and the shipped tw-dev-cli skill point to `dev sync status` and sync.md, the Design region of dev.cs says why sync bypasses endpoint discovery, and a missing .sync folder gives a clear message before NuGet starts.

### M8 — Severity: bug — Status: open

- Location: timewarp-templates/sync/ledger.cs:24

Violation. `dev sync port` cannot record any port in a ledger where one row has a `|` inside its text. Cells splits on every `|` and ignores the `\|` escape, and line 34 then requires every row to have the header's cell count. Trigger (produced): Crunchit's real ledger, kanban/upstream/timewarp-architecture.md line 16, row 631, has a Note containing `#if (api || grpc)`. It splits into 7 cells against 5 columns, so port stops with `Review ambiguous ledger row.` for every task id. Targeted check, run to confirm this one bug: a read-only Python script applied the same split to the four org ledgers; Crunchit had 1 refused row of 106 and the others had none. Impact: selective ports are unusable in the app the task names as its representative case. The message names no row, and escaping the pipe as `\|` does not help. ganda's UpstreamLedgerParser reads the same row, because it finds cells by header index, tolerates extra cells and honors `\|`. The missing row parse also affects status and diff: program.cs (RunCore, the deferred loop) prints every line that contains the word deferred, so Crunchit's ported row 719 is listed as `deferred upstream 719`. Fix: use one row reader that honors `\|` and looks up cells by header index. Leave unrelated rows untouched and do not check their cell count; require an exact, unambiguous shape only for the row being replaced, and name the line when refusing. Use the same reader for the deferred report so it tests the Disposition cell. Bump the engine version only if 1.0.1 has been released by then. Recurrence: add to the sync-tests.py ledger an n/a row whose Note contains `#if (api || grpc)` and a ported row whose Note contains the word deferred. Expect port to succeed, both rows to stay byte-identical, and only real deferred rows to be reported.

## Reviewer notes

Reviewed the fix delta 1c96e3ba8 and the landing commit 7bd746ac8 against round 1, the original task and the implementer restatement. Read the full engine (program.cs, plan.cs, generation.cs, ledger.cs), the fixture, both launchers, sync.md, the template pack targets, the workflow change, and the skill and kanban guide edits. M1 to M7 are fixed, each with a fixture case, a pack check, or a documented and recorded probe. Checked the version guard's git commands from the template project folder: the nearest tag resolves and the relative paths work. Compared the ledger code with ganda's UpstreamLedgerParser and the four real org ledgers. That showed one new bug, M8: a pipe inside a row's text makes port refuse Crunchit's ledger, and the deferred report lists a ported row. This code came from the original change, not the fix pass. The recorded validation covers the fix delta. The restatement matches the task, so there is no misread.
