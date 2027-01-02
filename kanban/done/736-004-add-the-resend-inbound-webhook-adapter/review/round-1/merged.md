# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3f06d72e71dabc314a8dfb18dfcda0cff847ee97..c7c87d28e64f0bdcc7522450f12d9bba182a53b5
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
- Location: tests/tools/dev-cli-tests/release-packages-tests.cs:55

Violation. The new packable project breaks the release package-set test. Trigger (produced): running CandidateProjectPaths_Given_.Repository_Should_PackTheSixteenPackages on this branch. It enumerates every csproj under source/, keeps those with IsPackable true, and compares the ids with an exact 16-item list that lacks TimeWarp.Mail.Inbound.Resend. Targeted command, run to confirm this one suspected bug: `dotnet msbuild source/libraries/timewarp-mail-inbound-resend/timewarp-mail-inbound-resend.csproj -getProperty:IsPackable,PackageId,PackageVersion` returned IsPackable true and PackageId TimeWarp.Mail.Inbound.Resend, so the actual set has 17 ids. Impact: the dev-cli-tests project fails, and the recorded validation missed it because that test was not in the run. Fix: add "TimeWarp.Mail.Inbound.Resend" to the expected list, change the count in the Purpose region (line 2) and the method name (line 36) from 16 to 17, or drop the count from both, then run that test and record it in work.md. Recurrence: this exact-list test is already the check. Removing the count from the name and the Purpose text leaves one place to edit for each new package.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: kanban/in-progress/736-004-add-the-resend-inbound-webhook-adapter/work.md:40

Violation. Under `### How to validate`, the command for the PostgreSQL inbox and architecture conformance results is recorded as the literal text `undefined`. Trigger (produced): reading the recorded validation. Impact: the run that covers live PostgreSQL commit, duplicate POST and restart, and the run that confirmed the PK010 fix, cannot be repeated from the record. Fix: replace `undefined` with the exact command that was run, and add the release-packages test run from M1. Recurrence: none proposed for a single record error.

## Reviewer summary

Round 1 review of c7c87d28e (base master), effort 2, general axis. The Resend inbound adapter follows the task and RFC 736 Decisions 1, 3, 5 and 6. I found no defect in the signature check, job commit, retrieval or trust mapping. Two findings are open.

M1 (bug): the new project is packable, but the exact release-package list in dev-cli-tests still names 16 packages without TimeWarp.Mail.Inbound.Resend, so that test fails on this branch. The recorded test runs did not include it.

M2 (nit): one validation command in work.md is recorded as the literal text `undefined`.

I ran no build, test suite or audit. One targeted command checked M1: `dotnet msbuild source/libraries/timewarp-mail-inbound-resend/timewarp-mail-inbound-resend.csproj -getProperty:IsPackable,PackageId,PackageVersion`. It returned IsPackable true, PackageId TimeWarp.Mail.Inbound.Resend and version 2.0.0-beta.56.

Limit: the web fetch of Resend's documentation was denied in this session. I checked the meaning of the retrieve response's `to` and `authentication` fields against the RFC text, not the live pages.

The implementer restatement matches the task, so I recorded no misread. I left work.md unchanged. The review disposition still has to be added to its Results once the findings close.

## Reviewer detail

fix pass needed for open findings M1, M2
