# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 34f4b35a33178e6b5b48a34c4780a72d544afcab..ea9247c94785d92c7c20f98540384550f1ac3813
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 4 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/analyzer-exception-inventory.cs:485

Violation. The shipped check failed `dev build` in a generated app as soon as that app had one numbered kanban task. Fixed: ReviewTreeAsync reads the kanban ids, and Validate requires the task folder, only when the templateRepository constant is defined. Generation strips that region, so a generated app checks only the id shape. Recurrence is covered by AppKanban_Should_AcceptATemplateTaskId, TemplateKanban_Should_RejectAnUnknownTaskId, and the template-smoke step that adds kanban/to-do/001-first-app-task before the generated `dev build`.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/analyzer-exception-inventory.cs:192

Violation. The check failed `dev build` in apps generated with a feature flag off. Fixed: a baseline pair is an obligation only when its file is in the scanned tree, and a glob owner is checked for staleness only in the template repository. Exact owners still go stale in an app. Recurrence is covered by GlobOwner_Should_NotBeStaleOutsideTheTemplateRepository, ExactOwner_Should_StayStaleInAGeneratedApp and BaselineAbsentFile_Should_NotBeAnObligation. The recorded matrix log shows the generated `dev build` passing in all eight variants, including SmokeNoPostgres and SmokeNoWeb.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/analyzer-exception-inventory.comments.cs:17

Violation. The parser missed real suppressions after a glob containing slash-star, because block comments were blanked in every file type. Fixed: block comments apply only to C# and Razor, XML comments only to XML files and Razor, hash comments only to .editorconfig, and C# strings are skipped. Targeted command, run to confirm this fix: `./bin/dev check-analyzer-exceptions` in scratch copies of HEAD. With CA9999 added at the end of .editorconfig it printed `unclassified .editorconfig CA9999`, exit 1. With CA9999 added at the end of feature-membership.targets it printed the matching unclassified line, exit 1. The unmodified copy passed. Recurrence is covered by the PropsGlob, EditorConfigSectionGlob, StringGlob and BlockComment tests.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/650-classify-the-analyzer-exceptions-that-architecture-ships/work.md:30

Violation. Checklist items 1 and 4 were ticked without the released-package comparison or generated output. Fixed: Results now records the comparison with the beta.44 tag, package and dev-tools import, and the passing template-smoke matrix. Spot checks agree: the tag peels to f6fc36a3f, the suppression baseline is identical at the tag and HEAD with sha256 starting 33f82ad89561, and the dev-tools import at 33977d0 has no root NoWarn element. The smoke log shows all eight variants passing. The nupkg itself was not re-read in this round.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: msbuild/analyzer-exception-inventory.txt:9

Opportunity. The runfile IDE0211 record cited task 655, which covers only the dev CLI. Fixed: the record now cites task 657, whose description covers the remaining broad production, test and CLI allowances. The two dev CLI records stay on 655.

## Reviewer summary

Round 2 review of task 650 at ea9247c94, covering the fix commit 89d383d52. All five round 1 findings are fixed, there are no new findings, and the disposition is clean.

- M1: the task-folder check now runs only in the template repository. A generated app checks only the shape of the task id.
- M2: in a generated app, a glob owner is no longer reported stale, and a baseline entry counts only when its file was scanned.
- M3: comment blanking follows the file type and skips C# strings.
- M4: the beta.44 comparison and the template-smoke matrix are now recorded.
- M5: the runfile IDE0211 record points at task 657.

I did not run the full build, tests, audit or template-smoke. I relied on the recorded results and read the smoke log: all eight variants added a numbered task before the generated `dev build`, which then passed.

I ran one targeted command, the already built `./bin/dev check-analyzer-exceptions`, on scratch copies of HEAD to confirm the M3 fix. The unmodified copy passed with 762 obligations and 158 rules. A new CA9999 suppression at the end of .editorconfig, and another at the end of feature-membership.targets, each failed as unclassified with exit 1. Round 1's .editorconfig case had passed unnoticed. The scratch copies are removed.

The goal restatement still matches the task, so I recorded no misread. I added the round 2 disposition to work.md, unstaged, and changed no product files. PR CI still smokes only the default variant, so later flag-off regressions would show up in the nightly matrix.
