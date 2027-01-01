# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: e283b4965b9845eda635a67c99501318ab95e82a..d5f565b1966bc8f4ba3e00c2a476f23ce788bfd4
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/postgres/job-store-infrastructure.cs:215

Violation. Retry on a dead singleton job threw a unique violation when a newer job with the same singleton key was pending or leased. Fixed in 6cf9e2064: RetryAsync catches PostgresException only for SqlState UniqueViolation on constraint IX_jobs_singleton_key (the name matches the BackgroundJobs migration) and returns false. The ManageJob handler opens no transaction, so the failed statement leaves no aborted transaction behind. The page shows its own warning for a refused retry. job-queue-tests.cs retries a dead singleton while a newer one is pending and expects false, the dead row unchanged and one pending row.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/jobs/pages/JobsPage.razor:66

Opportunity. The action button landed in the 'Next run' column for statuses without a third cell. Fixed in 6cf9e2064: the third span is always rendered, so the button is always the fourth grid item. evidence/admin-jobs-dead.png shows Retry aligned with Pause.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/postgres/job-store-infrastructure.cs:185

Opportunity. Finished jobs were listed oldest first with no time shown. Fixed in 6cf9e2064: JobRow carries FinishedAt, succeeded, cancelled and dead rows order by finished_at DESC then id, pending and leased keep next_run_at ascending, and the row shows 'Finished <UTC time>'. Dead_jobs_show_the_most_recent_finish_first covers the order.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/jobs/pages/JobsPage.razor:31

Opportunity. The filter and rows showed raw database status values. Fixed in 6cf9e2064: one StatusLabel function supplies Pending, Running, Dead, Cancelled and Succeeded to the filter, the rows and the empty state. Wire values are unchanged.

## Evidence

- admin-jobs.png
- admin-jobs-dead.png

## Reviewer summary

Round 2 reviewed the fix commit 6cf9e2064 (delta since ed2e20bdd) at HEAD d5f565b19. All four round 1 findings are fixed, and I found no new ones.

- M1: a retry blocked by a newer job with the same singleton key now returns a refused result with its own warning, and the dead row stays unchanged. A store test covers it.
- M2: every row now renders the third cell, so the action buttons line up. The Dead screenshot shows Retry in the same column as Pause.
- M3: finished jobs list newest first and show a UTC finish time. A store test covers the order.
- M4: statuses show as Pending, Running, Dead, Cancelled and Succeeded in the filter, the rows and the empty state.

The goal restatement still matches the task, so there is no misread to record. I opened both screenshots, and the page reads correctly as a product page.

I ran no build, test, audit or hook. The recorded fix-pass results cover a clean build, all 20 Durable_jobs tests, a browser check and the audit. Template smoke was recorded only before the fix pass. The fix adds no files, packages, feature flags or template symbols, so I left that to the PR gate. The branch is 14 commits behind master.

I added the review disposition (clean) to Results in work.md and left it unstaged for the host.
