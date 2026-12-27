# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: e924d924ef2c61c4d71be1eb8d2435715077ee67..71d11683280d22e3d65ab3df7c2b53dbee890b60
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tests/tools/dev-cli-tests/shipping-source-scan.cs:94

Violation. Deleting the six template.json excludes widened the name-guard shipping scan to files that never ship. ShippingSourceScan walks the repository and skips only bin, obj, .git and the unconditional excludes in .template.config/template.json. Its Purpose and Design regions, and the Design region of design-system-name-guard-generation-tests.cs, say it reads only the files generation keeps. With `artifacts/**`, `tools/agent-identity-cli/**` and `goldens/domain-model/**` gone, it reads those trees too.

Trigger (produced): `dev template-smoke` leaves generated apps in artifacts/template-smoke/work, and builds write artifacts/generated. This worktree has 6,640 .cs and .razor files under artifacts/, against 2,695 tracked ones. If a shipped file composes a client name and a smoke copies it, ComposedClientName_Should_StayInsideTemplateRepositoryRegions keeps failing on the old copy after the source is fixed. A composed name in tools/agent-identity-cli, which does not ship, also fails it.

Impact: the result depends on leftover local output, and the test reads several times more files than it should. It does not fail today. Checked with one targeted command, `./bin/dev test --project dev-cli-tests --filter-class ShippingSources_Given_`, because the scan's input had changed: it passed in 11.3s.

Fix: do not restore the excludes. Take the scan's file list from the package's evaluated _PackageFiles items, which template-package-paths-tests.cs already reads, then apply the remaining unconditional excludes. A smaller fix is to have the scan itself skip artifacts, goldens and tools/agent-identity-cli. Update both Design regions to match.

Recurrence: assert in ShippingSources_Given_ that no scanned path is under artifacts/ or tools/agent-identity-cli/.

## Reviewer notes

Reviewed the changes since round 1 (04ab48487..71d116832): the one-line test change in app-ci-workflow-shape-tests.cs and the work.md record. Also checked the failed CI log and everything that reads the unconditional excludes in template.json.

CI fix: correct. The log shows one failed test, which still required the deleted workflow exclude. The changed assertion follows the task's requirement, and the work.md notes give the reason. The checks on the package includes and the rename remain, so this repository's own workflows still cannot ship unnoticed.

Excludes: round 1 checked them only against the package. ShippingSourceScan also reads them, so deleting them made that test scan build output and other files that do not ship. That is M1, a bug introduced by this change. The targeted test passes today, so CI should not fail on it.

Restatement: it matches the task, so there is no misread to record. The recorded results cover the CI fix.

Conclusion: one open finding, so a fix pass is needed.
