# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: d1c3f8da4c44faf5828f8c6bc242a58c9c4644ae..0f839946f0467a11c188ed232c4f1890b41dd8ee
- Round: 2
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

Opportunity (deletion). The resolver's conflict clause against local association foreign keys could never decide the outcome, because OwnershipGraph.ReportCollisions already refuses that model with TWE022. Fixed: the clause is deleted, the check is now tags.Count != 1, and the message covers duplicate «Reference» declarations only. Reference_colliding_with_association_fk_should_report_Twe022 gives Order a «Reference» on CustomerId beside the Order to Customer association and asserts the TWE022 message.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-reference-tests.cs:62

Opportunity (missing test coverage). The exported-key path used by both OwnerPrincipalId references had no generator test. Fixed: the fixture's separately compiled ids assembly now exports the Customer key. Tests assert that a Logical reference resolves with no local model and emits no mapping, and that a wrong class, a mismatched id type, and a local model plus an export are each refused as missing or ambiguous. They also assert TWE021 for Logical on an optional property, a duplicate «ExportKey», and «ExportKey» on a class with no typed Id.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/domain-model/domain-profile-model.cs:51

Opportunity (documentation drift). The new shapes were missing from the regions and tables that list every shape. Fixed in all six places: the Design regions of domain-profile-model.cs, domain-model-model.cs and domain-model-reader.cs, the Purpose and Emit entry of entity-type-configuration-emitter.cs, the TWE021 row in AnalyzerReleases.Unshipped.md, and the typed-id row of the ownership matrix. Each entry matches the code.

### M4 — Severity: nit — Status: wontfix

- Axis: general
- Location: skills/tw-aggregate-pattern/SKILL.md:352

Opportunity (documentation drift). The sentence 'A typed id with no line is not a foreign key' omits the «Reference» exception that the matrix row gained in the M3 fix. Trigger (produced): an agent reads only this sentence, while FeedbackAttachment.FeedbackItemId is a typed id with no line and has a generated foreign key through CascadeWhileLinked. Impact: small, a reader could miss the exception. Fix: write 'A typed id with no line or «Reference» is not a foreign key.' Recurrence: none, prose judgement. Wontfix rationale: the next paragraph links to the matrix that states the exception, and the FeedbackAttachment entry at line 155 of the same file describes the generated link. It does not justify another fix pass; correct it on the next edit of this skill.

## Reviewer summary

Round 2 reviewed fix commit a0324e2b6; branch tip 0f839946f adds only one kitchen line after it. All three round 1 findings are fixed, and nothing is open.

- M1: the unreachable conflict clause is gone, and the message now covers duplicates only. A new test asserts that a «Reference» property sharing its name with an association foreign key reports TWE022.
- M2: the generator tests now cover the exported-key path. They check one valid import, a wrong class, a mismatched id type, a local model plus an export, Logical on an optional property, and both ExportKey misuses.
- M3: all six documentation places now describe the new shapes.

I found one new nit, M4, and marked it wontfix. One sentence in the aggregate skill still says a typed id with no line is not a foreign key, without the «Reference» exception. The matrix it links to and an earlier paragraph in the same file both state the exception. The disposition is accepted-exceptions.

The implementer restatement matches the task, so there is no misread to record. I ran no build, test or audit. I relied on the recorded fix-pass results: clean build, 4 reference tests and 23 ownership tests passed, skill lint passed, and audit had 0 failures. Template smoke, regenerate and the PostgreSQL tests were recorded before the fix pass and not re-run after it. The fix delta changes only one resolver check and its message, comments, docs and generator tests, so I did not raise that as a finding; CI covers it. I added the review disposition to the Results section of work.md and left it unstaged.
