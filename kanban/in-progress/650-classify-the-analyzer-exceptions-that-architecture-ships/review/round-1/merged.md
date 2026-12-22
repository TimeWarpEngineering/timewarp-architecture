# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e30a3ce7c93f43a1a0e9ef2ae4a040646cb9330d..34f4b35a33178e6b5b48a34c4780a72d544afcab
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 4 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tools/dev-cli/services/analyzer-exception-inventory.cs:470

Violation. The shipped check breaks `dev build` in a generated app as soon as that app has one numbered kanban task. Trigger (produced): the template ships the kanban board skeleton, and the org's own beta.44 app, timewarp-dev-tools-app (worktree task-001-bootstrap-the-branded-time-warp-dev-tools-shell), already has kanban tasks 001 and 002. ReadKnownTaskIds then returns a non-empty set without 651 to 657, so every cleanup-debt and toolchain-workaround record fails with `has no kanban directory`, is dropped as unusable, and its suppressions are reported as unclassified too. Targeted command, run to confirm this bug: `./bin/dev check-analyzer-exceptions` in a scratch copy of HEAD whose kanban holds only to-do/001-first-app-task. It printed `Analyzer exception inventory failed (510)`. Impact: a generated app cannot build after its first task. If the app's own ids ever reach 651 to 657, the check would match unrelated tasks. Fix: run the task-folder check only in the template repository (the existing `templateRepository` constant or region), and in a generated app validate only the shape of the id. Recurrence: an Evaluate or ReviewTree test with an app kanban that holds an unrelated id, and a template-smoke step that adds a numbered task before the generated `dev build`.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: tools/dev-cli/services/analyzer-exception-inventory.cs:182

Violation. The check fails `dev build` in apps generated with a feature flag off. Trigger (produced): the SmokeNoPostgres and SmokeNoWeb shapes in template-smoke-matrix.cs. (a) Stale: a record with a broad glob is stale when any scanned file matches the glob and none suppresses the id. With postgres off, template.json excludes every CA2100 site, but `tests/**` still matches other files. (b) Unclassified: the shipped suppression-baseline.json still lists files that generation dropped. Evaluate adds those pairs as obligations at line 133 without checking that the file exists, while the csproj that held the record is gone. Targeted command, run to confirm this bug: `./bin/dev check-analyzer-exceptions` in scratch copies of HEAD without the flag's excluded files. The copies approximate generation; `dotnet new` was not run. Postgres off: `stale msbuild/analyzer-exception-inventory.txt:34 CA2100 owner tests/**`, exit 1. Web off: 14 problems, 9 stale (IDE0005, CA2000, BL0013, BL0016, BL0006, CA2100, CA1056, CA1054, CA1055) and 5 unclassified (web-server.csproj CA1515, and web-spa.csproj CA1515, CA1848, CA1873 and CA2254). Impact: these apps do not build. PR CI smokes only the default variant, so the nightly matrix would find it after merge. Fix: count a baseline pair only when its file is in the scanned tree, and apply the stale rule to glob owners only in the template repository, or narrow each glob to paths that disappear with the flag. Then run `./bin/dev template-smoke --matrix` and record the result. Recurrence: Evaluate tests for a baseline entry whose file is absent and for a flag-off tree.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: tools/dev-cli/services/analyzer-exception-inventory.directives.cs:292

