# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: e924d924ef2c61c4d71be1eb8d2435715077ee67..71d11683280d22e3d65ab3df7c2b53dbee890b60
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tests/tools/dev-cli-tests/shipping-source-scan.cs:94

Violation. Deleting the six template.json excludes widened the name-guard shipping scan to files that never ship. ShippingSourceScan walks the repository and skips only bin, obj, .git and the unconditional excludes in .template.config/template.json. Its Purpose and Design regions, and the Design region of design-system-name-guard-generation-tests.cs, say it reads only the files generation keeps. With `artifacts/**`, `tools/agent-identity-cli/**` and `goldens/domain-model/**` gone, it reads those trees too.

Trigger (produced): `dev template-smoke` leaves generated apps in artifacts/template-smoke/work, and builds write artifacts/generated. This worktree has 6,640 .cs and .razor files under artifacts/, against 2,695 tracked ones. If a shipped file composes a client name and a smoke copies it, ComposedClientName_Should_StayInsideTemplateRepositoryRegions keeps failing on the old copy after the source is fixed. A composed name in tools/agent-identity-cli, which does not ship, also fails it.

Impact: the result depends on leftover local output, and the test reads several times more files than it should. It does not fail today. Checked with one targeted command, `./bin/dev test --project dev-cli-tests --filter-class ShippingSources_Given_`, because the scan's input had changed: it passed in 11.3s.

Fix: do not restore the excludes. Take the scan's file list from the package's evaluated _PackageFiles items, which template-package-paths-tests.cs already reads, then apply the remaining unconditional excludes. A smaller fix is to have the scan itself skip artifacts, goldens and tools/agent-identity-cli. Update both Design regions to match.

Recurrence: assert in ShippingSources_Given_ that no scanned path is under artifacts/ or tools/agent-identity-cli/.

## Reviewer summary

Round 2 needs a fix pass for one open bug, M1. The CI fix itself is correct.

CI fix: run 52148936528 failed on one test, TemplateJsonAndPack_Should_MapTheSourceIntoPlace, which still required the deleted `.github/workflows/**` exclude. The test now expects that exclude to be absent. This does not weaken the check. The task asks for the deletion, and the test still asserts that the package project never includes `.github\workflows` and that the rename is in place.

M1: the six deleted excludes match nothing in the package, but they had a second reader that round 1 missed. The name-guard test uses the unconditional excludes in template.json to decide which files ship. It now also scans `artifacts/`, `tools/agent-identity-cli/` and `goldens/domain-model/`. This worktree has 6,640 generated source files under `artifacts/`, against 2,695 tracked ones. The test passes today. After a local template smoke it can fail on an old generated copy, even when the source has been fixed.

I ran one targeted command to check M1: `./bin/dev test --project dev-cli-tests --filter-class ShippingSources_Given_`. It passed in 11.3s. I did not run a full build, the full test suite, the template smoke or the audit. The implementer recorded a clean build, a passing run of the changed test file and an audit with 0 failures for this fix.

CI has not run on the fix yet. PR #903 shows no checks for its head commit b1a1ab2f9, so it is not ready to merge. The branch is 12 commits behind master, but a trial merge showed no conflicts. I added the round 2 status to work.md and left it unstaged for the host.

## Reviewer detail

fix pass needed for open findings M1
