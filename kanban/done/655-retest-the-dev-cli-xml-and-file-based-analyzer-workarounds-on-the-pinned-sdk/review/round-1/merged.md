# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 58314f90efb306408ad82b1d7da56d6fd7b8ed98..785bb5eec13d60b4025bbfb6417d0927f787b19a
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: tools/dev-cli/Directory.Build.props:12

Opportunity. The comment gives the wrong reason for IDE0211 being quiet, and it ships to every generated app. It says the ordinary compile evaluates EnforceCodeStyleInBuild false, 'so it does not load the SDK style analyzer', which reads as if no style analyzer runs. Trigger (produced): the dev CLI's own runfile csc.rsp passes /analyzer: for Microsoft.CodeAnalysis.CSharp.CodeStyle.dll from the microsoft.codeanalysis.csharp.codestyle 5.12.0 package. That package sets EnforceCodeStyleInBuild false only to avoid loading the SDK's duplicate copy. The same IDE rules run in every ordinary compile, which is also why IDE0005 is really checked. IDE0211 is quiet only because nothing enables it: .editorconfig does not name it, and the package targets add analysislevelstyle_all.globalconfig (IDE0211 = warning) only when AnalysisLevelStyle or AnalysisModeStyle is set, or when the effective analysis level is 12.0 or higher. Impact: a maintainer would conclude style rules are off for this CLI, and the real recheck condition is missing. With AnalysisLevel latest-all, a move to analysis level 12 turns IDE0211 on and fails the build on top-level dev.cs. Fix: replace the retest narrative (lines 7 to 16) with a few lines. Say that dev.cs stays top-level; that the root props and targets keep dev.xml in obj, so publish does not look for it; and that IDE0211 is off because no config enables it at analysis level 11, with a recheck when the level reaches 12. Correct the same causal sentence in the first paragraph of Results in work.md, and keep the experiment details there. Recurrence: none needed, because dev build compiles dev.cs with warnings as errors and will report IDE0211 if it becomes enabled.

## Reviewer summary

Round 1 review of task 655 at 785bb5eec. The code change is correct, but one finding (M1, suggestion) is open, so this round asks for a fix pass on a comment.

What the change does: tools/dev-cli/Directory.Build.props no longer sets GenerateDocumentationFile=false and no longer lists IDE0005 or IDE0211 in NoWarn. The matching suppression-baseline entries are removed.

What I confirmed by reading:
- dev.xml: root Directory.Build.props sets PublishDocumentationFiles=false, and Directory.Build.targets sets CopyDocumentationFileToOutputDirectory=false for non-packable projects. The SDK 11.0.101 publish targets need both settings the other way before they look for bin/release/dev.xml. The MSB3030 failure from task 364 therefore cannot occur with these settings. In the runfile folder, dev.xml exists only under obj.
- IDE0005: still enforced. .editorconfig sets it to warning, the file is generated, and the compile loads the CodeStyle package analyzer.
- IDE0211: not enabled by any config at analysis level 11, so dropping it is safe.

M1 is about the explanation of IDE0211. The comment and Results say it stays quiet because the style analyzer is not loaded. The analyzer is loaded, from the NuGet package. The rule is quiet only because nothing enables it, and the package targets will enable it at analysis level 12.

Gates: I did not run any. I read the recorded logs. They show dev build passing with 0 errors and 0 warnings, the inventory test class passing, the audit at 46 passed, and both self-installs succeeding. For template smoke I read only the log's last lines, which are cache cleanup, so its success line is taken from Results. The goal restatement matches the task, so there is no misread to record.

Possible follow-up, not a finding: tools/agent-identity-cli/Directory.Build.props still suppresses IDE0211 with the old false-positive reason. It inherits the same root settings, so that exception is probably obsolete too. It is outside this task, and a search of the task 657 card found no mention of it.

## Reviewer detail

fix pass needed for open findings M1
