# Ownership and deletion in generated aggregates

Working material pending fold-in. The fixed requirements live in [task.md](../task.md). The options below guide review and carry no implementation authority.

## Evidence

Paths are relative to Architecture. The gap is that the current generator cannot express the full matrix.

| Source | Current behavior |
|---|---|
| source/analyzers/timewarp-architecture-analyzers/generators/domain-model-reader.cs:231–305 | Only composite, navigable whole to non-navigable value-object part, many-valued role on an entity or aggregate root. |
| tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-source-generator-tests.cs:320,491 | Aggregation refusal exercises TWE021. Plain associations encounter the same composite guard. |
| source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:130–132,169–175 | RowForeignKey emits explicit OnDelete. Composition emits OwnsMany with an owner FK and key. |
| source/container-apps/web/platform/domain-model/domain-profile-model.cs:126–134,171–176 | RowForeignKey offers Cascade, Restrict and NoAction. Owned specifies storage and navigation. |
| source/container-apps/web/features/feedback/feedback-items-model.cs:21–57 | Activity is composed. OwnerPrincipalId is a typed scalar. |
| source/container-apps/web/features/feedback/feedback-attachment-entity-type-configuration-infrastructure.cs:40–43 | A hand-written nullable attachment FK explicitly cascades. |
| source/container-apps/web/platform/postgres/migrations/20261223154415_Initial.cs:160–181,321–373 | Activity and attachment FKs cascade. OwnerPrincipalId has no such constraint. |

Historical context supplied from twe-suite a1c14bb, Source/TWEElement.inc:27, Source/TWEActionFactory.inc:131–210, Source/TWEForms/TWEActions.pas:312–374 and Source/Tests/TWEApplicationPackageModelTestUnit.pas:199–228. Both diamonds contributed owned elements. Unlink restored orphaning links. Bold cascade metadata was independent. The OwningMember helper and Bold runtime are unavailable, so the modern defaults are deliberate choices.

## Open questions

First option is the initial author lean in each row. Review the mechanics within the fixed requirements.

| ID | Question | Options and trade-off |
|---|---|---|
| Q1 | How is the owner end identified? | Infer only from unambiguous Ramani ends and diagnose conflicts, or require explicit roles everywhere for simpler validation at higher annotation cost. |
| Q2 | How are root and owner identities represented? | Use a logical root marker and typed owner IDs, or persist a singleton row for FK enforcement at the cost of seeding. |
| Q3 | Where are cycles rejected? | Combine static graph checks with transactional ancestry checks for recursive types, or ban recursive ownership types and lose valid trees. Distinguish type recursion from self-ownership. |
| Q4 | Which overrides are safe? | Allow validated model tags within invariants, or forbid overrides and require legacy FK migration. Define conflict diagnostics and provenance. |
| Q5 | How do domain and EF outputs agree? | Share a resolved relationship model across operation and mapping emitters, or cross-check independent outputs with golden tests. Compare drift risk and coupling. |
| Q6 | How do existing models migrate? | Stage inventory and repair before enforcing constraints, or require a single validated migration with a higher cutover cost. Include attachment cascade and typed IDs. |
| Q7 | What should Explorer consume? | Expose resolved ancestry, policy and origin from Architecture, or specify shared Ramani metadata with a wider dependency. Demonstrate default, explicit and legacy origins on the Financial example. |

## Ballot template

Append reviewer/model, date, overall assessment, Q1–Q7 choices with evidence and trade-offs, and missed risks. Preserve independent entries. Verify claims before tallying by question and reviewer. Record maintainer reasoning for dissent.

## Reviewer opinions
