# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: d1c3f8da4c44faf5828f8c6bc242a58c9c4644ae..0f839946f0467a11c188ed232c4f1890b41dd8ee
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/analyzers/timewarp-architecture-analyzers/generators/cross-model-references.cs:68

Opportunity (deletion). The resolver's conflict clause against local association foreign keys could never decide the outcome, because OwnershipGraph.ReportCollisions already refuses that model with TWE022. Fixed: the clause is deleted, the check is now tags.Count != 1, and the message covers duplicate «Reference» declarations only. Reference_colliding_with_association_fk_should_report_Twe022 gives Order a «Reference» on CustomerId beside the Order to Customer association and asserts the TWE022 message.

### M2 — Severity: suggestion — Status: fixed

- Location: tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-reference-tests.cs:62

Opportunity (missing test coverage). The exported-key path used by both OwnerPrincipalId references had no generator test. Fixed: the fixture's separately compiled ids assembly now exports the Customer key. Tests assert that a Logical reference resolves with no local model and emits no mapping, and that a wrong class, a mismatched id type, and a local model plus an export are each refused as missing or ambiguous. They also assert TWE021 for Logical on an optional property, a duplicate «ExportKey», and «ExportKey» on a class with no typed Id.

### M3 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/platform/domain-model/domain-profile-model.cs:51

Opportunity (documentation drift). The new shapes were missing from the regions and tables that list every shape. Fixed in all six places: the Design regions of domain-profile-model.cs, domain-model-model.cs and domain-model-reader.cs, the Purpose and Emit entry of entity-type-configuration-emitter.cs, the TWE021 row in AnalyzerReleases.Unshipped.md, and the typed-id row of the ownership matrix. Each entry matches the code.

### M4 — Severity: nit — Status: wontfix

- Location: skills/tw-aggregate-pattern/SKILL.md:352

Opportunity (documentation drift). The sentence 'A typed id with no line is not a foreign key' omits the «Reference» exception that the matrix row gained in the M3 fix. Trigger (produced): an agent reads only this sentence, while FeedbackAttachment.FeedbackItemId is a typed id with no line and has a generated foreign key through CascadeWhileLinked. Impact: small, a reader could miss the exception. Fix: write 'A typed id with no line or «Reference» is not a foreign key.' Recurrence: none, prose judgement. Wontfix rationale: the next paragraph links to the matrix that states the exception, and the FeedbackAttachment entry at line 155 of the same file describes the generated link. It does not justify another fix pass; correct it on the next edit of this skill.

## Reviewer notes

I reviewed the delta since round 1: commit a0324e2b6 and the kitchen commit after it. I also read the code the delta relies on: the full resolver, the two-pass section of DomainModelReader, OwnershipGraph.ReportCollisions, the reference emitter, the generator test fixture and the ownership test models.

M1: deleting the clause is safe. A strict model with a colliding foreign key name gets a TWE022 error and never reaches the resolver, and a non-strict model has no relationship list. The new test uses a real Order to Customer association, so the collision is genuine.

M2: the test inputs exercise the intended branches. The exported key sits in the ids assembly that declares CustomerId, which is the assembly the resolver reads. The wrong-class and wrong-type cases give zero matches, and the local-plus-export case gives two. No existing assertion was loosened or removed.

M3: every listed place is updated and agrees with the code. The profile file's namespace line, which the identity library build replaces by exact text, is unchanged.

The recorded fix-pass results cover the build, both generator test classes, skill lint and audit. Template smoke, regenerate and the PostgreSQL tests were not re-run after the fix, which is reasonable because emitted output does not change.

Conclusion: M1, M2 and M3 are fixed. One new nit, M4, is recorded as wontfix. Nothing is open.
