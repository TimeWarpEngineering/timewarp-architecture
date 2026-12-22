# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 0ca47ad36bd67cef4565b95ee10676997f6e6259..a014231da27b797c5b0a23252f925637c85f1dbd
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
| nit | 2 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/656-migrate-test-purpose-regions-and-narrow-the-twa0004-exception/work.md:24

Violation. The recorded gates do not cover the generated app. Trigger (produced): tests/ is template content, so removing the TWA0004 NoWarn from tests/Directory.Build.props turns the rule on, as an error, in every generated app's tests tree. The edited web, api, aspire and timewarp-testing files ship too. AGENTS.md (Before a PR) requires `dev template-smoke` when template output changes, and work.md records only `dev build`, `dev test` and the audit in this repo, with no smoke run and no reason for skipping it. Impact: a generated test file that loses or lacks its Purpose region would fail the generated build, and nothing recorded shows that was checked. I found no such file by reading: every tracked tests/*.cs has the region outside any #if. Fix: run `./bin/dev template-smoke` (default variant; no #if flag or template symbol changed, so --matrix is not needed) and record the command and result under `### How to validate`. Recurrence: the PR's template-smoke CI job already enforces this.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: tests/analyzers/timewarp-architecture-analyzers-tests/contract-nullability-validator-analyzer-tests.cs:2

Opportunity. The new Purpose line describes TWA0003 wrongly. It says TWA0002 and TWA0003 report a nullable member with NotEmpty or NotNull. Trigger (produced): Given_EmptyStringDefault_With_NotEmpty and Given_EmptyStringLiteralDefault_With_NotEmpty in this file expect TWA0003 on a non-nullable `string Title` that defaults to string.Empty or "". Impact: a reader learns the wrong rule for TWA0003, and the empty-default case is not mentioned. Fix: name both cases, for example: TWA0002 reports a nullable member with NotEmpty or NotNull, TWA0003 reports an empty-string default with NotEmpty, and the listed shapes stay clean. Recurrence: none practical; this is prose accuracy.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: tests/libraries/timewarp-identity-tests/principal-tests.cs:2

Opportunity. The new Purpose line says "quarantine blocks promotion", which one of the file's own tests contradicts. Trigger (produced): RecordCredentialAttached.Promotes_provisional_to_keyed_even_when_quarantined quarantines a principal, attaches a credential, and expects the tier to become Keyed. Only an explicit Promote call is refused (Promote.Rejects_when_quarantined). Impact: the line states an identity trust rule the domain does not have. Fix: say that quarantine blocks an explicit Promote but not the step to Keyed when a credential is attached. Recurrence: none practical; this is prose accuracy.

## Reviewer summary

I reviewed the task 656 change: commits a80328869..a014231da on top of the 655 merge, 0ca47ad36. The implementation does what the task asks. The blanket TWA0004 NoWarn and its analyzer-exception line are gone from tests/Directory.Build.props, and the suppression baseline dropped the matching count. Every tracked .cs file under tests/ now has a Purpose region, and none of those regions sits inside an #if. CA1707 and the EF migrations treatment are unchanged. The only non-region code edit moves the namespace line below the regions in web-application-host.cs, which has no effect on behavior.

Three findings are open:
- M1 (bug): tests/ ships in generated apps, and the recorded results have no `dev template-smoke` run. AGENTS.md requires that gate when template output changes.
- M2 (nit): the Purpose line in the contract-nullability tests describes TWA0003 wrongly.
- M3 (nit): the Purpose line in the principal tests says something one of its own tests contradicts.

The implementer restatement matches the task, so I recorded no misread. I ran only read-only inspection: no build, tests, audit, or template smoke. The recorded build, test and audit results cover this repo but not a generated app. I wrote no kitchen files. Results still need the review disposition once the findings are closed.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
