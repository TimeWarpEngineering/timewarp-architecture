# Evaluate follow-ups after the model-sourced Role pilot

## Description

After the Role pilot, evaluate the follow-ups task 580 deferred. Each is an evaluation with a
recommendation, not implementation; each recommendation that passes becomes its own task.

Source: task 580, `rfc/rfc.md` (RFC, ballots, Tally, **Steven's resolution** 2026-12-09, **Fold-in proposal**). Read those sections before starting.

- Operations in the model as generated partial signatures (Q2 (b)); needs untyped operations (G4)
  in Ramani.
- 3B: foundation `InMemoryAggregateStore` / `EfAggregateStore` base classes.
- 4C: generated structural invariants, together with a Ramani decision on invariant messages.
- FeedbackItem as the next model-sourced aggregate, and the first case for Ramani state machines.
- Identity package persistence from the model.

## Goal (implementer restatement)

Decide, after the Role pilot, which of the five follow-ups task 580 deferred are worth their own
task, and which stay as they are. Read the Role model that task 586 shipped, the generators that
emit it, and Ramani at the pinned `1.0.0-beta.29` before recommending anything.

- One note per item. Each note ends with a recommendation: file a task, or leave the code as it is.
- A recommendation that files a task is a brief Steven can approve: repo, title, scope, what it
  depends on, and what proof it must meet. This task does not file those tasks and does not
  implement them.
- The other notes say to leave the code, and they name the fact that makes a task the wrong next
  step.

Acceptance: five notes, and a proposed-task list that contains only the briefs that passed. No
production code changes.

## Checklist

- [x] One evaluation note per item with a recommendation
- [x] Proposed follow-up tasks listed for Steven to approve

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-09), task 580 fold-in
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2600c-4237-71b1-994f-d499d9f4bbbf, max-turns 500, Done — 2026-12-10T13:13:36Z
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a26321-1ea5-7f02-8340-1fb1f2ffe3a7, max-turns 500, Done — 2026-12-11T03:27:49Z

## Depends on

- 586

## Results

After the Role pilot, four of the five deferred follow-ups should stay as they are. The stores do
not share a base-class shape, structural invariants would give `«Column»` a second meaning for no
consumer, FeedbackItem's mapping and status rules sit outside the generator and outside Ramani's
state machines, and identity persistence stays hand-written in the host because Principal and
Credential are not aggregate roots. Two tasks should be filed, in order, and only after Steven
approves this list: untyped operations in Ramani (G4), then generated partial signatures for Role's
four operations so the class diagram shows them and a missing body fails the build. The notes are
`report/analysis.md`, `report/operations.md`, `report/store-bases.md`,
`report/structural-invariants.md`, `report/feedback-item.md`, and
`report/identity-persistence.md`. The briefs are in `report/analysis.md` under Recommendations.
Steven approved both on 2026-12-11. They are filed as timewarp-ramani 047 (untyped operations, G4) and timewarp-architecture 596 (Role operation signatures, blocked until Ramani 047 is released).

No product change: evaluation only. The deliverable is the notes under `report/` and the two filed tasks.

- `./bin/dev build`: PASS, 0 errors, 0 warnings, 119.8s.
- `./bin/dev test`: not run. No test file was added or edited, and no production type changed.
- `./bin/dev deps check`: not run. No package reference changed, and `./bin/dev --capabilities` has no `deps` command.
- No UI change, so no screenshot evidence.

### How to validate

Smoke: read `report/analysis.md` and the five notes it links.

Expect: `report/operations.md` recommends two tasks, Ramani G4 first and then Role's four partial
signatures, with the briefs in `report/analysis.md`. The other four notes recommend leaving the
code as it is: stores stay per aggregate, `Invariants` stays hand-written, FeedbackItem stays
hand-written and is not a state machine, and identity persistence stays in the host. No production
diff outside this kitchen.

## Blocked

2026-12-10: implement reported Done with no commits: no product diff beyond the merge base (kanban/ excluded); see /home/steve/.timewarp/ganda/walks/TimeWarpEngineering/timewarp-architecture/587/20261210t130154z/oracle-implement-20261210t130225483z.log. Commit the work, or write `No product change: <why>` under ## Results, then run ganda task work again

## Parked

2026-12-10 at implement: implement reported Done with no commits: no product diff beyond the merge base (kanban/ excluded); see /home/steve/.timewarp/ganda/walks/TimeWarpEngineering/timewarp-architecture/587/20261210t130154z/oracle-implement-20261210t130225483z.log. Commit the work, or write `No product change: <why>` under ## Results, then run ganda task work again

No failing command output.
