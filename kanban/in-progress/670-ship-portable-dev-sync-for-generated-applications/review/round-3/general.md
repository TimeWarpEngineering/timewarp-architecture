# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 7bd746ac8642b5245bbe860af91461bd3351a43e..efb342ce232181b70dcfce48f2a21ad40b7ee7cc
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: timewarp-templates/sync/plan.cs:88

Violation in round 1: a protected file that already matched the target still blocked the upgrade. Fixed in round 2: the `already` check runs before the Protected check and covers equal bytes, absent deletes and completed renames. The round 3 delta does not touch this code.

### M2 — Severity: bug — Status: fixed

- Location: timewarp-templates/sync/plan.cs:20

Violation in round 1: the protection patterns matched ordinary C#. Fixed in round 2: path names are anchored to whole segments, and source files match only quoted literals, private key blocks and UserSecretsId values. The round 3 delta does not touch this code.

### M3 — Severity: bug — Status: fixed

- Location: timewarp-templates/sync/ledger.cs:50

Violation in round 1: port created a ledger without a Baseline line. Fixed in round 2: port refuses unless exactly one Baseline line is present. The round 3 rewrite keeps that check. A missing ledger now reads as empty text and is refused by the same check. The Baseline lines in the three TimeWarpEngineering ledgers still match in this round's check.

### M4 — Severity: suggestion — Status: fixed

- Location: timewarp-templates/sync/generation.cs:40

Opportunity in round 1: a release with a new template flag failed with a misleading message. Fixed in round 2 with a specific `needs a newer TimeWarp.Sync` message and an Upgrade the sync engine section in sync.md. The round 3 delta does not touch this code.

### M5 — Severity: suggestion — Status: fixed

- Location: timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj:82

Opportunity in round 1: nothing forced an engine version bump. Fixed in round 2: CheckSyncVersion fails the template pack when the engine changed since the nearest release tag and its version did not. The round 3 fix changes the engine and keeps 1.0.1. That is correct, because no release tag contains the engine commit 2ab4fe3d0.

### M6 — Severity: suggestion — Status: fixed

- Location: timewarp-templates/sync/ledger.cs:52

Opportunity in round 1: port accepted only a file changed by HEAD itself. Fixed in round 2: the evidence is the latest commit touching the file, and the working bytes must equal HEAD. The round 3 rewrite keeps this unchanged.

### M7 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/dev.cs:7

Opportunity in round 1: nothing shipped pointed to dev sync. Fixed in round 2: kanban/readme.md and the tw-dev-cli skill point to it, the Design region of dev.cs explains the bypass, and a missing .sync folder gives a clear message. The round 3 delta does not touch this code.

### M8 — Severity: bug — Status: fixed

- Location: timewarp-templates/sync/ledger.cs:20

Violation in round 2: port refused every task when any ledger row had a `|` in its text, and status and diff listed any line containing the word deferred. Fixed: port, status and diff share ReadTable, which honors `\|` and looks up cells by header index. Only the target row must match the header's cell count, and a refusal names its line. Deferred rows are chosen by the Disposition cell. Targeted check, run to confirm this one bug: a read-only Python script applied the new logic to the four org ledgers. Crunchit's 106 rows all get an id, its row 631 no longer blocks other rows, and exactly its 15 deferred rows are reported, without ported row 719. The fixture covers an unescaped pipe in an unrelated row, an escaped pipe in the target title, a ported row that mentions deferred, a malformed target refused on line 7 without a write, and byte-identical unrelated rows.

## Reviewer notes

Reviewed the delta since round 2 (7bd746ac8..efb342ce2): the shared ledger reader and port rewrite in timewarp-templates/sync/ledger.cs, the deferred report in program.cs, the new fixture cases in sync-tests.py, and the work.md record. I traced the edge cases: header missing or on the last line, rows with too few or too many cells, an escaped pipe at the end of a row, CRLF rows, a file with no final newline, inserting a new row against replacing a deferred one, and duplicate or already decided ids. Each either works or is refused before any write. Unrelated rows are no longer re-rendered. I applied the reader's logic to the four org ledgers, and all of them read correctly, including Crunchit's row 631. The new fixture assertions add coverage and weaken none of the existing checks. The recorded build, pack, fixture and audit results cover the change, and sync.md still describes the behavior accurately. M8 is fixed, M1 to M7 remain fixed, and there are no new findings.
