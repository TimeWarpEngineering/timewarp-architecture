# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 8cc8bc2ea4b6cde0d4f1f41672f36caabf3c29e4..0680dcdec38bcf84c762d4d38b1b358a6aa7eedb
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter-tree.cs:46

Opportunity. validate_path is a plain AFTER ROW trigger, so it checks the path after every statement, not the state the transaction commits. Trigger (produced by an ordinary tracked save): folder A is top level and B is under A. The caller runs B.MoveTo(container, null) and A.MoveTo(null, B.Id), then calls SaveChanges once. EF sends one UPDATE per folder. If A's UPDATE runs first, A and B briefly form a cycle and the save fails with 23514 'ownership path has no root', although the final state is valid. Impact: the save fails safely, but whether a valid inversion works depends on statement order. Neither the skill nor a test mentions it. Evidence: one targeted command, psql in a throwaway postgres:18.6 container with a hand-reduced copy of the emitted trigger SQL, run to check this one suspicion. Parent-first failed; child-first succeeded. Not run through EF: I expect EF to order these updates by key, because neither row's principal key changes, so random folder ids would decide the outcome. Fix, either one: (a) emit CREATE CONSTRAINT TRIGGER validate_path ... DEFERRABLE INITIALLY DEFERRED, which stays serialized because the mutex row is held until the transaction ends, and update the race tests and the skill because the rejection then surfaces at commit; or (b) keep the immediate check and state in the skill's recursive section that an inversion must save the child's move first, then the parent's, in one transaction. Recurrence: a PostgreSQL test in recursive-ownership-tests.cs that inverts a parent and child and asserts the chosen behavior for both id orders.

### M2 — Severity: nit — Status: open

- Location: skills/tw-aggregate-pattern/references/ownership-and-deletion.md:19

Opportunity, documentation drift. Text beside the change still states the old rules. (1) The matrix's aggregation row says part-to-whole is exactly 1 with a required {Owner}Id, and does not mention the paired 0..1 recursive shape. (2) The paragraph starting 'A strict model emits {Model}OwnershipGuards' in the same file says the type holds one BEFORE UPDATE trigger per composition owner column, but a recursive model also gets the mutex table and two triggers. (3) The Design region of entity-type-configuration-emitter.cs says only a strict model with an owned collection emits OwnershipGuards, and EmitGuards labels the generated file 'composition owner guards' even for the folders model, which has no composition. (4) The Design regions of domain-model-emitter.cs and ownership-graph-checks.cs do not mention the generated MoveTo or the exclusive owner pair. (5) The new rollback text writes Folder_validate_path() and Folder_serialize_ownership() without double quotes; PostgreSQL folds unquoted names to lower case, so a DROP FUNCTION copied from it would not find them. The task 735 section quotes its names. Trigger: a reader or agent following the table, the Design region or the rollback steps. Impact: wrong model guidance and a failing rollback statement. Fix: add the recursive exception to the table row and the guard paragraph, update the three Design regions and the header label, and quote the function and mutex table names. Recurrence: none by tool; this is prose that must be edited with the generator.

## Reviewer notes

Reviewed the full diff against the task and the implementer goal: the ownership graph reader and checks, the domain and EF emitters, the new tree guard SQL, the folders teaching fixture, the generator and PostgreSQL tests, the skill text, and the recorded Results. Also read AggregateDbContext, because it runs invariants and advances versions on save.

Model rules: a 0..1 aggregation is accepted only as a pair of one application root and one same-type parent, with no other owner. A lone optional owner, a container that is not an application root, a mixed pair, same-type composition and a same-type owner of multiplicity 1 are all refused with TWE022. Plain self-associations do not enter this path. A ParentId name clash is caught by the existing collision check.

PostgreSQL guards: the mutex UPDATE runs before the statement locks any folder row and is held to transaction end, so hierarchy writes are serialized. At Read Committed the volatile trigger takes a fresh snapshot after the wait, so it sees the committed ancestry. At stronger isolation a stale mutex update aborts. UNION ends the walk on a cycle. Checking only the changed rows is enough, because every descendant's path runs through them. Deletes are held by Restrict. This meets the task's 'equivalent serialization' alternative, so having no retries is acceptable.

Tests: the races confirm that the second backend is really blocked before the first commits, then check owners and versions from a fresh context. Opposing moves, move against deletion, independent moves, a 48-level path, a cyclic batch insert and direct SQL violations are covered. No check was weakened; the changed same-type message follows the intended rule change.

Conclusion: no correctness bug. One suggestion on the per-statement path check during a parent and child inversion (M1) and one nit on stale skill and Design text (M2).
