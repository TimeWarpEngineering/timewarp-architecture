# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2d7796c379e923762a46d58598fafd9a71e00350..7beef7b8252dc7ffc2538cbf1fbdfd622f3f7d1e
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 3 | 0 | 0 |
| suggestion | 4 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: timewarp-templates/sync/plan.cs:79

Violation. A protected change the maintainer has already adopted still blocks the upgrade. The Protected check at line 79 runs before the `already` checks at lines 92 and 96, so a protected file whose local bytes equal the target still prints `protected decision` and sets blocked. Trigger (produced): the target changes a protected file such as global.json; the maintainer ports it exactly, commits, and runs diff again. Impact: apply and verify stay unreachable until the path is added to .sync/keep. That entry means `retain the instance file`, so it silently skips the file's upstream changes in the next release. It also contradicts work.md Notes, which say a manual port OR a keep decision resolves it. Fix: treat a path as resolved before the Protected check when ours already equals next (for a delete, both absent; for a rename, source absent and destination equal to next). Recurrence: add a case to sync-tests.py that ports a protected file to the exact target bytes without a keep entry and expects `already`.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: timewarp-templates/sync/plan.cs:20

Violation. The protection patterns match ordinary source code, so much of a real upgrade is never merged. The content pattern `(password|secret|token|...)\s*["']?\s*[:=]` is case-insensitive and unanchored, so it matches `CancellationToken cancellationToken = default`, `Token:` named arguments and `tenantId` identifiers. The path group has no end anchor, so any path segment that only starts with data, deploy or infra also matches (for example data-protection/). Trigger (produced): the task's own beta.41 to beta.46 gap. Targeted check, run to size this one suspected bug: a read-only Python script applied both patterns to `git diff --name-status -M v2.0.0-beta.41 v2.0.0-beta.46` over the shipped source roots. About 253 of 919 changed files were protected (24 by path, 229 by content); the largest group was 73 files matching `token =`. From beta.55 to HEAD it was 50 of 158. Impact: each such file needs a manual port plus a .sync/keep entry, which defeats the required three-way merge. The fixture has no C# file, so the tests do not show it. Fix: anchor the path names to whole segments or the intended file names, and for source files match only literal sensitive values (a quoted non-empty literal assigned to a secret-like name, a private key block, a UserSecretsId value), not identifiers or default parameters. Keep the config, migration and data protections. Recurrence: add a .cs file with a CancellationToken default parameter to the fixture and expect a clean merge, beside one with a literal secret that stays protected.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: timewarp-templates/sync/ledger.cs:23

Violation. When the ledger file does not exist, `port` creates one without the `Baseline: task NNN / commit <sha>` line. Trigger (produced): the first `dev sync port` in an app with no kanban/upstream/timewarp-architecture.md, which is every newly generated app because the template does not pack one. Impact: the shipped kanban/readme.md requires that line, and ganda's UpstreamLedgerParser.ReadBaseline reports its absence as an error, so `ganda kanban upstream status` calls the new ledger invalid. The engine also never tells the user the fork boundary is missing. Fix: refuse with a message that says to create the ledger with its Baseline line first (see kanban/readme.md), or require the baseline task and commit as explicit input. Do not guess it. Also require the line in an existing ledger. Recurrence: a sync-tests.py case for port with no ledger and with a ledger that has no Baseline line. The current fixture ledger also has no Baseline line, so update it.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: timewarp-templates/sync/generation.cs:185

Opportunity. The engine accepts only releases whose template parameters are exactly api, grpc, web, postgres and yarp (SetEquals here, and the exact key count in Inputs at program.cs:105). Trigger: the first release that adds a flag. Task 729-001 in kanban/to-do plans a `tenancy` bool parameter. Impact: an app carrying this engine cannot sync to that release. The error is the generic Missing text, which points to rebaseline, and rebaseline rejects the extra key too. sync.md does not say how to get a newer engine. Fix: compare each release's parameters with the recorded inputs by name. For a parameter the baseline does not have, use the template's declared default and report it, or require an explicit value; record it in the new baseline. At minimum give a specific `this release needs a newer TimeWarp.Sync` message and document how to replace the bundled engine and launcher. Recurrence: give the fixture's target release one extra bool parameter.

