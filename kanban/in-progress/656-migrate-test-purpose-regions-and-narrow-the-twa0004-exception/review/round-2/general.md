# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: a014231da27b797c5b0a23252f925637c85f1dbd..81f8b2ab8805aa42c47cd16167e1df595565258a
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: kanban/in-progress/656-migrate-test-purpose-regions-and-narrow-the-twa0004-exception/work.md:92

Violation. The recorded gates did not cover the generated app, although tests/ ships in the template and AGENTS.md requires `dev template-smoke` when template output changes. Fixed: work.md now records a passing default `./bin/dev template-smoke` run. Its log shows SmokeDefault OK, 0 warnings, 0 errors and Template smoke SUCCEEDED, and the generated tests/Directory.Build.props carries no TWA0004 suppression.

### M2 — Severity: nit — Status: fixed

- Location: tests/analyzers/timewarp-architecture-analyzers-tests/contract-nullability-validator-analyzer-tests.cs:2

Opportunity. The Purpose line described TWA0003 as a nullable-member rule. Fixed: it now says TWA0002 reports a nullable member with NotEmpty or NotNull, and TWA0003 reports an empty-string default with NotEmpty. That matches the string.Empty and "" cases in the file.

### M3 — Severity: nit — Status: fixed

- Location: tests/libraries/timewarp-identity-tests/principal-tests.cs:2

Opportunity. The Purpose line said quarantine blocks promotion, which one of the file's own tests contradicts. Fixed: it now says quarantine blocks an explicit Promote but not the step to Keyed when a credential is attached. That matches Rejects_when_quarantined and Promotes_provisional_to_keyed_even_when_quarantined.

## Reviewer notes

Reviewed the delta a014231da..81f8b2ab8: Purpose prose in two test files, plus kitchen files. Compared each corrected Purpose line with the tests in its file, and the TWA0002/TWA0003 line also with the analyzer's Design region; both are accurate. Read the fix-pass build, test, template-smoke and audit logs, which agree with the results in work.md. Checked that the generated smoke app's tests/Directory.Build.props has no TWA0004 suppression and still treats warnings as errors; the only remaining TWA0004 exemption is the existing one for EF migrations. The implementer restatement matches the task. M1, M2 and M3 are fixed, and there are no new findings.
