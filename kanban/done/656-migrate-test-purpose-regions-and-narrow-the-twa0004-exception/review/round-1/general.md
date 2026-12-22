# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 0ca47ad36bd67cef4565b95ee10676997f6e6259..a014231da27b797c5b0a23252f925637c85f1dbd
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: kanban/in-progress/656-migrate-test-purpose-regions-and-narrow-the-twa0004-exception/work.md:24

Violation. The recorded gates do not cover the generated app. Trigger (produced): tests/ is template content, so removing the TWA0004 NoWarn from tests/Directory.Build.props turns the rule on, as an error, in every generated app's tests tree. The edited web, api, aspire and timewarp-testing files ship too. AGENTS.md (Before a PR) requires `dev template-smoke` when template output changes, and work.md records only `dev build`, `dev test` and the audit in this repo, with no smoke run and no reason for skipping it. Impact: a generated test file that loses or lacks its Purpose region would fail the generated build, and nothing recorded shows that was checked. I found no such file by reading: every tracked tests/*.cs has the region outside any #if. Fix: run `./bin/dev template-smoke` (default variant; no #if flag or template symbol changed, so --matrix is not needed) and record the command and result under `### How to validate`. Recurrence: the PR's template-smoke CI job already enforces this.

### M2 — Severity: nit — Status: open

- Location: tests/analyzers/timewarp-architecture-analyzers-tests/contract-nullability-validator-analyzer-tests.cs:2

Opportunity. The new Purpose line describes TWA0003 wrongly. It says TWA0002 and TWA0003 report a nullable member with NotEmpty or NotNull. Trigger (produced): Given_EmptyStringDefault_With_NotEmpty and Given_EmptyStringLiteralDefault_With_NotEmpty in this file expect TWA0003 on a non-nullable `string Title` that defaults to string.Empty or "". Impact: a reader learns the wrong rule for TWA0003, and the empty-default case is not mentioned. Fix: name both cases, for example: TWA0002 reports a nullable member with NotEmpty or NotNull, TWA0003 reports an empty-string default with NotEmpty, and the listed shapes stay clean. Recurrence: none practical; this is prose accuracy.

### M3 — Severity: nit — Status: open

- Location: tests/libraries/timewarp-identity-tests/principal-tests.cs:2

Opportunity. The new Purpose line says "quarantine blocks promotion", which one of the file's own tests contradicts. Trigger (produced): RecordCredentialAttached.Promotes_provisional_to_keyed_even_when_quarantined quarantines a principal, attaches a credential, and expects the tier to become Keyed. Only an explicit Promote call is refused (Promote.Rejects_when_quarantined). Impact: the line states an identity trust rule the domain does not have. Fix: say that quarantine blocks an explicit Promote but not the step to Keyed when a credential is attached. Recurrence: none practical; this is prose accuracy.

## Reviewer notes

Scope: the task diff 0ca47ad36..a014231da, which is 57 product and config files plus the kitchen. The wider diff against origin/master includes the earlier tasks on the stacked branch and was not reviewed.

Exception removal: the NoWarn and its inventory comment are both deleted, and the suppression baseline matches. The remaining TWA0004 exception is the EF migrations section in .editorconfig, which is generated output and was correctly left alone. The Convention Analyzers comment in tests/Directory.Build.props still explains the TWA0008 wiring, so deleting the old note lost no rationale.

Coverage: a scan of every tracked tests/*.cs file found none without a Purpose region and none with the region inside an #if, so flag-off generation should not strip one.

Accuracy: I compared each new Purpose line with the test class and method names in its file, and read the bodies where the names left doubt. Two lines are wrong (M2, M3). The rest are accurate or acceptable summaries. The repeated one-line text on the three global-usings files follows the skill's guidance for trivial files.

Code: web-application-host.cs moves its namespace line below the regions, with no behavior change. No test assertion was changed or weakened.

Recorded gates: build, per-file tests, the foundation-domain-tests project and the audit are recorded as passing, and the entity-tests.cs filter limitation is explained. The template smoke gate is missing although tests/ ships in generated apps (M1).

Goal check: the implementer restatement matches the task, so there is no misread.
