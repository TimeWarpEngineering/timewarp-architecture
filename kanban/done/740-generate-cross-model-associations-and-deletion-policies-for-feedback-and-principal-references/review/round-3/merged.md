# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 44ab18f44c8cf79254570b56dfa81836e0a0a48c..33f62f1eb6364d736aea5b6a30468580a5af36e1
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/cross-model-references.cs:68

Opportunity (deletion). The resolver's conflict clause against local association foreign keys could never decide the outcome, because OwnershipGraph.ReportCollisions already refuses that model with TWE022. Fixed in round 2: the clause is deleted, the check is tags.Count != 1, and a test asserts the TWE022 message. Still fixed after the merge: ReportCollisions compares ForeignKeyName, so it also covers the new recursive ParentId foreign key.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-reference-tests.cs:62

Opportunity (missing test coverage). The exported-key path used by both OwnerPrincipalId references had no generator test. Fixed in round 2 with one valid import, the refused import cases, and the ExportKey and Logical misuse cases. The merge kept the exported key in the test fixture and added master's folder ids beside it.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/domain-model/domain-profile-model.cs:51

Opportunity (documentation drift). The new shapes were missing from the regions and tables that list every shape. Fixed in round 2 in all six places. After the merge, the TWE021 row, the typed-id row of the ownership matrix, and the emitter's Purpose and CascadeWhileLinked entry are all still present.

### M4 — Severity: nit — Status: wontfix

- Axis: general
- Location: skills/tw-aggregate-pattern/SKILL.md:352

Opportunity (documentation drift). The sentence 'A typed id with no line is not a foreign key' omits the «Reference» exception. Trigger (produced): an agent reads only this sentence, while FeedbackAttachment.FeedbackItemId is a typed id with no line and has a generated foreign key through CascadeWhileLinked. Impact: small, a reader could miss the exception. Fix: write 'A typed id with no line or «Reference» is not a foreign key.' Recurrence: none, prose judgement. Wontfix rationale: the matrix it links to and the FeedbackAttachment entry in the same file state the exception, so it does not justify another fix pass. Correct it on the next edit of this skill.

## Reviewer summary

Round 3 reviewed the delta since round 2: merge commit 13db5ffaf, which brings in origin/master at 44ab18f44 (task 741, recursive ownership), and the kitchen commit 33f62f1eb after it. There are no new findings and nothing is open. The disposition stays accepted-exceptions because of the round 2 nit, M4.

- Conflict: the only textual conflict was in AnalyzerReleases.Unshipped.md. The merged file keeps this task's TWE021 text (cross-model references and key exports) and master's TWE022 text (recursive ownership).
- Merge edits: beyond the conflict, the merge only shortened comments in the Design region of entity-type-configuration-emitter.cs, to meet the TWA0038 limit. Its code is the plain combination of both sides.
- Interaction: the two features do not interfere. Recursive ownership applies only to strict models, and CascadeWhileLinked is refused on strict models. A «Reference» property named ParentId or <Container>Id on a recursive class is caught by the existing TWE022 collision check.

The implementer restatement matches the task, so there is no misread to record.

I ran no build, test or audit. The recorded fix pass 3 results show a clean build, the reference, ownership, feedback-deletion and recursive-ownership test classes passing, and the audit with 0 failures. Template smoke, regenerate and skill lint were not recorded again after the merge. PR 940's CI was running on 13db5ffaf when I checked: template smoke, skill lint, and the fast, integration and publish jobs were still in progress, so CI is not yet green. The PR is mergeable. Master is 2 commits ahead with kanban files only, and a trial merge was clean.

I updated the review disposition in work.md for round 3 and left it unstaged.
