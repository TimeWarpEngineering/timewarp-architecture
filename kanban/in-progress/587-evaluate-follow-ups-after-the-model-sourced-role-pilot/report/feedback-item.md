# FeedbackItem as the next model-sourced aggregate, and state machines

**Item:** FeedbackItem is the next aggregate to generate from a class model, and the first case
for Ramani state machines. The RFC's out-of-scope line said Role has no lifecycle and
FeedbackItem's status is that first candidate, with hand-written entry, exit, and do behaviors.

**Recommendation:** Leave FeedbackItem hand-written. Leave its status transitions as methods on
the aggregate. Do not file a state-machine task.

## The generator cannot emit this mapping

Task 586's proof was a clean `has-pending-model-changes`. FeedbackItem fails that bar on the
generator's first cut, before any behavior is considered.

The owned-part key is the owner id plus every value attribute
(`entity-type-configuration-emitter.cs`). `FeedbackActivity` is keyed by
`(FeedbackItemId, Sequence)` only. The other columns are payload. Optional attributes are
refused on a value object, because every attribute is part of that key, and `FeedbackActivity`
has optional `Body` and optional from/to status and severity.

The emitter converts only the entity's own `«Id»`. `OwnerPrincipalId` and
`AuthorPrincipalId` are other typed ids. It emits no `HasIndex`, no `HasDefaultValue`, and no
`HasConversion<string>()`. FeedbackItem's configuration has the owner index, the
`LastActivityAt` index, the `(Status, FiledAt)` index, `HasDefaultValue(Unset)` on severity,
and string storage for kind, status, and severity so a numeric reorder cannot change meaning.

`Activity` is a custom read (sorted by `Sequence`). `NavigationRead.Custom` could declare that
partial. The key, the indexes, the defaults, and the string enums are the part it cannot
declare. Generating the scalars and leaving the configuration hand-written would split one
mapping across a model and a file, which is the variation the pilot removed for Role.

The length constants are already one source. `FeedbackItem.MaxTitleLength` and the other
`Max*Length` constants live on the aggregate, and the EF configuration reads them. Role's
pilot removed a duplicated field name (`PermissionList` on both sides). FeedbackItem does not
have that duplication.

## Status is not a Ramani state machine

`CanChangeStatusTo` is true for every defined `FeedbackStatus` except `New` and the current
value. Completed and Declined reopen. There is no sparse transition table, and there is no
entry, exit, or do behavior. `ChangeStatus` records who and when and appends a
`FeedbackActivity`. The invariant then requires that `FeedbackStatus` equals that row's `To`.

Ramani's `Machine.Named<TState, TContext>` is a run-to-completion machine. The context is one
mutable object the machine owns. Guards are pure functions of context and signal. Entry, exit,
and do behaviors mutate the context. The host puts outside facts into the signal so a journal
can replay the step. That is the ganda claim machine, not an EF aggregate.

Putting FeedbackItem behind one would add a second owner of the status: the machine
configuration, the `FeedbackStatus` column, and the last activity row. The activity row is the
record the product keeps. The machine does not generate it.

`AgentHumanLink` is the smaller lifecycle in this repo: `Pending` to `Approved` or `Denied`,
and only from `Pending`. It is two methods and `EnsurePending`. It also has a filtered unique
index the generator does not emit. It is not a reason to start state machines, and it is not a
cleaner next model than FeedbackItem. Profile stays the hand-written exemplar by Decision 5.
No remaining aggregate root fits the first cut. The next model-sourced aggregate should be a
new one written to that cut, when one is being added, rather than a conversion of FeedbackItem.

## What would make this worth reopening

A generator that can key an owned part by a chosen attribute, store an enum as its name, and
emit an index, proven on a throwaway model with a clean pending-model check. That is a
generator task of its own, and FeedbackItem is the consumer only after it exists. This
evaluation does not file that generator task. Nothing in the product is blocked on it.

A state-machine case would be a type that has entry, exit, or do behavior, or a transition
table the diagram has to enforce. No aggregate in this repo is that type.
