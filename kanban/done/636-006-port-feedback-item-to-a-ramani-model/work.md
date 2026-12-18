## Goal (implementer restatement)

Move FeedbackItem's structure onto a Ramani class model once the generators emit enum-as-string and an owned value object with a private constructor. Behavior stays hand-written. This port is last: it needs those facets. The schema stays the same, or the migration says why it moved.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled"), folded in on 636.

Propagation: required

- Depends on 636-002 and 636-005, both merged.

- Add the class model in `source/container-apps/web/features/feedback/`, slice namespace, same holder shape as Role. «AggregateRoot» for FeedbackItem. FeedbackActivity is an owned «ValueObject».
- `feedback-item-domain.cs` becomes the hand-written partial: `File`, the named mutations, `Append`, and `Invariants`. Do not change those rules. Activity factories stay internal.
- `FeedbackActivity`'s constructor stays private. A public constructor is not an acceptable API change. G5 (636-005) is what makes the private constructor generatable. The key stays the owner id plus `Sequence`, not every attribute. Optional activity fields stay optional. Derived members stay hand-written bodies on the partials the generator declares.
- Enum columns stay strings with the max lengths the hand-written configuration uses.
- `Version` stays a concurrency token because FeedbackItem is `IAggregateRoot`.
- Do not model FeedbackAttachment here. 636-004 does that, as a non-root «Entity», and its configuration stays hand-written. Do not take the attachment into this aggregate.
- The edge to 636-002 is the breakdown order from 636: this port waits until both generator tasks have merged. FeedbackItem does not itself need a new jsonb string list. Do not invent one.
- Proof: `dotnet ef migrations has-pending-model-changes` clean, or a migration that says why. That command does not prove the constructor is private or that `Version` is a concurrency token. Say which of those this port checked. Existing feedback tests pass. `dev regenerate-generated` and commit the golden.
- Reconcile Design regions once the model exists. No task number and no since/until dating (TWA0054).

- Class model, private `FeedbackActivity` constructor, hand-written behavior
- Enum-as-string columns and the subset key match the current mapping
- `Version` still a concurrency token; attachment left to 636-004
- Pending-model check and the constructor check, existing tests, golden committed

## Session

- 2026-12-18 · Implementer in the claimed 636-006 worktree.
- The model uses Domain-qualified enum names so domain and infrastructure bind the same types even alongside the contract enums.
- The profile accepts a boolean default or SQL. A separate EF configuration retains the typed Unset default so the snapshot keeps its literal value. Existing public length constants forward to generated limits.
- Regeneration initially exposed enum binding and unused alias diagnostics. Domain-qualified strings resolved both. The first build flagged three test identifiers under TWA0023. Renaming them to include EntityType cleared the diagnostics.

- The first persistence and backfill tests detected model drift. A temporary migration isolated an inferred identity on Sequence. Removed the probe and added ValueGeneratedNever in the same value-generation configuration as the severity default. The probe cleanup interrupted triage compilation, so the retry included triage and both changed project tests.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-18T08:07:31Z
- Review oracle round 1: claude (Opus 5.5), effort 2, roster general, turn cap 120, session id not exposed — 2026-12-18. Two open suggestions (M1, M2); fix pass requested.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 3871d0be-b25f-4ecb-94a5-98d9debb0a66, max-turns 120, artifacts general.md, merged.md — 2026-12-18T08:10:56Z
- Review oracle round 2: claude (Opus 5.5), effort 2, roster general, turn cap 120, session id not exposed — 2026-12-18. Reviewed fix delta 4034d55a6..601692de2; M1 and M2 fixed, no new findings; disposition clean.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-18T08:18:02Z

## Results

FeedbackItemsModel generates the FeedbackItem aggregate, its owned FeedbackActivity record and their EF mapping. Filing, triage, thread ordering, visibility and save-time checks remain in the hand-written partials. The model keeps the activity key to FeedbackItemId and Sequence, stores enum names in 32-character columns and leaves attachment mapping separate. The emitter marks owned key members as application-assigned so Npgsql does not infer an identity column for Sequence. The separate configuration supplies only the severity default.

### How to validate

Smoke — run the commands below from the claimed worktree. The CLI runs the domain and infrastructure project tests by class because they have no standalone JARIBU_MULTI guard.

