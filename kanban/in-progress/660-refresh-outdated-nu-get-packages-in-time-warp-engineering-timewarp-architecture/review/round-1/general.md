# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 983c6c4245aef10c035c67227a4dc30957fea2c2..a61a557cccbfaf506a7a2086cfa0f3b473a94e17
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: Directory.Packages.props:35

Violation. The recorded validation does not cover the Nuru pins this branch ships. Trigger (produced): commit 98d3c834a moves TimeWarp.Nuru and TimeWarp.Nuru.DevCli from 4.0.0-beta.28 to 4.0.0-beta.30, but work.md Results says only that the 24 requested pins, the version and the DevTools group changed. The recorded template-smoke ran before that edit: artifacts/template-smoke/work/SmokeDefault/Directory.Packages.props (13:49) still pins both at beta.28, while the root file was last written at 13:55 and the beta.30 packages reached the NuGet cache at 13:55. bin/dev was rebuilt at 13:57, so this repo's own dev CLI has been rebuilt since the edit, but the generated app's has not. Impact: the Results claim that the smoke passed 'including the generated dev CLI build' is not evidence for the beta.30 pins every generated app receives, and the PR record hides a dependency change. Fix: keep the beta.30 pins, rerun ./bin/dev template-smoke on the final tree, and update Results to name the Nuru and Nuru.DevCli bump, its source (audit --fix, if that is what wrote it) and the new smoke result. If anything changes again after the smoke, rerun it. Recurrence: run audit --fix before the build and smoke gates, or have the walk compare the smoked tree with the committed tree.

### M2 — Severity: nit — Status: open

- Location: Directory.Packages.props:231

Opportunity. The comment above the Scalar pin is stale. Trigger (produced): this change moves Scalar.AspNetCore to 3.6.0, but the comment still opens with 'Scalar.AspNetCore 3.5.2 (task 632; ...)' and says the API calls are 'unchanged through 3.5.2'. Earlier bumps, such as task 632, updated this comment with the pin. Impact: the note no longer describes the pinned version, and this file ships in generated apps. Fix: update it to 3.6.0 (task 660) after confirming the listed members are unchanged, or delete the version history and keep only the constraint that still matters. Recurrence: leaving version numbers out of the comment removes the duplicated fact.

## Reviewer notes

I compared the task, the implementer restatement, the full product diff and the recorded Results. The restatement matches the task; it drops only the per-package consumer annotations. All 24 requested pins have the requested versions, the source version is 2.0.0-beta.46, and CodeStyle and CSharp stay at the 5.12.0 SDK ceiling.

I read the restored project.assets.json for architecture-conformance-tests, both analyzer test projects, web-server and dev-tools-host. Each resolves Roslyn Common, CSharp and the Workspaces packages at 5.13.0 with no restore log entries, so the exact-version dependencies are satisfied and the rewritten Roslyn comment is accurate. The Muundo.DevTools beta.12 nuspec requires TimeWarp.DevTools.Diagrams beta.9, which justifies the extra DevTools group bump.

The gap is in the validation record. The Nuru beta.30 bump is unrecorded and landed after the recorded template-smoke, whose generated app still pins beta.28 (M1). The Scalar pin comment is also stale (M2). I ran no gates and no targeted build or test command.