### M5 — Severity: suggestion — Status: open

- Axis: general
- Location: timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj:91

Opportunity. Every template pack rebuilds the engine as TimeWarp.Sync 1.0.0, and nothing requires a version bump when timewarp-templates/sync changes. The Error at line 90 only checks that the two launchers name the same version. Trigger (produced by the next engine fix that ships without a bump): a machine that already ran the earlier 1.0.0 has it in the NuGet global packages folder, and `dotnet tool exec TimeWarp.Sync@1.0.0` can use that copy instead of the newer bundled one. Impact: the old engine runs silently, and two different packages share one id and version, which sync.md itself forbids for template releases. Fix: add a check that fails when the engine sources changed since the last release tag and <Version> in sync.csproj did not. Recurrence: that check, in `dev check-version` or the template pack.

### M6 — Severity: suggestion — Status: open

- Axis: general
- Location: timewarp-templates/sync/ledger.cs:19

Opportunity. `port` requires the evidence file to be changed by HEAD itself (`git diff-tree ... HEAD -- file`). Trigger (produced): the org's normal flow puts another commit on top. On this branch HEAD is `chore(kanban): land task 670` and the code is in the commit before it. After a pull request merge HEAD is a merge commit, for which plain diff-tree lists no files. Impact: a verified selective port is refused with `Need ... a reviewed file changed in HEAD`, and the maintainer must make an artificial commit to record it. Fix: take the evidence commit from `git log -1 --format=%H -- <file>`, or accept an explicit commit argument that is an ancestor of HEAD. Keep the check that the file at HEAD equals the reviewed bytes, and write that commit to the ledger Note. Update the sync.md Selective ports section. Recurrence: a fixture case with a kanban-only commit after the port commit.

### M7 — Severity: suggestion — Status: open

- Axis: general
- Location: tools/dev-cli/dev.cs:16

Opportunity. Nothing shipped leads a maintainer or agent to the upgrade command. `sync` is handled before the Nuru app is built, so it is not a registered endpoint and will not appear in `dev --help` or `dev --capabilities`, which agents are told to read. No file under skills/ and no line in kanban/readme.md mentions `dev sync` or sync.md. The Design region of dev.cs still describes only a thin Nuru wrapper and does not say why this command bypasses it. In this template repository, which has no .sync folder, `dev sync` fails with a NuGet source error. Fix: point to sync.md from the Upstream sync ledger section of kanban/readme.md and from the shipped dev CLI or deploy skill, record the bypass reason in the Design region, and either register a described sync route that forwards its arguments or state in the Design region why it stays unlisted. Print a clear message when .sync is absent.

## Reviewer summary

Round 1 review of task 670 (portable dev sync) at 7beef7b82. The engine's core is sound: isolated regeneration, in-memory three-way merge, preview hash, apply without staging, and verify before the baseline advances. Seven findings are open: three bugs and four suggestions.

Bugs:
- M1: a protected file that already matches the target still blocks the upgrade. The only way past it is a .sync/keep entry, which then hides that file's changes in later releases.
- M2: the content rule for protected files matches ordinary C# such as `CancellationToken token = default`. On the template sources between the real beta.41 and beta.46 tags, it flags about 253 of 919 changed files (about 27%), so a large share of a real upgrade cannot merge automatically.
- M3: the ledger that `port` creates has no Baseline line, and ganda's ledger parser reports that as an error.

Suggestions:
- M4: the engine rejects any release that adds a template flag, and the planned tenancy flag would be the first.
- M5: nothing forces an engine version bump when the engine changes, so a cached 1.0.0 can keep running.
- M6: `port` only accepts a file changed in HEAD itself. Kanban landing commits and merge commits break that.
- M7: nothing that ships points to dev sync or sync.md.

I ran no gates. Build, smoke matrix, fixture and audit results are the implementer's recorded ones, and that record covers the change. My one targeted check was a read-only script that applied the two protection patterns to git tag diffs, to size M2. It ran on template source paths, not generated output, so the counts are approximate. M1 and M3 to M6 come from reading the code, not from reproducing them.

The implementer's goal restatement matches the task, so I recorded no misread. I added a short review note to work.md under Results and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6, M7
