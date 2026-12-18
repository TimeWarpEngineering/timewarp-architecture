# Round 1 — merged findings

2026-12-18. Source for all findings is general.

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 3 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Evidence

Reviewed the task, goal, four ballots, Design changes, domain readers and emitters, aggregate guard and feedback store. The six 636 children on origin/master have the recorded parent and dependencies. The implementation records a clean build, 17 passing skill checks and 47 passing audit checks. No gates rerun. No screenshots supplied.

## Issues

### M1 — Severity: suggestion — Status: open

Opportunity. `skills/tw-aggregate-pattern/SKILL.md:225–229` promises TWE021 for missing mapping and constructor features. A scalar model can compile without an intended index or default. The profile has no parameters for these, enum storage or constructor visibility (`source/container-apps/web/platform/domain-model/domain-profile-model.cs:73–109`). The value-object emitter simply writes a public constructor (`source/analyzers/timewarp-architecture-analyzers/generators/domain-model-emitter.cs:170–172`). Authors could mistake a clean build for mapping or API parity.

Separate actual reader errors such as invalid multiplicity and optional value-object attributes (`domain-class-reader.cs:311,358`) from facets the model cannot express. Point to generated mapping and constructor assertions for the latter. Carry that distinction into the generator tests for 636-002 and 636-005.

### M2 — Severity: suggestion — Status: open

Opportunity. `source/container-apps/web/features/feedback/feedback-attachment-domain.cs:6–15` still calls Invariants the save-time half and describes FeedbackItem as immutable after File. Even a tracked attachment insert cannot invoke this validator through the aggregate guard. The context resolves roots only (`source/foundation/foundation-infrastructure/persistence/aggregate-db-context.cs:68,80,145`). FeedbackItem also changes status and severity and appends replies (`feedback-item-domain.cs:167,197,224`).

Remove the misleading guarantees. Describe the actual Create checks and conditional bulk writes, leaving validator removal to 636-004. Check the Design against both AddAsync and the link/unlink store paths when that child verifies behavior.

### M3 — Severity: suggestion — Status: open

Opportunity. `rfc/rfc.md:304` reports qualified 7A votes for Codex, Grok and Antigravity. All three explicitly voted 7D at lines 226, 241 and 255. The descriptions retain the variants, but the labels obscure which option was proposed by the reviewers and which was resolved by the author.

Label each of those three votes 7D with its existing qualification. Keep the refined 7A resolution and verbatim ballots intact. Compare each tally cell with its ballot decision label before finalizing the table.

## Duplicates / conflicts

None. Disposition pending a fix pass.
