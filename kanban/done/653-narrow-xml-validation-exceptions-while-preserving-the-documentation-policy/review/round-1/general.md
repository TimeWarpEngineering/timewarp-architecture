# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: ec2d533071c0acef764e1ecb2b6a273c2fbc0252..349bf54e7161a749fee4d699ab55b3a5d8e81900
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings

No findings on this axis.

## Reviewer notes

Scope: implementation commit f6af3ca55 plus the kitchen commit 349bf54e7. The branch diff against master also carries earlier tasks' commits, which I did not review again.

Suppressions: all seventeen ids are gone from the root NoWarn, along with their analyzer-exception lines and audit baseline entries. A search outside the kanban folder found no other live suppression of them. CS1591 is still added in Directory.Build.targets, and GenerateDocumentationFile stays on, so IDE0005 still runs during build. No check was silenced or weakened.

Generated and maintained XML: the ActionRosterEntry param tags now match its six constructor parameters in name and order. The other emitters' paramref and cref uses that I read point at parameters or members that exist on the emitted member. The notes' claim that no typeparam tags exist in C# sources agrees with my search.

OpenAPI: the settings that keep .xml files away from hosts are unchanged, and the new test checks them.

Tests: the probe covers the card's SDK experiment, including a control that CS1591 appears when it is not suppressed. It loads the code-style analyzer from the NuGet folder at the compiler version, and both packages are pinned to 5.12.0. Its valid-metadata sample is hand-written, not generator output. Real generator output is checked by the build, where warnings are errors.

Record: the restatement matches the task, and task.md changed only in its checkboxes. Results and How to validate cover the build, targeted tests, default template smoke, and audit. Conclusion: no findings.
