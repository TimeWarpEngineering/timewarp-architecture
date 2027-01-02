# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: eee67565524a0909126a5bd0578488bc28fb6766..b8aa1e20f370885f4e7c111617e3ae93bf8e4fb4
- Round: 1
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 4 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/749-rfc-shared-application-audit-trails-and-historical-change-tracking/rfc/rfc.md:143

Violation. Concurrent transactions can allocate identity values and begin in one order, then commit in the opposite order. PostgreSQL now() reflects transaction start and an identity records allocation order. Neither establishes the commit order promised by scenario 3. Define the supported ordering and as-of semantics in the resolution and skill, using aggregate versions or serialized target writes where applicable. Add an acceptance case with overlapping transactions that commit in reverse order.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: skills/tw-audit-trail/SKILL.md:62

Violation. Task 749 explicitly requires correlation, but the adopted row and 749-001 omit it. A request that commits a change and enqueues a job cannot be linked to the later worker effect by the proposed fields once the job is pruned. The web host already calls AddServiceDefaults in program.cs:184, and service-defaults-extensions.cs:99–104 configures ASP.NET Core tracing. Define a server-controlled correlation source and fallback independent of telemetry retention, propagate it through enqueue, and add a request-to-worker correlation acceptance test. Keep causation distinct.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: skills/tw-audit-trail/SKILL.md:74

Violation. Decision 4 requires explicit permissions for history, search, as-of reconstruction and export. The adopted guidance covers general read and export but leaves search and reconstruction unspecified. Reconstruction joins the trail to Financial entries and source documents, so the permission to read audit metadata alone does not settle access to those records. Define the permission and tenant boundary for each operation, including domain-record access, and specify denied-access and cross-tenant acceptance cases.

### M4 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/749-rfc-shared-application-audit-trails-and-historical-change-tracking/rfc/rfc.md:231

Violation. Decision 5 requires a Financial pilot and how to test the decisions that matter before 019. The test list covers Architecture's port, roles and jobs but never checks the Financial rule-replacement constraint. Document the 019 acceptance check that no persisted event references the mutable rule, then specify a pilot that posts under revision A, replaces the rule with B, and reconstructs and reverses the original using A and its source-document hash. Keep implementation in Financial.

### M5 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/to-do/749-003-copy-the-caller-onto-a-durable-job-at-enqueue/task.md:12

Opportunity. The schedule exception requires a named schedule id as causation, but the child describes only EnqueueAsync. JobStore's schedule path at job-store-infrastructure.cs:99–102 independently copies the schedule payload and generates a fresh job id. JobLease does not carry a schedule id. Specify how scheduled dispatch preserves trusted schedule identity, or explicitly defer scheduled audit writes. Add a scheduled-dispatch acceptance case distinguishing the schedule id from the job id.

### M6 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/749-rfc-shared-application-audit-trails-and-historical-change-tracking/work.md:65

Opportunity. The recorded smoke command checks for the RFC under kanban/to-do, but the reviewed task and RFC are under kanban/in-progress. The command therefore fails on this branch. Use a location-independent task-folder lookup or a kitchen-relative path, and correct the RFC's Host reference so the validation remains usable after the task moves.

## Reviewer summary

Reviewed the RFC, three ballots, adopted guidance, implementation children, and recorded validation against task 749. Four bugs and two suggestions remain open. The recorded build, skill lint, and audit passed. I did not rerun those gates. I recorded the review disposition and the access-requirement misread in work.md, leaving it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6
