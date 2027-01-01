# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: e283b4965b9845eda635a67c99501318ab95e82a..d5f565b1966bc8f4ba3e00c2a476f23ce788bfd4
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/platform/postgres/job-store-infrastructure.cs:215

Violation. Retry on a dead singleton job threw a unique violation when a newer job with the same singleton key was pending or leased. Fixed in 6cf9e2064: RetryAsync catches PostgresException only for SqlState UniqueViolation on constraint IX_jobs_singleton_key (the name matches the BackgroundJobs migration) and returns false. The ManageJob handler opens no transaction, so the failed statement leaves no aborted transaction behind. The page shows its own warning for a refused retry. job-queue-tests.cs retries a dead singleton while a newer one is pending and expects false, the dead row unchanged and one pending row.

### M2 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/jobs/pages/JobsPage.razor:66

Opportunity. The action button landed in the 'Next run' column for statuses without a third cell. Fixed in 6cf9e2064: the third span is always rendered, so the button is always the fourth grid item. evidence/admin-jobs-dead.png shows Retry aligned with Pause.

### M3 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/platform/postgres/job-store-infrastructure.cs:185

Opportunity. Finished jobs were listed oldest first with no time shown. Fixed in 6cf9e2064: JobRow carries FinishedAt, succeeded, cancelled and dead rows order by finished_at DESC then id, pending and leased keep next_run_at ascending, and the row shows 'Finished <UTC time>'. Dead_jobs_show_the_most_recent_finish_first covers the order.

### M4 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/jobs/pages/JobsPage.razor:31

Opportunity. The filter and rows showed raw database status values. Fixed in 6cf9e2064: one StatusLabel function supplies Pending, Running, Dead, Cancelled and Succeeded to the filter, the rows and the empty state. Wire values are unchanged.

## Reviewer notes

Reviewed the fix delta ed2e20bdd..6cf9e2064 and the code it reaches: the job store's retry, list, claim, cancel and complete statements, the singleton index name in the migration, the ListJobs and ManageJob contracts and handlers, the client state handlers, JobsPage and its CSS, and the two changed store tests. The catch filter is limited to the singleton constraint, so other database errors still surface. Every path that finishes a job sets finished_at, and every path back to pending clears it, so the new ordering and the Finished label agree with the stored data. JobRow is built only by the store query, so the added member breaks no caller. No check was weakened: the existing singleton test gained assertions. Product page check: on the Pending view the title, description, breadcrumb, filter, rows and the Cancel and Pause buttons match the content and line up. On the Dead view the refusal warning names both possible causes, the newest finish is first and Retry lines up with Pause. The recorded Results cover the fix with a build, 20 targeted tests, a browser check and an audit; template smoke was not recorded again after the fix. Conclusion: M1 to M4 are fixed, with no new findings.
