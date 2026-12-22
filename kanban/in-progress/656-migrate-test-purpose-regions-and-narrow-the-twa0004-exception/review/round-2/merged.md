# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: a014231da27b797c5b0a23252f925637c85f1dbd..81f8b2ab8805aa42c47cd16167e1df595565258a
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/656-migrate-test-purpose-regions-and-narrow-the-twa0004-exception/work.md:92

Violation. The recorded gates did not cover the generated app, although tests/ ships in the template and AGENTS.md requires `dev template-smoke` when template output changes. Fixed: work.md now records a passing default `./bin/dev template-smoke` run. Its log shows SmokeDefault OK, 0 warnings, 0 errors and Template smoke SUCCEEDED, and the generated tests/Directory.Build.props carries no TWA0004 suppression.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: tests/analyzers/timewarp-architecture-analyzers-tests/contract-nullability-validator-analyzer-tests.cs:2

Opportunity. The Purpose line described TWA0003 as a nullable-member rule. Fixed: it now says TWA0002 reports a nullable member with NotEmpty or NotNull, and TWA0003 reports an empty-string default with NotEmpty. That matches the string.Empty and "" cases in the file.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: tests/libraries/timewarp-identity-tests/principal-tests.cs:2

Opportunity. The Purpose line said quarantine blocks promotion, which one of the file's own tests contradicts. Fixed: it now says quarantine blocks an explicit Promote but not the step to Keyed when a credential is attached. That matches Rejects_when_quarantined and Promotes_provisional_to_keyed_even_when_quarantined.

## Reviewer summary

Round 2 reviewed the fix delta since round 1 (a014231da..81f8b2ab8). All three round-1 findings are fixed, and I found nothing new. The disposition is clean.

- M1: the implementer ran the default `./bin/dev template-smoke` and recorded it in work.md. The log shows "SmokeDefault OK", 0 warnings, 0 errors and "Template smoke SUCCEEDED". The generated app's tests/Directory.Build.props has no TWA0004 suppression and keeps warnings as errors, so the smoke build did exercise the narrowed rule.
- M2: the contract-nullability Purpose line now describes TWA0002 and TWA0003 separately, and both descriptions match the tests in that file.
- M3: the principal Purpose line now says quarantine blocks an explicit Promote but not the step to Keyed when a credential is attached, which matches the tests.

The product delta is Purpose prose in two test files, with no code change. The fix-pass logs for build, targeted tests and audit agree with work.md. The implementer restatement matches the task, so I recorded no misread. I ran no build, tests, audit or smoke myself.

I updated the review disposition under Results in work.md and left it unstaged for the host. One follow-up the implementer already recorded: the `Equality` class name in entity-tests.cs stops `dev test <file>` from accepting that file.
