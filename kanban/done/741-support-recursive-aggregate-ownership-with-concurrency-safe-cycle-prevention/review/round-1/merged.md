# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 8cc8bc2ea4b6cde0d4f1f41672f36caabf3c29e4..0680dcdec38bcf84c762d4d38b1b358a6aa7eedb
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter-tree.cs:46

Opportunity. validate_path is a plain AFTER ROW trigger, so it checks the path after every statement, not the state the transaction commits. Trigger (produced by an ordinary tracked save): folder A is top level and B is under A. The caller runs B.MoveTo(container, null) and A.MoveTo(null, B.Id), then calls SaveChanges once. EF sends one UPDATE per folder. If A's UPDATE runs first, A and B briefly form a cycle and the save fails with 23514 'ownership path has no root', although the final state is valid. Impact: the save fails safely, but whether a valid inversion works depends on statement order. Neither the skill nor a test mentions it. Evidence: one targeted command, psql in a throwaway postgres:18.6 container with a hand-reduced copy of the emitted trigger SQL, run to check this one suspicion. Parent-first failed; child-first succeeded. Not run through EF: I expect EF to order these updates by key, because neither row's principal key changes, so random folder ids would decide the outcome. Fix, either one: (a) emit CREATE CONSTRAINT TRIGGER validate_path ... DEFERRABLE INITIALLY DEFERRED, which stays serialized because the mutex row is held until the transaction ends, and update the race tests and the skill because the rejection then surfaces at commit; or (b) keep the immediate check and state in the skill's recursive section that an inversion must save the child's move first, then the parent's, in one transaction. Recurrence: a PostgreSQL test in recursive-ownership-tests.cs that inverts a parent and child and asserts the chosen behavior for both id orders.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: skills/tw-aggregate-pattern/references/ownership-and-deletion.md:19

Opportunity, documentation drift. Text beside the change still states the old rules. (1) The matrix's aggregation row says part-to-whole is exactly 1 with a required {Owner}Id, and does not mention the paired 0..1 recursive shape. (2) The paragraph starting 'A strict model emits {Model}OwnershipGuards' in the same file says the type holds one BEFORE UPDATE trigger per composition owner column, but a recursive model also gets the mutex table and two triggers. (3) The Design region of entity-type-configuration-emitter.cs says only a strict model with an owned collection emits OwnershipGuards, and EmitGuards labels the generated file 'composition owner guards' even for the folders model, which has no composition. (4) The Design regions of domain-model-emitter.cs and ownership-graph-checks.cs do not mention the generated MoveTo or the exclusive owner pair. (5) The new rollback text writes Folder_validate_path() and Folder_serialize_ownership() without double quotes; PostgreSQL folds unquoted names to lower case, so a DROP FUNCTION copied from it would not find them. The task 735 section quotes its names. Trigger: a reader or agent following the table, the Design region or the rollback steps. Impact: wrong model guidance and a failing rollback statement. Fix: add the recursive exception to the table row and the guard paragraph, update the three Design regions and the header label, and quote the function and mutex table names. Recurrence: none by tool; this is prose that must be edited with the generator.

## Reviewer summary

Round 1 review of task 741 at 0680dcdec. The recursive ownership design is sound. A per-table mutex row is taken in a BEFORE STATEMENT trigger, and an AFTER ROW trigger then walks the path to a root. An exclusive owner check and two Restrict foreign keys back this up. I found no way for a cycle, a missing owner or a double owner to be committed, and composition, association and nonrecursive models keep their earlier behavior.

Two findings are open:
- M1 (suggestion): the path trigger fires after each statement. Swapping a parent and child in one tracked save can therefore be rejected, depending on which UPDATE runs first. It fails safely, but the skill does not document it and no test covers it.
- M2 (nit): the skill's matrix table and guard paragraph, plus some Design regions, still state the rules from before this change.

I ran no build, test suite or audit. I ran one targeted check for M1 in a throwaway postgres:18.6 container, using a hand-reduced copy of the emitted trigger SQL. Updating the parent first failed with 'ownership path has no root'; updating the child first succeeded. That EF can choose the failing order comes from my knowledge of its command sorting; I did not run it through EF.

The recorded Results cover the change: build, 23 generator tests, 5 recursive PostgreSQL tests, 13 delete tests, 4 composition tests, template smoke, skill lint and audit. The implementer goal matches the task, so I recorded no misread. I added a short Review note to work.md; the disposition waits for the fix pass.

## Reviewer detail

fix pass needed for open findings M1, M2
