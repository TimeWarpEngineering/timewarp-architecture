# Add the admin jobs page

Lands-with: 728

## Description

Add `/admin/jobs` and the two job permission ids. The binding rules are `skills/tw-background-jobs`, Decision 5. Locate `rfc/rfc.md` with `find kanban -type f -path '*/728-rfc-durable-background-jobs-scheduling-distributed-locks/rfc/rfc.md'` (exactly one match). Do not re-open the ballot.

`admin.access` is the nav audience lock. It is not this page's policy. Do not add a single `admin.jobs` id. Do not add a template symbol. The page, the endpoint, and any hosted type that this page adds are `#if postgres`.

## Depends on

- 728-001
- 728-002

## Checklist

- [ ] Add `admin.jobs.read` and `admin.jobs.manage` to `PermissionIds`. Both are `admin.*`, so they join the protected core and the Administrator seed, with a `role_permissions` migration
- [ ] Page `/admin/jobs` lists rows by status and shows each schedule's next run. Read uses `admin.jobs.read`. Retry, cancel, and pause or resume use `admin.jobs.manage`
- [ ] Retry sets a `dead` row to `pending`, attempt 0, `next_run_at` now, and `cancel_requested` false. Pending cancel uses `WHERE status = 'pending'` and sets `cancelled` with no worker credentials. Leased cancel only sets `cancel_requested` `WHERE status = 'leased'` and does not change status or the claim token. Pause and resume apply to a schedule
- [ ] Tests: pending cancel does not change a leased row, and a leased cancel request does not overwrite `succeeded` when completion commits first. The racing-completion cases share the worker predicate 728-001 owns
- [ ] The page does not edit JSON, run arbitrary SQL, or delete history
- [ ] Do not add a queue-depth gauge, and do not select the job tables from `/alive` or `/api/health`

## Notes

Counters and the execute span are 728-001. This page reads the rows those tasks store. It does not start a second worker.
