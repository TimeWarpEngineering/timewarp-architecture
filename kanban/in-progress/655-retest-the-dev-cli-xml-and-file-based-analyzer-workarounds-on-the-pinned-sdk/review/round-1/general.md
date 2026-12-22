# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 58314f90efb306408ad82b1d7da56d6fd7b8ed98..785bb5eec13d60b4025bbfb6417d0927f787b19a
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: tools/dev-cli/Directory.Build.props:12

Opportunity. The comment gives the wrong reason for IDE0211 being quiet, and it ships to every generated app. It says the ordinary compile evaluates EnforceCodeStyleInBuild false, 'so it does not load the SDK style analyzer', which reads as if no style analyzer runs. Trigger (produced): the dev CLI's own runfile csc.rsp passes /analyzer: for Microsoft.CodeAnalysis.CSharp.CodeStyle.dll from the microsoft.codeanalysis.csharp.codestyle 5.12.0 package. That package sets EnforceCodeStyleInBuild false only to avoid loading the SDK's duplicate copy. The same IDE rules run in every ordinary compile, which is also why IDE0005 is really checked. IDE0211 is quiet only because nothing enables it: .editorconfig does not name it, and the package targets add analysislevelstyle_all.globalconfig (IDE0211 = warning) only when AnalysisLevelStyle or AnalysisModeStyle is set, or when the effective analysis level is 12.0 or higher. Impact: a maintainer would conclude style rules are off for this CLI, and the real recheck condition is missing. With AnalysisLevel latest-all, a move to analysis level 12 turns IDE0211 on and fails the build on top-level dev.cs. Fix: replace the retest narrative (lines 7 to 16) with a few lines. Say that dev.cs stays top-level; that the root props and targets keep dev.xml in obj, so publish does not look for it; and that IDE0211 is off because no config enables it at analysis level 11, with a recheck when the level reaches 12. Correct the same causal sentence in the first paragraph of Results in work.md, and keep the experiment details there. Recurrence: none needed, because dev build compiles dev.cs with warnings as errors and will report IDE0211 if it becomes enabled.

## Reviewer notes

Reviewed implementation commit 22115baef (tools/dev-cli/Directory.Build.props, the suppression baseline, and the task kitchen) against the task and the goal restatement, which match. Traced the documentation-file path through root Directory.Build.props, Directory.Build.targets and the SDK 11.0.101 publish targets: removing GenerateDocumentationFile=false is safe because PublishDocumentationFiles is false and the copy to the output directory is off for non-packable projects. Checked the runfile folder: dev.xml is under obj only, and the recorded nowarn list omits IDE0005 and IDE0211. Checked which analyzers the ordinary compile loads: the CodeStyle NuGet package is loaded, so IDE0005 is really enforced, and IDE0211 is quiet only because no config enables it below analysis level 12. The comment and Results give a different reason, which is M1. Removing the two baseline entries follows the removed rules and does not weaken a check. App-wide IDE0005 and CS1591 policy is unchanged. Recorded gates cover the change: dev build, the inventory test class, audit, self-install in this repository and in the generated app, and default template smoke. No gates were run in this review.
