# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 44ab18f44c8cf79254570b56dfa81836e0a0a48c..33f62f1eb6364d736aea5b6a30468580a5af36e1
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/analyzers/timewarp-architecture-analyzers/generators/cross-model-references.cs:68

Opportunity (deletion). The resolver's conflict clause against local association foreign keys could never decide the outcome, because OwnershipGraph.ReportCollisions already refuses that model with TWE022. Fixed in round 2: the clause is deleted, the check is tags.Count != 1, and a test asserts the TWE022 message. Still fixed after the merge: ReportCollisions compares ForeignKeyName, so it also covers the new recursive ParentId foreign key.

### M2 — Severity: suggestion — Status: fixed

- Location: tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-reference-tests.cs:62

Opportunity (missing test coverage). The exported-key path used by both OwnerPrincipalId references had no generator test. Fixed in round 2 with one valid import, the refused import cases, and the ExportKey and Logical misuse cases. The merge kept the exported key in the test fixture and added master's folder ids beside it.

### M3 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/platform/domain-model/domain-profile-model.cs:51

Opportunity (documentation drift). The new shapes were missing from the regions and tables that list every shape. Fixed in round 2 in all six places. After the merge, the TWE021 row, the typed-id row of the ownership matrix, and the emitter's Purpose and CascadeWhileLinked entry are all still present.

### M4 — Severity: nit — Status: wontfix

- Location: skills/tw-aggregate-pattern/SKILL.md:352

Opportunity (documentation drift). The sentence 'A typed id with no line is not a foreign key' omits the «Reference» exception. Trigger (produced): an agent reads only this sentence, while FeedbackAttachment.FeedbackItemId is a typed id with no line and has a generated foreign key through CascadeWhileLinked. Impact: small, a reader could miss the exception. Fix: write 'A typed id with no line or «Reference» is not a foreign key.' Recurrence: none, prose judgement. Wontfix rationale: the matrix it links to and the FeedbackAttachment entry in the same file state the exception, so it does not justify another fix pass. Correct it on the next edit of this skill.

## Reviewer notes

I reviewed the delta since round 2: merge commit 13db5ffaf and the kitchen commit after it. I compared the merge result with an automatic re-merge of its parents, and compared the merged files with both sides.

Merge resolution: the only conflict was the TWE021 and TWE022 rows in AnalyzerReleases.Unshipped.md, and each row keeps the side that changed it. The other hand edit removes or shortens comment lines in the EF emitter's Design region. No code statement, test or assertion was dropped, and no conflict markers remain. The recursive ownership checks, tree guard SQL, teaching models and PostgreSQL tests are identical to master.

Combined behavior: the resolver runs after each model passes the ownership graph, so a model refused with TWE022 never reaches it. CascadeWhileLinked is refused on strict models and recursive aggregation exists only on strict models, so the two generated mappings cannot meet on one class. The foreign key collision check works by name and therefore covers ParentId and the container id.

Record: fix pass 3 in work.md covers the build, both generator test classes, both PostgreSQL test classes and the audit. Template smoke, regenerate and skill lint were not recorded again after the merge. CI on PR 940 runs template smoke and skill lint, and its fast job checks the generated files. Those jobs were still in progress when I looked.

Conclusion: M1, M2 and M3 remain fixed, M4 remains wontfix, and there are no new findings.
