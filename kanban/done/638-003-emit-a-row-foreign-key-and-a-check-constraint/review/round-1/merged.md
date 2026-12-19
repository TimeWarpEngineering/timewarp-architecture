# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 1f3416da733e318f61faf095f6ee54207a02280a..b5ebe9fa028133bcd3c71e86fc1ba3488e6e9e5d
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

No findings.

## Reviewer summary

I reviewed round 1 of task 638-003 at effort 1 with one general reviewer. The scope was implementation commit 757f7bd86 and kanban land commit b5ebe9fa0. I found no issues, so the disposition is clean.

What changed:
- **Profile.** The domain profile (`domain-profile-model.cs`, the one source the timewarp-identity copy compiles from) adds `RowForeignKey(Principal, DeleteBehavior)` with a nested `DeleteBehavior` enum (Cascade, Restrict, NoAction), and `CheckConstraint(Name, Sql)`.
- **Validation.**
  - `DomainClassReader` accepts `RowForeignKey` only on a «Row». It accepts `CheckConstraint` only on a row or aggregate root, with a non-blank name and SQL. Each is allowed once per class.
  - `DomainModelReader` checks that the principal is another row or aggregate root in the same model and that the key types match in order.
  - Errors stop emission (the `errors.Count > 0` gate in `DomainModelReader`), so the emitter's `.First` lookup cannot throw on a missing principal.
- **Emitted configuration.**
  - The check goes inside `ToTable(TableName[, SchemaName], table => table.HasCheckConstraint(...))`, written as escaped C# string literals. This matches the existing CreditBalance configuration and its migration snapshot.
  - Rows get `HasOne<Principal>().WithOne().HasForeignKey<Row>(key).IsRequired().OnDelete(DeleteBehavior.X)`, with no navigations. This matches the ProfileAvatar consumer shape. `IsRequired()` adds nothing at runtime because the foreign key is the primary key, but it states the requirement.
  - Output for models that use neither facet is byte-identical, so the Roles golden does not change.
- **Tests.** New tests check the generated text for both consumers (ProfileAvatar and CreditBalance), check that no navigation appears on either side, and check that a missing principal, a key-type mismatch and a blank check name are refused.
- **Skill.** `tw-aggregate-pattern` documents both facets and drops check constraints from *Not expressible*.

The implementer's restatement matches `task.md`, so there is no misread. Every checklist item is ticked. The recorded `## Results` cover `dev build`, a targeted test run, `dev lint-skills` and `ganda repo audit`. I ran no gates. Porting the consumers is left to 638-008 and 638-010, as the task notes say.

I added a review-disposition note to `## Results` in `work.md` and left it unstaged for the host.

There are two minor test gaps, neither raised as a finding: `RowForeignKey` on a non-row is not refused in a test (the code refuses it), and there is no check-constraint test on an aggregate root.