- `./bin/dev regenerate-generated` wrote the three feedback-items goldens.
- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test --no-build --max-parallel 1 tests/container-apps/web/web-domain-tests/domain-model/feedback-items-model-definition-tests.cs tests/container-apps/web/web-infrastructure-tests/feedback-{model-mapping,postgres-persistence,last-activity-migration}-tests.cs source/container-apps/web/features/feedback/feedback-{triage,filing,admin,owner-name,attachment,attachment-submit}-tests.cs`
- After the value-generation fix, `./bin/dev test --no-build --max-parallel 1 tests/container-apps/web/web-domain-tests/domain-model/feedback-items-model-definition-tests.cs tests/container-apps/web/web-infrastructure-tests/feedback-{model-mapping,postgres-persistence,last-activity-migration}-tests.cs source/container-apps/web/features/feedback/feedback-triage-tests.cs` passed all five files.
- `feedback-items-model-definition-tests.cs` passed runtime model validation and reflection checks for private constructors.
- `feedback-model-mapping-tests.cs` passed ownership, key order, sequence generation, enum conversion, lengths, optional fields and root-only Version concurrency checks.
- `feedback-postgres-persistence-tests.cs` passed all eight PostgreSQL cases, including thread updates and stale writes.
- `feedback-last-activity-migration-tests.cs` passed the backfill case.
- `feedback-triage-tests.cs` passed thread and mutation rules.
- `feedback-filing-tests.cs` passed filing checks.
- `feedback-admin-tests.cs` passed admin checks.
- `feedback-owner-name-tests.cs` passed owner and filing context checks.
- `feedback-attachment-tests.cs` passed attachment checks.
- `feedback-attachment-submit-tests.cs` passed submission checks.
- `dotnet tool run dotnet-ef migrations has-pending-model-changes --project source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj --startup-project source/container-apps/web/projects/web-server/web-server.csproj --context PostgresDbContext --configuration Release --no-build` found no changes since the last migration.
- `./bin/dev check-version` passed.
- `./bin/dev template-smoke` passed the default generated app and its dev CLI.
- `ganda repo audit --fix` passed all 47 checks with zero warnings.

Expect — the constructor stays private, only FeedbackItem has a concurrency token, and PostgreSQL persists application-assigned activity sequences without a schema change.

#### Round 1 fix validation

- `./bin/dev regenerate-generated` refreshed FeedbackItem and Role mappings.
- `./bin/dev build` passed with zero errors and warnings.
- `TIMEWARP_UPDATE_GOLDENS=1 ./bin/dev test --no-build --max-parallel 1 tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-{owned-activity,source-generator}-tests.cs tests/container-apps/web/web-infrastructure-tests/feedback-model-mapping-tests.cs` passed. These are project tests without standalone JARIBU_MULTI guards. Omit the environment variable to compare the committed fixture.
- `domain-model-owned-activity-tests.cs` passed explicit and inferred key assertions.
- `domain-model-source-generator-tests.cs` passed and refreshed the Widget golden, including its composite key.
- `feedback-model-mapping-tests.cs` passed with no hand-written Sequence configuration.
- The `dotnet tool run dotnet-ef migrations has-pending-model-changes` command above again reported no changes.
- `ganda repo audit --fix` passed all 47 checks with zero warnings.

### Review

- Round 1 (effort 2, roster general): 0 bug, 2 suggestion, 0 nit; all open. Disposition pending a fix pass.
- M1: emit `ValueGeneratedNever` on owned key members in the generator instead of the hand-written fix-up configuration.
- M2: restore Design intent dropped from `feedback-item-domain.cs` (Unset meaning, authorization boundary, no thread deletion, deferred scope).
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`.
- Round 2 (effort 2, roster general, scope 4034d55a6..601692de2): M1 fixed (generator emits `ValueGeneratedNever()` on owned key members; hand-written config keeps only the severity default), M2 fixed (Design intent restored). No new findings.
- Final counts: bug 0; suggestion 0 open, 2 fixed, 0 wontfix; nit 0.
- Disposition: **clean** — `review/disposition.md`. Last merged: `review/round-2/merged.md`.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Session — review fixes

- M1. Emit ValueGeneratedNever for owned key members, regenerate the goldens and retain only the typed severity default in the extra configuration.
- M2. Restore the meaning of Unset, the authorization boundary, thread retention and deferred features in Design.
