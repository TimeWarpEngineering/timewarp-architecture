# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 71d11683280d22e3d65ab3df7c2b53dbee890b60..af195c2b41a02dc7c75ea5b873436abafd7b5ad2
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/tools/dev-cli-tests/shipping-source-scan.cs:81

Violation, now fixed. Deleting the six template.json excludes had widened the name-guard scan to files that never ship, such as old smoke output under artifacts/. Fix checked in 020ae87bf: ShippingSourcesAsync takes its files from the package's evaluated _PackageFiles items through the shared TemplatePackageFiles.ReadAsync, then applies the remaining unconditional excludes. The directory walk and its pruning code are deleted. Recurrence: ShippingSources_Given_ asserts that no scanned path starts with artifacts/, goldens/ or tools/agent-identity-cli/, and still asserts that the dev CLI and the contract fixture are scanned. Both Design regions match the new behavior.

## Reviewer summary

Round 3 found no open findings. M1 is fixed, so the disposition is clean.

M1 fix: the client-name scan no longer walks the repository. It now starts from the files the template package evaluates, then applies the unconditional excludes in template.json. The package lists only what ships, so leftover smoke apps under `artifacts/`, the goldens and `tools/agent-identity-cli/` stay out. The test also asserts that no scanned path is under those three folders. The package query moved into one shared helper, `template-package-files.cs`, which the path coverage test uses too. That test's checks are unchanged.

I read the changes since round 2 and the recorded results. I ran no build, tests, template smoke or audit. The implementer recorded a build with 0 warnings and 0 errors, passing runs of the three affected test files with smoke output present, and an audit with 0 failures and one written-paths advisory.

CI is not green yet, so PR #903 is not ready to merge. The last run, 52148936528, failed on commit 8bfb16382, and no checks have run on either fix since. GitHub reports the PR as conflicting. A trial merge of its pushed head 020ae87bf with master conflicts only in this task's `work.md`, which probably explains the missing checks. The local branch tip af195c2b4 merges cleanly with master, so pushing it should clear the conflict. CI then needs to pass.

I added the round 3 disposition to `work.md` and left it unstaged for the host.
