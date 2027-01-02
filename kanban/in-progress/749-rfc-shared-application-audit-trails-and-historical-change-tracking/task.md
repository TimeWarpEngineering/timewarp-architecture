# RFC: Shared application audit trails and historical change tracking

## Description

TimeWarp Financial needs to answer who changed a record, on whose behalf, when, why, and what was true before and after. Decide what Architecture should supply to generated applications and what the application must own. Use Financial as the first design case. A durable business audit trail must remain usable when diagnostic telemetry is sampled or expires.

## Evidence and scenarios

Read Financial 016 (domain model, including open PR #60) and 019 (posting-rule persistence) as requirements. Distinguish proposed work from shipped behavior. Walk through an agent changing a posting rule on behalf of a human, posting and reversing a journal entry without rewriting the original, and closing or locking a fiscal period. Show how an authorized reviewer reconstructs the sequence and identifies the rule version and source document. Include a rejected attempt, a rolled-back transaction and a retried background job.

Reconcile Architecture 468 §2.6 item 4 (authorization audit design), 678 (retain original principal IDs after merges), 114 (EF interceptor survey), 730 (View As), 737 (mailboxes), 728 (durable jobs) and 729 (tenant boundaries). Verify actual implementations and gaps in identity, delegation, account locks, chat settings, EF persistence and generated apps. Include one non-financial example such as a role grant. Keep accounting rules in Financial.

## Decisions for the ballot

1. **Capture.** Compare EF Core SaveChanges interceptors, PostgreSQL triggers, explicit application or domain events, event sourcing and hybrids. Show coverage of tracked writes, bulk operations, raw SQL, background work and failed attempts. Compare operational cost, schema evolution and the ability to capture business intent.
2. **Consistency and history.** Compare append-only storage, tamper-evident options and reconstruction from events or snapshots. Define transaction boundaries, ordering, retries, deduplication, failure behavior, and how corrections reference originals. Distinguish evidence of an attempt from a committed change.
3. **Attribution.** Specify the minimum event fields and their authoritative sources. Include original actor, represented principal, delegation, tenant, action, target and version, UTC time, reason, outcome, correlation, and safe before/after values. Preserve historical IDs through merges and resolve successors for display.
4. **Access and lifecycle.** Define permissions for history, search, as-of reconstruction and export. Address tenant isolation, redaction before persistence, sensitive values, retention, deletion, and who can verify integrity. Reconcile 468's permanent-retention proposal with configurable application policy. Flag open policy questions.
5. **Adoption.** Recommend the smallest reusable design, integration with existing generators and template flags, PostgreSQL and no-Postgres behavior, migration of existing apps, and a Financial pilot. Identify decisions that matter before Financial 019 proceeds and how to test them.

## Checklist

- [x] Write `rfc/rfc.md` under this task using `tw-rfc-ballot`. Provide a source-linked evidence matrix, scenario traces, decision options, trade-offs, author recommendations and explicit non-goals. Separate invariants from open choices.
- [x] Collect independent ballots including a reviewer challenging the preferred design. Verify factual claims, tally each decision and record dissent, rationale and unresolved owner decisions.
- [x] Fold accepted design decisions into authoritative Architecture guidance on this task. Record any deferrals. Reserve implementation children only for concrete work using `ganda kanban reserve --parent 749 --title "..."`. Use strict task IDs in dependency lists.
- [x] Record the tally, adopted guidance, rollout order, acceptance tests and risks in `work.md`. Keep this run to research, decisions and design guidance. Leave runtime implementation, migrations and changes to Financial for subsequent tasks.

## Session

- Created: 01a2cf86-b9df-7081-8162-2f6af60501ff (2027-01-02)
