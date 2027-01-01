## Session
Fri Jan  1 22:25:06 UTC 2027
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2027-01-01T23:14:12Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session b84d10c1-8060-4754-be35-696c81e21d8f, max-turns 200, artifacts verdict.json — 2027-01-01T23:17:09Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-01T23:29:35Z

## Goal (implementer restatement)
Add `/admin/jobs` and the two job permission ids. The binding rules are `skills/tw-background-jobs`, Decision 5. Locate `rfc/rfc.md` with `find kanban -type f -path '*/728-rfc-durable-background-jobs-scheduling-distributed-locks/rfc/rfc.md'` (exactly one match). Do not re-open the ballot.

`admin.access` is the nav audience lock. It is not this page's policy. Do not add a single `admin.jobs` id. Do not add a template symbol. The page, the endpoint, and any hosted type that this page adds are `#if postgres`.
- Add `admin.jobs.read` and `admin.jobs.manage` to `PermissionIds`. Both are `admin.*`, so they join the protected core and the Administrator seed, with a `role_permissions` migration
- Page `/admin/jobs` lists rows by status and shows each schedule's next run. Read uses `admin.jobs.read`. Retry, cancel, and pause or resume use `admin.jobs.manage`
- Retry sets a `dead` row to `pending`, attempt 0, `next_run_at` now, and `cancel_requested` false. Pending cancel uses `WHERE status = 'pending'` and sets `cancelled` with no worker credentials. Leased cancel only sets `cancel_requested` `WHERE status = 'leased'` and does not change status or the claim token. Pause and resume apply to a schedule
- Tests: pending cancel does not change a leased row, and a leased cancel request does not overwrite `succeeded` when completion commits first. The racing-completion cases share the worker predicate 728-001 owns
- The page does not edit JSON, run arbitrary SQL, or delete history
- Do not add a queue-depth gauge, and do not select the job tables from `/alive` or `/api/health`
Counters and the execute span are 728-001. This page reads the rows those tasks store. It does not start a second worker.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
## Notes

- Fix pass for M1 through M4 retains the goal above. Cover a blocked singleton retry and recent finished jobs, align the action column and label queue states for operators.

- Located the single parent RFC in kanban/in-progress and followed the resolved Decision 5 in the RFC and skills/tw-background-jobs.
- The existing postgres template exclusion removes both jobs feature folders in generated apps without Postgres. The shared permission catalog follows the admin feedback precedent.
- Reused JobStore.CancelAsync and CompleteAsync for the race cases. The status observed on the page determines the cancellation predicate. The worker keeps ownership of a leased row.
- Used 50 rows per queue page, with explicit refresh and no timer. The example jobs and schedule in the screenshot were inserted into an ephemeral local database for the browser check.

## Results

Added `/admin/jobs` for inspecting the queue by status and seeing recurring schedules in UTC. The Administrator migration grants separate read and manage permissions. Operators can retry dead jobs, cancel pending jobs, request cancellation from a worker, and pause or resume schedules. Conditional updates preserve worker completions when a page is stale. Retry leaves a dead job untouched if a newer active job holds its singleton key. Finished jobs show their UTC completion time with the newest first. The queue labels leased jobs as Running and keeps actions aligned across statuses.

### Review disposition

- Disposition: clean after two rounds. Roster: general. Budget effort: 2.
- Final counts: 0 open, 4 fixed (1 bug, 2 suggestions, 1 nit), 0 wontfix.
- M1 singleton retry, M2 action column, M3 finished-job order and time, and M4 status labels were fixed in 6cf9e2064.
- Trail: `review/review-framework.md`, `review/round-1/merged.md` and `review/round-2/merged.md`.

### How to validate

- Smoke the Dead filter with two finished jobs and a newer Pending job sharing the latest dead job's singleton key. Select Retry for that dead job.
- Expect the newest finish first, Retry aligned with Pause, and a warning about the singleton key. Both the dead and pending rows should remain unchanged.
- Fix pass `./bin/dev build` passed with zero warnings and zero errors after correcting TWA0023 on the test variable.
- Fix pass `./bin/dev test tests/container-apps/web/web-infrastructure-tests/job-queue-tests.cs` passed all 20 Durable_jobs tests via the project runner (no standalone guard), including singleton refusal and newest-first ordering.

- Playwright CLI passed on a fresh Aspire database. Verified [Pending](evidence/admin-jobs.png), [Dead after a refused retry](evidence/admin-jobs-dead.png), and the Running empty state. Both Retry buttons and Pause had the same horizontal position. Postgres retained the dead job at attempt eight and the pending job at zero.
- Fix pass `ganda repo audit --fix` passed 49 checks with zero failures and five warnings about build settings, gitignore scope, TimeWarp.Mail release lookup, workflow settings and written paths.

#### Original implementation checks

- Smoke with `Postgres__UseDataVolume=false DcpPublisher__RandomizePorts=true ./bin/dev run`. Register the first passkey on a fresh database, open Jobs under Admin and select each status. Retry a dead row, cancel a pending row and pause then resume a schedule.
- Expect only matching jobs, with management controls gated by `admin.jobs.manage`. Retry returns a row to pending at attempt zero. Cancel removes the selected pending row from the pending view. Pause and resume preserve the scheduled instant.
- Playwright CLI passed with the Administrator passkey session. Verified cancel, pause, resume, status selection and retry against example rows and checked the resulting database state. See [the jobs page](evidence/admin-jobs.png) and [evidence notes](evidence/readme.md).
- `./bin/dev build` passed with 0 warnings and 0 errors.
- Ran `./bin/dev test source/container-apps/web/features/authorization/permission-ids-tests.cs tests/container-apps/web/web-infrastructure-tests/job-queue-tests.cs` in one invocation.
  - `permission-ids-tests.cs` passed all 8 runfile tests.
  - `job-queue-tests.cs` passed all 19 tests in the selected Durable_jobs class, including the cancellation predicates, retry and schedule controls. This is a project test file without the standalone JARIBU_MULTI guard.
- After SmokeDefault reported an undescribed Jobs tag, added the Postgres-only OpenAPI description and ran `./bin/dev test tests/container-apps/web/web-server-integration-tests/open-api-root-tags-tests.cs source/container-apps/web/features/hello/hello/hello-tests.cs`.
  - `open-api-root-tags-tests.cs` passed both project test classes (no standalone guard).
  - `hello-tests.cs` passed standalone, including the document request.
- The generated web tests then exposed a missing entry in the Role domain copy of the catalog. Added both ids in catalog order and ran `./bin/dev test tests/container-apps/web/web-infrastructure-tests/role-catalog-agreement-tests.cs source/container-apps/web/features/admin/roles/set-role-permissions/set-role-permissions-tests.cs`.
  - `role-catalog-agreement-tests.cs` passed in the project runner (no standalone guard).
  - `set-role-permissions-tests.cs` passed standalone, including protected-core coverage.
- `./bin/dev template-smoke` passed after the fixes. SmokeDefault passed the generated build, standalone tests and all 751 web, 14 API and 19 common tests. SmokeNoPostgres built successfully.
- `ganda repo audit --fix` passed with 49 checks, zero failures and five warnings (build settings, gitignore scope, TimeWarp.Mail release lookup, workflow settings and written paths).