Violation. The parser misses real suppressions because Visible blanks `/*` to `*/` in every file type, and to end of file when there is no `*/`. Trigger (produced): `.editorconfig:452` is `[source/container-apps/web/platform/postgres/migrations/**.cs]`. Its `/**` opens a comment that never closes, so lines 452 to 484 are invisible, including nine existing `severity = none` keys. Those pass today only because the suppression baseline also lists them. `source/container-apps/web/msbuild/feature-membership.targets` is blanked from line 38 to its end the same way, because of a path glob. Targeted command, run to confirm this bug: `./bin/dev check-analyzer-exceptions` in a scratch copy of HEAD with a new section and `dotnet_diagnostic.CA9999.severity = none` appended to .editorconfig. It printed `Analyzer exception inventory passed (762 obligations, ...)`, exit 0. Impact: the check misses the unclassified carryover it was added to catch, and the Results line saying a new id with no record fails the build is false for this file. Fix: choose comment syntax by file type: `/* */` only for .cs and .razor, `<!-- -->` only for XML files and .razor, `#` only for .editorconfig. In C#, do not open a comment inside a string literal such as a glob. Recurrence: Evaluate tests with a NoWarn after an `**/*.cs` glob in a props file and a severity key after a `/**` section in .editorconfig, both with no baseline.

### M4 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/650-classify-the-analyzer-exceptions-that-architecture-ships/work.md:25

Violation. Checklist items 1 and 4 are ticked, but the work they name was not done. Item 1 requires comparing the released beta.44 package and real generated output with the current template; item 4 requires verifying the inventory against generated output. Results says the 2.0.0-beta.44 package is not in the local NuGet cache, that this walk did not run `dotnet new`, and that template-smoke was not run. It infers that a generated app keeps the same suppressions and records. Trigger: reading the ticked spec beside Results. Impact: the inference hid M1 and M2, which real generated output with its own kanban or with flags off would have shown. Fix: generate the default app and the flag-off variants (`./bin/dev template-smoke --matrix`), run `check-analyzer-exceptions` in the output, and record suppression counts by path and scope against the released beta.44 content. The timewarp-dev-tools-app commit 33977d0, `import TimeWarp Architecture beta.44 with all five services`, is real beta.44 output already on this machine. If the package itself cannot be obtained, untick that item and say so. Recurrence: template-smoke already runs the generated `dev build`; its recorded matrix result is the evidence.

### M5 — Severity: suggestion — Status: open

- Axis: general
- Location: msbuild/analyzer-exception-inventory.txt:9

Opportunity. The runfile IDE0211 record for `**/*-tests.cs` cites task 655, but that task covers only the dev CLI: its description and checklist name the CLI's top-level entry point and tell the implementer to remove obsolete CLI-only rules. Trigger: task 655 finishes as written. Impact: the IDE0211 entry in the co-located runfile preambles is never rechecked, although the task requires an actionable tracking task for each temporary rule. Fix: point this record at 657, which owns the remaining broad exceptions, or have 655's checklist name the co-located runfile preamble. Recurrence: none by code, since the check can confirm that a task exists but not that its scope covers the record.

## Reviewer summary

Round 1 review of task 650 at 34f4b35a3. It needs a fix pass: five findings are open, four bugs and one suggestion.

The inventory passes in this repository, but the new check runs inside `dev build` in every generated app, and it breaks there.
- M1: once an app has one numbered kanban task of its own, every record that cites a template task id fails. The existing beta.44 app, timewarp-dev-tools-app, already has two such tasks.
- M2: apps generated with postgres off or web off fail on stale records. With web off they also fail on unclassified baseline entries.
- M3: the parser treats the `/**` in an .editorconfig section glob as a comment opener. Any new suppression added after line 452 passes unnoticed.
- M4: the checklist ticks the comparison with the released package and real generated output, but Results says neither was obtained.
- M5: the runfile IDE0211 record cites task 655, which covers only the dev CLI.

I did not run the full build, tests, audit or template-smoke. I ran the already built `./bin/dev check-analyzer-exceptions` against scratch copies of HEAD under /tmp, one per suspected bug, plus a web-off copy for M2. The copies approximated generated apps by leaving out files; I did not run `dotnet new`. The scratch copies are removed.

The implementer's recorded gates cover this repository only. template-smoke was not run. PR CI smokes only the default variant, so M2 would first show up in the nightly matrix. The goal restatement matches the task, so I recorded no misread. I added a Review disposition note to work.md, unstaged. No product files were changed.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5
