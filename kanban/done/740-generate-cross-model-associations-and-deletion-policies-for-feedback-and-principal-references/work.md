## Goal (implementer restatement)

Resolve the feedback deferral in RFC 724 (PR #935, rfc/rfc.md:458). Make explicit UML links across class models authoritative for deletion while preserving the existing feedback lifecycle. Task 735 (#937) added entity composition. An optional attachment link can be severed without deleting the attachment, so it does not have that lifetime.
- Resolve explicitly qualified target model, class, role, key and FK end deterministically across definitions, independent of discovery order. Bind existing typed properties once. Emit actionable diagnostics for missing, ambiguous, duplicate, incompatible or conflicting declarations. An ID suffix alone creates no edge or FK.
- Model both OwnerPrincipalId references and the optional FeedbackAttachment.FeedbackItemId link. Distinguish logical external references from enforceable FKs. Preserve existing schemas, conversions, indexes, strict-mode ownership and legacy roots. Do not infer aggregate ownership from a principal reference.
- Generate the linked attachment cascade from an explicit, narrowly validated policy. Keep ordinary association Cascade invalid outside that case. Remove duplicate handwritten mapping when generated. Verify unlink keeps the attachment with a null link, deleting an item deletes only still-linked attachments, and attachment deletion leaves the item intact.
- Ensure feedback deletion never deletes principals and principal deletion never cascades to feedback or silently clears required IDs. Inventory existing data, including missing principals, before tightening constraints. Preserve historical IDs and rows. Document a safe validation, remediation and rollback path or retain logical references where a physical FK is unsafe.
- Add generator positive and negative tests and PostgreSQL integration tests using the actual feedback mappings. Check catalog constraints and surviving rows from fresh contexts after loaded and unloaded tracked deletes, ExecuteDelete and direct SQL. Include unlinked uploads, unrelated rows, stale principal IDs and rollback. Verify existing activity composition and task 735 identity, guard and version behavior.
- Update model guidance and record targeted tests, clean dev build, template smoke and skill lint.
Keep this independent of recursive ownership. Document the Ramani boundary and handle external resolution in Architecture without disabling CM009 globally. No release or migration automation project.

## Session

- 2026-12-31, implement oracle in the claimed task 740 worktree.
- Ramani validates each definition independently. Architecture reads «Reference» from the dependent property after resolving the local models. The identity library exports the typed key in assembly metadata. No CM009 suppression or recursive ownership change.
- The existing migration already cascades the nullable attachment FK. Keep owner references logical because the stores accept missing principals and deletion must preserve their ids. No schema tightening or production database access. The guidance includes a deployment inventory query.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-31T08:54:50Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session ac9d002f-10fe-4446-b91e-fedb1ad66928, max-turns 120, artifacts verdict.json — 2026-12-31T08:57:55Z
- Fix pass 2 covers duplicate declarations and local FK collisions (M1), exported key resolution and policy tests (M2), and the model and mapping documentation (M3).
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-31T09:04:03Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-31T09:25:25Z
- Conflict: ci found origin/master (44ab18f44) conflicting in source/analyzers/timewarp-architecture-analyzers/AnalyzerReleases.Unshipped.md; implement merges that commit and resolves (try 1 of 2) — 2026-12-31T09:17:55Z

## Results

Feedback now declares both owner references and the optional attachment link on their existing typed properties. Architecture validates local targets and exported identity keys, generates the attachment cascade and leaves owner ids unconstrained so historical rows survive principal deletion. The schema, conversions, indexes, activity composition and version behavior stay intact.

### How to validate

Smoke with the build and targeted tests below. Expect only still-linked attachments and owned activity to disappear with a deleted item. Unlinked and pending uploads survive. Deleting a principal preserves both required owner ids. The migrated PostgreSQL catalog and fresh-context checks cover loaded and unloaded tracked deletes, ExecuteDelete, direct SQL, reverse deletion and rollback.

- `./bin/dev build` passed with 0 warnings and 0 errors after resolving identifier, explicit-type and culture diagnostics.
- `./bin/dev test` ran the following project test files together. All 61 tests passed, none skipped. These files have no standalone JARIBU_MULTI guard. The CLI selected their Jaribu classes.
  - `tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-reference-tests.cs` passed (2)
  - `tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-ownership-tests.cs` passed (22)
  - `tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-owned-activity-tests.cs` passed (2)
  - `tests/container-apps/web/web-domain-tests/domain-model/feedback-attachments-model-definition-tests.cs` passed (1)
  - `tests/container-apps/web/web-domain-tests/domain-model/feedback-items-model-definition-tests.cs` passed (2)
  - `tests/container-apps/web/web-infrastructure-tests/feedback-deletion-tests.cs` passed (3)
  - `tests/container-apps/web/web-infrastructure-tests/feedback-model-mapping-tests.cs` passed (4)
  - `tests/container-apps/web/web-infrastructure-tests/feedback-postgres-persistence-tests.cs` passed (8)
  - `tests/container-apps/web/web-infrastructure-tests/entity-composition-tests.cs` passed (4)
  - `tests/container-apps/web/web-infrastructure-tests/ownership-delete-behavior-tests.cs` passed (13)
- `./bin/dev regenerate-generated` passed. Reviewed the new attachment mapping and Principal key metadata. No other golden changed.
- `./bin/dev check-version` passed for all 12 packages.
- `PATH="$HOME/.local/share/mise/installs/node/26.15.0/bin:$PATH" ./bin/dev lint-skills` passed all 17 skills and both eval files. The active Node shim lacked vally, so this used the installed pinned 0.19.0.
- `./bin/dev template-smoke` passed SmokeDefault and SmokeNoPostgres.
- `ganda repo audit --fix` passed 50 checks with 0 failures and 4 warnings (build-settings, gitignore-scope, workflow-settings and written-paths).

#### Fix pass 2

Smoke the two generator classes together. Expect TWE022 for a local association FK collision, TWE021 for duplicate references, invalid exports, ambiguous or incompatible imports and optional Logical ends, and no generated FK for a valid imported key.

- `./bin/dev build` passed with 0 errors and 0 warnings.
- `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-{reference,ownership}-tests.cs` passed with no skips. These are project classes without standalone JARIBU_MULTI guards.
  - `domain-model-reference-tests.cs` passed (4).
  - `domain-model-ownership-tests.cs` passed (23).
  - `domain-model-generator-test-fixture.cs` supplies the compiled id assembly to both classes and has no independent tests.
- `PATH="$HOME/.local/share/mise/installs/node/26.15.0/bin:$PATH" ./bin/dev lint-skills` passed.
- `ganda repo audit --fix` passed 49 checks with 0 failures and 5 warnings, including the live task 741 kitchen notice.

#### Fix pass 3

Merged origin/master at 44ab18f44 into task 740. Kept the TWE021 cross-model reference and export checks and the TWE022 recursive ownership description. Condensed the EF emitter Design region after the combined file exceeded TWA0038 by two lines.

Smoke both generator and PostgreSQL test pairs together. Expect invalid references and recursive ownership to produce their respective diagnostics, linked feedback to cascade and recursive ownership guards to remain effective.

- `./bin/dev build` passed with 0 errors and 0 warnings after the TWA0038 fix.
- `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-{reference,ownership}-tests.cs tests/container-apps/web/web-infrastructure-tests/{feedback-deletion,recursive-ownership}-tests.cs` passed all four project classes. None has a standalone JARIBU_MULTI guard.
  - `domain-model-reference-tests.cs` passed.
  - `domain-model-ownership-tests.cs` passed.
  - `feedback-deletion-tests.cs` passed.
  - `recursive-ownership-tests.cs` passed.
- `ganda repo audit --fix` passed 50 checks with 0 failures and 4 warnings (build-settings, gitignore-scope, workflow-settings and written-paths).

### Review disposition

- Three rounds, effort 2, roster `general` (reviewer-claude). Outcome: `accepted-exceptions`, 0 open.
- Round 3 reviewed the merge of origin/master (13db5ffaf). No new findings.
- Counts: 3 suggestions fixed (M1, M2, M3) and 1 nit wontfix (M4).
- M4 wontfix: `skills/tw-aggregate-pattern/SKILL.md:352` still says a typed id with no line is not a foreign key, without the «Reference» exception. The matrix it links to and line 155 of the same file state the exception. Decided by the round 2 reviewer.
- Records: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`, `review/round-3/merged.md`.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
- Round 3: Done
