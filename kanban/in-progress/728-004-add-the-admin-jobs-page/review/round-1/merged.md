# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 5b4602cc61c9391b4d39d31633576bacf66ddc08..e283b4965b9845eda635a67c99501318ab95e82a
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/platform/postgres/job-store-infrastructure.cs:205

Violation. Retry can throw instead of returning a result. Trigger: a job enqueued with a singleton key goes dead, a newer job with the same key is enqueued (skills/tw-background-jobs says a dead row does not block the next enqueue, and Duplicate_preserves_domain_commit_and_dead_releases_singleton proves it), then an operator clicks Retry on the dead row while the newer one is pending or leased. No product code passes a singleton key yet; the store API and its test do. The UPDATE sets status = 'pending', so the row enters the partial unique index IX_jobs_singleton_key (singleton_key IS NOT NULL AND status IN ('pending','leased')) and Postgres raises 23505. Nothing in ApplyAsync, TransitionAsync or the ManageJob handler catches it. Impact: the request fails as an unhandled server error and the operator is not told that another job already holds the singleton. Fix: treat the collision as a refused transition, by catching PostgresException with SqlState 23505 on the retry statement and returning false (a NOT EXISTS predicate alone still races a concurrent enqueue). The 'row has changed' warning does not fit this case, so give it its own reason or wording. Recurrence: a job-queue-tests.cs case that retries a dead singleton while a newer one is pending, and expects no throw and the dead row unchanged.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/jobs/pages/JobsPage.razor:56

Opportunity. The action button lands in the wrong column for every status except pending and cancel-requested rows. Trigger: select dead (Retry) or leased (Cancel). .job-row is a four-column grid, but the third span is rendered only for pending rows or rows with CancelRequested, and AuthorizeView adds no wrapper element (confirmed in the generated Razor output). The button therefore auto-places into the 1.5fr 'Next run' column and the 6rem action column stays empty. Impact: Retry, the main control on the dead view, does not line up with the schedule rows below it or with the pending view. The evidence screenshot shows only pending, so it does not reveal this. Fix: always render the third cell (see M3 for its content), or pin the button to the last column with a wrapper. Recurrence: add a screenshot of the dead view to evidence/.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/platform/postgres/job-store-infrastructure.cs:185

Opportunity. Finished jobs are listed oldest first with no time shown. Trigger: more than 50 succeeded, cancelled or dead rows, which are kept 14 or 30 days. ListAsync orders every status by next_run_at ascending, so page 1 holds the oldest rows and the latest failure is on the last page. JobRow has no finished_at, and the page prints a time only for pending rows, although its description says 'All times are UTC'. Impact: an operator opening dead cannot see when a job died or find the most recent failure without paging to the end. RFC 728 Decision 5 describes the page as listing recent rows by status. Fix: return finished_at in JobRow, order succeeded, cancelled and dead by finished_at DESC, id, keep next_run_at ascending for pending and leased, and show 'Finished <time>' in the third cell, which also fills the gap in M2. Recurrence: a store test with two dead rows that expects the newer one first.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/jobs/pages/JobsPage.razor:41

Opportunity. The status filter and the rows show raw database values. Trigger: open the page; admin-jobs.png shows 'pending' in the select and 'pending · Attempt 0' in each row, while the Feedback review page shows capitalized status names. 'leased' is also a storage term, not an operator's word. Impact: the page reads as unfinished beside the other admin pages. Fix: pass a label function to FilterSelect OptionText and use it in the row and in the empty-state text (for example Pending, Running, Dead, Cancelled, Succeeded), and keep the wire values unchanged. Recurrence: none needed beyond the single label function.

## Evidence

- admin-jobs.png

## Reviewer summary

Round 1 review of task 728-004 at e283b4965. The change meets the spec on permissions, seed and migration, policies, template exclusion, and the guarded cancel, pause and resume SQL. The goal restatement matches the task, so there is no misread to record.

Four findings are open:
- M1 (bug): Retry on a dead singleton job throws a unique violation when a newer job with the same singleton key is pending or leased.
- M2 (suggestion): rows with no third cell (dead, succeeded, cancelled, leased) put the action button in the "Next run" column.
- M3 (suggestion): finished jobs are listed oldest first and show no time.
- M4 (nit): raw lowercase status values are shown as labels.

I ran no build, test, audit or hook. This review rests on the diff, the generated Razor output, the earlier migration, the recorded Results and the screenshot. The recorded Results cover build, targeted tests, template smoke and audit, but no recorded test covers the singleton retry case. The screenshot shows only the pending view, so M2 comes from the markup and CSS, not from a rendered dead or leased row. The branch was 13 commits behind master. The changed files I saw in master's diff do not overlap the jobs code, and master's newest listed migration is still RecurringSchedules.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
