# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 1f3416da733e318f61faf095f6ee54207a02280a..b5ebe9fa028133bcd3c71e86fc1ba3488e6e9e5d
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Done

## Findings

No findings on this axis.

## Reviewer notes

I reviewed commit 757f7bd86 against task.md and the implementer's restatement; the restatement matches the task.

Profile: domain-profile-model.cs adds the RowForeignKey and CheckConstraint stereotypes and the DeleteBehavior enum. It stays the single source.

Reader:
- DomainClassReader validates each stereotype's placement and tags. RowForeignKey is allowed on a «Row» only. CheckConstraint is allowed on a row or aggregate root and needs a non-blank name and SQL. Each is allowed once.
- DomainModelReader resolves the principal within the same model. It refuses a self-reference, a principal that is not a row or aggregate root, and key types that differ in order.
- Errors gate emission (the errors.Count > 0 check in DomainModelReader), so the emitter's First() lookup is safe.

Emitter:
- The check constraint goes inside the ToTable lambda as escaped string literals. This matches credit-balance-entity-type-configuration-infrastructure.cs and the snapshot.
- The row foreign key emits HasOne<T>().WithOne().HasForeignKey<Row>(key).IsRequired().OnDelete(...), with no navigations. This matches profile-avatar-entity-type-configuration-infrastructure.cs.
- Output for models without the facets is unchanged, so the Roles golden is unaffected.

Tests: they check the generated text for both consumers, the absence of navigations, and three refusal cases.

Skill: tw-aggregate-pattern documents both facets and removes check constraints from Not expressible.

Recorded gates: the record covers build, a targeted test, lint-skills and audit.

No findings.
