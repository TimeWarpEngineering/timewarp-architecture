# Work

## Goal (implementer restatement)

Define how Architecture generates domain operations and EF mappings from the UML domain model.

- Use Tenant owning Orders, Order composing Lines and Order referencing Customer as the smallest example.
- Give Customer its own path to the application.
- Keep all changes in Architecture.
- Document the Ramani contract and validate the design against a Financial example without editing either repository.
- The settled matrix stays fixed. Composition is exclusive lifetime ownership with cascade and no reparent. Aggregation is organizational ownership with Restrict, and owner deletion waits for explicit child deletion or atomic reassignment. A plain association has no ownership and uses NoAction. A typed id without a line infers neither ownership nor an FK policy.
- Resolve Q1–Q7 in rfc/rfc.md. Record evidence, reviewer tally, dissent and decision rationale.
- Specify valid and rejected models with expected diagnostics for missing or ambiguous owners, reversed roles, self-links, multi-hop cycles and unreachable roots. Cover data-dependent cycles during concurrent moves.
- Show generated domain APIs, EF configuration and PostgreSQL DDL for each matrix row. Identify the source of each effective policy and reject incompatible overrides.
- Define tests for tracked loaded and unloaded graphs, ExecuteDelete and direct SQL. Assert actual surviving rows, FK values and rollback on failure. Check parent deletion, child removal, reverse deletion, forbidden reparenting, atomic moves and failed moves. Distinguish physical deletion from status changes.
- Compare Restrict and NoAction on ordinary PostgreSQL FKs where outcomes often coincide. Inspect emitted constraints as well as results. Exercise optional tracked FKs that EF may null before deletion and verify ownership cannot be lost.
- Plan migration checks for existing orphans, cycles and conflicting mappings, safe backfill and rollback. Validate the example against Financial and show Explorer ancestry, effective policy and origin.
- Fold accepted changes into authoritative code, tests and guidance on this task. For each explicit deferral record scope, reason and revisit condition. Record verification in work.md.

## Session

- Round 1 review, Codex general, effort 3, with read-only persistence tracing by trace. The host records the session identifiers.

- Implementer: Grok rfc oracle (2026-12-30)
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 200), artifacts verdict.json — 2026-12-30T17:26:37Z

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5

## Notes

- Working RFC: `rfc/rfc.md`. Ballots are sidecars under `rfc/` and are copied into the Reviewer opinions section without rewriting them.
- Ramani and Financial are evidence only. This walk does not edit those repositories.

## Checklist additions

- Entity composition, including a `BEFORE UPDATE` trigger on the owner column and a version walk that sees a composition foreign key that is not EF-owned. Scope: the generator reports TWE022 and emits nothing. Reason: a private setter does not bind SQL, and a test that expected `UPDATE` of the owner column to succeed would record a matrix break as a pass. Value-object composition stays `OwnsMany`; PostgreSQL can still update that primary-key column, and that limit is stated rather than asserted as success. Revisit when a product model composes an entity, or when a review treats that direct SQL as inside the boundary.
- Recursive same-type ownership and the retryable lock. Scope: same-type ownership is TWE022. Reason: the written lock can commit a cycle or deadlock. A non-recursive required foreign key whose owner type is not the part type cannot cycle. Revisit when a product model needs a tree and the protocol is: collect ids, `SELECT … FOR UPDATE` in id order, re-read, retry if a new id appears, then assign, inside the save transaction.
- Repo Explorer panel. Scope: the generator emits an internal `{Model}Ownership` document with the parent edge and the root edge. Reason: timewarp-dev-tools is another repository, and this cut adds no public host type. Revisit when that host reads the document.
- Feedback attachment cascade and `OwnerPrincipalId`. Scope: inventory only. The attachment cascade stays the hand-written optional foreign key, and `OwnerPrincipalId` stays a scalar with no foreign key. Reason: separate class models cannot state an association (CM009). Revisit when the feedback model can state that association.
- Legacy implicit roots. Scope: a model with only value-object compositions stays the first cut and is not stamped «ApplicationRoot». Reason: opt-in would otherwise cliff every current model. Revisit when that model opts in.
- A dev command that rewrites a live schema. Scope: the plan is one later migration under a table lock that repeats the backfill and checks nulls, missing targets, and cycles before `NOT NULL` and the foreign key. Reason: no current model opts in, so this cut adds no owner column. Revisit when a model opts in and existing rows need that backfill.
- Editing timewarp-financial or timewarp-ramani. Scope: neither repository changes. Financial is inventory in the skill and the resolution. Revisit only if a later task is filed in that repository.

## Results

Q1–Q7 are resolved on this task. End 1 is the owner. «ApplicationRoot» is a logical singleton with no seed row. Same-type ownership is refused (domain wanted trees; the adversary rejected the lock). Associations keep the matrix name NoAction: a required foreign key emits `DeleteBehavior.NoAction`, an optional one emits `ClientNoAction`, and aggregation stays `Restrict`. One relationship list feeds both emitters and the internal ownership document. Opt-in stands, and the first strict edge cliffs every class in that file. The teaching Tenant, Order, Customer, and Line model generates the domain properties, the EF delete clauses, and the ownership document. PostgreSQL checks show `ON DELETE RESTRICT` against an omitted clause, loaded deletes throwing inside `Remove`, and `ExecuteDelete` raising `PostgresException` 23503. Financial was read and not edited. Deferrals are the checklist additions above.

### Review disposition

Round 1 (general, effort 3) requests a fix pass. Five bugs remain open, M1–M5. The goal restatement matches the original task. See [framework](review/review-framework.md), [merged review](review/round-1/merged.md) and [verdict](review/round-1/verdict.json).

### How to validate

- `./bin/dev build` — PASS, 0 errors, 0 warnings, 125.6s. Log: `artifacts/dev-logs/build.log`.
- `./bin/dev test` on `domain-model-source-generator-tests.cs`, `domain-model-unsupported-shape-tests.cs`, `domain-model-ownership-tests.cs`, and `ownership-delete-behavior-tests.cs` — the first two passed. The ownership and PostgreSQL files failed on message text and exception type, then passed after the assertions matched the generator and Npgsql (10.3s and 21.9s). These are csproj Jaribu classes (`RegisterTests`), not standalone runfiles. CI runs the full suite.
- `./bin/dev lint-skills` — not run. This machine has no `@microsoft/vally-cli@0.19.0`. The skill-lint job runs that pin.
- `ganda repo audit --fix` — pass, exit 0, 50 passed, 0 failed, 4 warnings. The line cap failed once on `skills/tw-aggregate-pattern/SKILL.md` at 504 lines. The ownership detail moved to `references/ownership-and-deletion.md` and the rerun passed. The warnings are build-settings, gitignore-scope, workflow-settings, and written-paths.

### Evidence boundaries

- The generator tests compile the emitted C# and assert its text. They do not open PostgreSQL.
- The PostgreSQL tests use a local `DbContext` that mirrors the generated mapping. They are not the generated aggregate types. They assert the create script, `pg_get_constraintdef`, the exception type, surviving rows, foreign-key values, and rollback of a failed owner update.
- Entity-composition reparent is not executed. That shape is TWE022. A value-object owner column is part of the primary key, and direct SQL can still update it. The tests do not treat that update as success.
- A lone aggregate with no strict edge is not a missing-owner diagnostic. The missing-owner case opts in with «ApplicationRoot» on another aggregate.
- timewarp-financial and timewarp-ramani were not edited. The Explorer panel is not in this repository.
- Goldens for the non-strict widget models matched. `TIMEWARP_UPDATE_GOLDENS` was not set.
