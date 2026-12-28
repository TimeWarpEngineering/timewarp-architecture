# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: bdd85b76b647a9f3ac8576871a38e8d77774302e..689c0260caa9225ecab575e7aef065734b892e71
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-spa-playwright-tests/screenshot-path-guard-tests.cs:52

Violation. The dev CLI tests built their kanban strings from a shared prefix so the screenshot path guard no longer matched them, which hid the guard's false positive. Fixed: the plain literals are restored (tests/tools has no diff from the merge base), workflow-path-fixture.cs and its global using are deleted, and the guard exempts the four classifier test files by exact relative path with the reason in its Design region. The kanban strings in those files are only classifier inputs or string comparisons and are never opened. Every other test file is still scanned.

### M2 — Severity: suggestion — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/features/program-104-sunny-paths-tests.cs:10

Opportunity. The Design region justified PostConfigure with the settings layering this change removed. Fixed: it now says PostConfigure enables Tip and MeteredCapability and pins a public dead PayTo address independently of the Development defaults, which matches the code. PostConfigure is unchanged, and a search found no other comment with the old claim.

## Reviewer notes

I reviewed the delta since round 1: the guard, the four restored dev CLI test files, the deleted fixture and the Program 104 Design region. I also reread the shared host change and the updated Results.

Guard: the exemption lists four exact paths, not a folder or pattern, so other dev CLI tests remain covered. I checked how those files use their kanban strings, and none reaches a file call. A search of tests/ found no other matching literal outside the guard itself. The guard's assertion and regex are unchanged, so the check is not weakened beyond the stated exemption. No reference to the deleted fixture or its constants remains.

Design region: the new wording agrees with the PostConfigure block, and no stale layering claim remains in tests, source or skills.

Record: the fix pass section covers the build, every changed test file and the audit. The restatement still matches the task, so there is no misread to record.

Conclusion: M1 and M2 are fixed, with no new findings.
