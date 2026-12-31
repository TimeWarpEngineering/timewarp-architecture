# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 0680dcdec38bcf84c762d4d38b1b358a6aa7eedb..3c7e3fb9089c828bf8a96e742493abb4f40eff8e
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter-tree.cs:46

Opportunity. The immediate AFTER ROW path check can reject a valid parent and child swap made in one tracked save, depending on which UPDATE runs first. Fixed with option (b) from round 1: the check stays immediate, and ownership-and-deletion.md:39-43 documents saving the child's move first and then the parent's in one transaction, with the 23514 failure of a single save. Inversion_Should_CommitWithLowerParentId and Inversion_Should_CommitWithHigherParentId in recursive-ownership-tests.cs cover both id orders and assert owners and versions from a fresh context.

### M2 — Severity: nit — Status: fixed

- Location: skills/tw-aggregate-pattern/references/ownership-and-deletion.md:19

Opportunity, documentation drift. Text beside the change stated the old ownership rules. All five parts are fixed: the aggregation row covers the exclusive 0..1 pair; the guard paragraph covers the mutex table and the recursive triggers; the entity-type-configuration-emitter.cs Design region and the generated header now say ownership guards; the domain-model-emitter.cs and ownership-graph-checks.cs Design regions describe MoveTo and the exclusive owner pair; and the rollback function and mutex table names are double-quoted.

## Reviewer notes

Reviewed the fix delta 0680dcdec..3c7e3fb90: the ownership reference, three generator files and the recursive ownership tests, plus the surrounding trigger emitter, MoveTo emitter, folder fixture and the recorded Results. M1 is fixed: the documented child-first sequence matches how the immediate trigger behaves, because the child reaches the container before the parent is placed under it, so no intermediate state has a cycle. The two tests pick the parent by database id order, so they cover both orders, and the expected versions (2 for the promoted child, 1 for the former parent) match the saves made. M2 is fixed in all five places, and the new text agrees with the emitted SQL, including the quoted names. The generator change is limited to Design comments and one header label, and a search found no golden, test or skill that still uses the old label. No check was weakened. The recorded gates cover the delta. No new findings.
