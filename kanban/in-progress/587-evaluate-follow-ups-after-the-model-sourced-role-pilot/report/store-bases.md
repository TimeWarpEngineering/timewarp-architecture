# 3B: foundation store base classes

**Item:** `InMemoryAggregateStore<TRoot, TId>` and `EfAggregateStore<TRoot, TId>` in foundation,
with hooks for `Copy`, `ApplyUpdate`, and seed. Decision 3B. The RFC called it a library change
that would also serve Profile and FeedbackItem, and said to file it only if the pilot passed.

**Recommendation:** Leave the stores as they are. The pilot passed, and it showed that the
common half is not a base class.

## What is actually shared

`IRoleStore` and `IProfileStore` both have `FindAsync`, `FindManyAsync`, `AddAsync`, and
`UpdateAsync`. That is where the likeness ends.

| | Role | Profile | FeedbackItem |
|---|---|---|---|
| In-memory store | Yes. Copies through `Create`, `SetPermissions`, `SetAgentScopes` on every read and write. Seeds four product roles. | Yes. Stores the caller's instance. No copy, no seed. | None. Task 522 removed it. Filings are kept, and the slice compiles only with postgres. |
| `UpdateAsync` | `Task`. Load tracked, replay `UpdateDetails`, `SetPermissions`, `SetAgentScopes`, save. | `Task`. Load tracked, replay `Rename`, `SetEmail`, `SetLanguage`, `SetRegion`, `SetTheme`, and `EnableNotifications` or `DisableNotifications`. | `Task<bool>`. Attach the detached item, mark status, severity, and `LastActivityAt` modified, insert activity rows whose sequence is above the stored max. `false` on a concurrency conflict. |
| `RemoveAsync` | Load tracked, `EnsureRemovable`, remove. | No remove. | `ExecuteDelete`. It exists to roll back a filing whose attachments failed. |
| Extra reads | `ListAsync`. | `SearchAsync` (case-insensitive contains). | `ListByOwnerAsync`, `ListAllAsync` (filter, sort, page). |

A base class with `Copy`, `ApplyUpdate`, and seed hooks would still leave each of those
methods in the derived type. Decision 3A already rejected generating the stores for that
reason: the variable part is the aggregate. Moving the same hooks from a generated partial
into a foundation base does not remove them.

Role's copy rule is the one the in-memory store exists to protect ("a snapshot can never hold
state the aggregate would refuse"). Profile's store does not have that rule. One base would
have to make Profile start copying, or Role stop copying. Either change is a behavior change
the pilot was not allowed to make, and neither falls out of the model.

## The repeated unique-violation check

Nine EF stores each have a private `IsUniqueViolation`. Role and Profile walk the exception
chain for `23505` or `unique`. Feedback reads only `InnerException` for `23505` or
`duplicate key`. A shared helper would have to choose one of those and re-prove every store.
No failing test is asking for that, and it is not the base class 3B described. Leave the
copies.

## What would make this worth reopening

A third aggregate whose in-memory store and EF store match Role's snapshot and replay rules
line for line, with the only difference being which mutations `ApplyUpdate` calls. That
aggregate does not exist. FeedbackItem's update path is the counterexample, and Profile's
in-memory path is the other one.
