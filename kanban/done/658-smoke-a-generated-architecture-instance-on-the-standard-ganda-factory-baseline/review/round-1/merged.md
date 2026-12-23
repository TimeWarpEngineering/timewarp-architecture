# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2f3237fc30ca84461bb2c230fcfa9c773817359f..bb5125f2425eb3f15a05b64db0534e3956d2bba0
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 3 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/658-smoke-a-generated-architecture-instance-on-the-standard-ganda-factory-baseline/work.md:32

Violation of the recorded-proof contract, rated suggestion because both legs are recorded as passing. No recorded run shows the committed entry point passing end to end. Trigger (produced): Results says the script first failed, was edited, and then only 'the factory leg' was rerun, so 'Both legs passed separately'. releasing.md says 'Only `Factory import smoke passed` marks success', and Results never reports that line from a run of the script as committed. Impact: the checklist item for a reproducible local proof entry point rests on two partial runs of a script that changed between them. Fix: after the other findings are settled, run the documented command once, unmodified, from the repo root. Record in Results the commit, the exit code and the final `Factory import smoke passed` line. Recurrence: record the single documented command, not its parts, under How to validate.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/developer/guides/factory-smoke.sh:66

Opportunity. The smoke shows the template and the Ganda factory baseline still disagree, and nothing tracks the fix. Trigger (produced): any factory repo importing the template. template.json excludes verify-samples-command.cs, and tools/dev-cli/Directory.Build.props removes check-version on purpose ('a generated app publishes no packages, so its CLI compiles without them'). The script and guide say Ganda requires both commands. The script passes by copying one command from the Architecture checkout and using sed to delete the Compile Remove for the other, which reverses that stated design. The steps are written only in documentation/, which is not packed, so an app author never sees them. I found no open task for this in this repo's to-do column or in timewarp-ganda's to-do and in-progress columns. Impact: the next factory app hits the same failure and needs the same hand edits. Fix: keep the workaround here, file a follow-up task with `ganda kanban create` that decides the owner, and name its id in Results and in the releasing.md section. The options are that the template ships both commands and samples/, or that the Ganda check stops requiring them for apps that publish no packages. Recurrence: once that lands, delete the copy and sed steps so this smoke fails if the mismatch returns.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/developer/guides/factory-smoke.sh:1

Opportunity. This is the only tracked .sh file in the repo, and skills/tw-runfiles/SKILL.md says to use runfiles instead of 'Bash scripts for automation'. Impact: 93 lines of smoke logic sit outside the dev CLI, so they get no compiler or analyzer coverage. They also hard-code the template-smoke layout (artifacts/template-smoke/cli-home, work/SmokeDefault), which TemplateSmokeRunner already owns, so a rename there breaks the script with no build error. Fix: move the factory leg into the dev CLI beside tools/dev-cli/services/template-smoke/ (for example a `--factory` option on `dev template-smoke`), reusing the runner's paths. That folder and template-smoke-command.cs are already excluded from the template. If Bash is kept on purpose, state the reason in the script header and in Results, and the next round can mark this wontfix. Recurrence: sharing the runner's path values makes a layout change a compile-time concern.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: documentation/developer/guides/releasing.md:36

Opportunity. Two small record and formatting gaps. (1) The first paragraph of 'Local factory import smoke' is wrapped unevenly: 'NuGet access. The first' breaks early, and the line starting 'with the same validated local platform pins' runs past 100 characters while the rest of the page wraps near 80. Fix: rewrap the paragraph. (2) source/Directory.Build.props:24 moves <Version> from 2.0.0-beta.46 to 2.0.0-beta.47, but Results does not mention it. The bump itself is fine. Fix: add one line to Results stating the bump and what prompted it.

## Reviewer summary

I reviewed bb5125f24 against task 658 and the implementer restatement, which matches the task, so there is no misread to record.

The change adds documentation/developer/guides/factory-smoke.sh and a section in releasing.md. It also bumps the version to 2.0.0-beta.47. I read the script against the template-smoke services, template.json, the dev CLI props and the suppression baseline, and I found no logic bug in it. The hive path, isolated NuGet cache, baseline filter, overlay reproduction and board/Git config comparison all fit the code they rely on.

Four findings are open:
- M1: no recorded run shows the committed script passing from start to finish. Results says the two legs passed separately and never reports the success line the guide requires.
- M2: the import passes only after two hand edits to the generated CLI. No follow-up task owns that mismatch between the template and Ganda, so the next factory app will hit it again.
- M3: the script is Bash, but the shipped tw-runfiles skill says to use runfiles instead.
- M4: two small record and formatting fixes.

I ran no build, test or audit gate. My checks were read-only, plus `bash -n` on the script, which passed. A fix pass is needed.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
