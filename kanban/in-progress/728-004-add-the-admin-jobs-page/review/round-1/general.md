# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 5b4602cc61c9391b4d39d31633576bacf66ddc08..e283b4965b9845eda635a67c99501318ab95e82a
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/container-apps/web/platform/postgres/job-store-infrastructure.cs:205

Violation. Retry can throw instead of returning a result. Trigger: a job enqueued with a singleton key goes dead, a newer job with the same key is enqueued (skills/tw-background-jobs says a dead row does not block the next enqueue, and Duplicate_preserves_domain_commit_and_dead_releases_singleton proves it), then an operator clicks Retry on the dead row while the newer one is pending or leased. No product code passes a singleton key yet; the store API and its test do. The UPDATE sets status = 'pending', so the row enters the partial unique index IX_jobs_singleton_key (singleton_key IS NOT NULL AND status IN ('pending','leased')) and Postgres raises 23505. Nothing in ApplyAsync, TransitionAsync or the ManageJob handler catches it. Impact: the request fails as an unhandled server error and the operator is not told that another job already holds the singleton. Fix: treat the collision as a refused transition, by catching PostgresException with SqlState 23505 on the retry statement and returning false (a NOT EXISTS predicate alone still races a concurrent enqueue). The 'row has changed' warning does not fit this case, so give it its own reason or wording. Recurrence: a job-queue-tests.cs case that retries a dead singleton while a newer one is pending, and expects no throw and the dead row unchanged.

### M2 — Severity: suggestion — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/jobs/pages/JobsPage.razor:56

Opportunity. The action button lands in the wrong column for every status except pending and cancel-requested rows. Trigger: select dead (Retry) or leased (Cancel). .job-row is a four-column grid, but the third span is rendered only for pending rows or rows with CancelRequested, and AuthorizeView adds no wrapper element (confirmed in the generated Razor output). The button therefore auto-places into the 1.5fr 'Next run' column and the 6rem action column stays empty. Impact: Retry, the main control on the dead view, does not line up with the schedule rows below it or with the pending view. The evidence screenshot shows only pending, so it does not reveal this. Fix: always render the third cell (see M3 for its content), or pin the button to the last column with a wrapper. Recurrence: add a screenshot of the dead view to evidence/.

### M3 — Severity: suggestion — Status: open

- Location: source/container-apps/web/platform/postgres/job-store-infrastructure.cs:185

Opportunity. Finished jobs are listed oldest first with no time shown. Trigger: more than 50 succeeded, cancelled or dead rows, which are kept 14 or 30 days. ListAsync orders every status by next_run_at ascending, so page 1 holds the oldest rows and the latest failure is on the last page. JobRow has no finished_at, and the page prints a time only for pending rows, although its description says 'All times are UTC'. Impact: an operator opening dead cannot see when a job died or find the most recent failure without paging to the end. RFC 728 Decision 5 describes the page as listing recent rows by status. Fix: return finished_at in JobRow, order succeeded, cancelled and dead by finished_at DESC, id, keep next_run_at ascending for pending and leased, and show 'Finished <time>' in the third cell, which also fills the gap in M2. Recurrence: a store test with two dead rows that expects the newer one first.

### M4 — Severity: nit — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/jobs/pages/JobsPage.razor:41

Opportunity. The status filter and the rows show raw database values. Trigger: open the page; admin-jobs.png shows 'pending' in the select and 'pending · Attempt 0' in each row, while the Feedback review page shows capitalized status names. 'leased' is also a storage term, not an operator's word. Impact: the page reads as unfinished beside the other admin pages. Fix: pass a label function to FilterSelect OptionText and use it in the row and in the empty-state text (for example Pending, Running, Dead, Cancelled, Succeeded), and keep the wire values unchanged. Recurrence: none needed beyond the single label function.

## Reviewer notes

Reviewed the product diff against task.md, the goal restatement, skills/tw-background-jobs (Queue and Admin sections) and RFC 728 Decision 5.

Permissions: admin.jobs.read and admin.jobs.manage are in PermissionIds, the Role domain catalog, the Administrator seed, the migration and the model snapshot. The page and the list endpoint use the read policy. The manage endpoint and the page's buttons use the manage policy. No admin.jobs id and no template symbol were added.

Packaging: both jobs feature folders are excluded when postgres is off, and the added global usings in web-infrastructure and web-spa, the state JSON entries and the OpenAPI tag sit inside postgres regions. The web-infrastructure-tests project is excluded as a whole.

Transitions: pending cancel and leased cancel reuse the 728-001 statements with the required status predicates. Retry resets status, attempt, next_run_at, finished_at and cancel_requested on dead rows only. Pause and resume touch only the selected schedule and leave its deadline alone. Each change wakes the local worker. The tests cover pending cancel against a leased row, leased cancel after a success, retry, and pause and resume. The gap is the singleton index on retry (M1).

Limits: in the diff I saw no JSON editing, no operator-supplied SQL, no history delete, no gauge and no health-check query.

Page: in the screenshot the title, breadcrumb, nav entry and two cards match the content, and the pending rows and the schedule row line up. The dead and leased layout (M2), the order and missing times of finished jobs (M3) and the raw status labels (M4) need work.

Record: Results and How to validate cover build, targeted tests, template smoke, audit and a browser check. I ran none of those gates.
