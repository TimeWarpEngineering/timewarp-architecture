# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 983c6c4245aef10c035c67227a4dc30957fea2c2..a61a557cccbfaf506a7a2086cfa0f3b473a94e17
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: Directory.Packages.props:35

Violation. The recorded validation does not cover the Nuru pins this branch ships. Trigger (produced): commit 98d3c834a moves TimeWarp.Nuru and TimeWarp.Nuru.DevCli from 4.0.0-beta.28 to 4.0.0-beta.30, but work.md Results says only that the 24 requested pins, the version and the DevTools group changed. The recorded template-smoke ran before that edit: artifacts/template-smoke/work/SmokeDefault/Directory.Packages.props (13:49) still pins both at beta.28, while the root file was last written at 13:55 and the beta.30 packages reached the NuGet cache at 13:55. bin/dev was rebuilt at 13:57, so this repo's own dev CLI has been rebuilt since the edit, but the generated app's has not. Impact: the Results claim that the smoke passed 'including the generated dev CLI build' is not evidence for the beta.30 pins every generated app receives, and the PR record hides a dependency change. Fix: keep the beta.30 pins, rerun ./bin/dev template-smoke on the final tree, and update Results to name the Nuru and Nuru.DevCli bump, its source (audit --fix, if that is what wrote it) and the new smoke result. If anything changes again after the smoke, rerun it. Recurrence: run audit --fix before the build and smoke gates, or have the walk compare the smoked tree with the committed tree.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: Directory.Packages.props:231

Opportunity. The comment above the Scalar pin is stale. Trigger (produced): this change moves Scalar.AspNetCore to 3.6.0, but the comment still opens with 'Scalar.AspNetCore 3.5.2 (task 632; ...)' and says the API calls are 'unchanged through 3.5.2'. Earlier bumps, such as task 632, updated this comment with the pin. Impact: the note no longer describes the pinned version, and this file ships in generated apps. Fix: update it to 3.6.0 (task 660) after confirming the listed members are unchanged, or delete the version history and keep only the constraint that still matters. Recurrence: leaving version numbers out of the comment removes the duplicated fact.

## Reviewer summary

I reviewed commit a61a557cc against task 660. All 24 requested pins and the 2.0.0-beta.46 version match the spec. The CodeStyle and CSharp pins stay at the 5.12.0 ceiling. The restored graphs of the five projects I read show Roslyn Workspaces, CSharp and Common together at 5.13.0. The two DevTools-related graphs carry Muundo beta.12, and dev-tools-host has DevTools beta.9. None of the five has a restore warning.

Two findings are open:
- M1 (bug): the branch also moves TimeWarp.Nuru and TimeWarp.Nuru.DevCli from beta.28 to beta.30. The Results do not mention it, and the recorded template-smoke ran before that change. The smoked app still pins beta.28, so the recorded smoke does not cover the dev CLI pins that ship. The Nuru bump itself is not in dispute: the timing and repo history suggest it came from `ganda repo audit --fix`, but I did not find a log that proves it.
- M2 (nit): the Scalar comment still describes 3.5.2 while the pin is 3.6.0.

I ran no build, test, smoke or audit. My evidence is the diff, the restored asset files, package nuspecs, file timestamps and the existing smoke output. The implementer did not run the full test suite; its walk prompt leaves that to CI, so runtime coverage of the State, Markdig, Scalar and OpenTelemetry bumps rests on CI.

The recorded check-version run reports beta.44 as the latest on the feed, so releasing beta.46 skips beta.45. The task asks for beta.46, so this is not a finding. I found no misread between the restatement and the task, and I edited no files.

## Reviewer detail

fix pass needed for open findings M1, M2
