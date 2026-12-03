# Round 2 — general
**Date:** 2026-12-04
**Scope reviewed:** the fix delta ca90397cd..2922d14ed: commit 437013404 (70 test files plus task.md)
and the kanban landing commit 2922d14ed (round-1 artifacts only). Prior IDs M1–M5 re-verified.

## Summary

The fix pass changes comments and region text only. A filter over every `+`/`-` line of
437013404 under `tests/` that drops comment, `#region`, `#endregion`, and blank lines leaves
nothing. It puts back the file purposes and the why/guard facts the strip deleted, repairs the
broken region sentences, removes the split task numbers, restores the example's indentation, and
rewords the checklist. Every round-1 finding is fixed. No new findings.

How I checked (read-only, no gates run): read the full diff of 437013404; re-ran the round-1
search for task numbers split across lines (`rg -U '(?i)\b(task|tasks|epic)\s*\n\s*//\s*\d' tests`,
no hits); searched for leftover fragments (`(,`, `, )`, `. :`, `// )`, `— )`, `R2-`); compared
moved text with the base 39e839222 for `global-suppressions.cs`, `sign-in-state-tests.cs`, and
the principal-store contract files; checked that each restored Design entry names a member that
exists (`ShouldSkip` is declared in each of the ten contract-case files).

## Prior findings

- **M1 (bug) — fixed.** Purpose regions now exist in `profile-postgres-persistence-tests.cs`,
  the EF store files, `identity-model-mapping-tests.cs`, `role-model-mapping-tests.cs`,
  `role-tests.cs` (no leading blank line now), and `state-access-source-generator-tests.cs`.
  Design entries restored with the member named: the `#if(api)`/IDE0076 reason
  (`global-suppressions.cs`), `AppHostBoot` and `CoLocatedSourceTests_Should_NotBootAnAppHost`
  (`test-parallelism-tests.cs`), `BrowserOptions.Locale` (`drawer-playwright-tests.cs`),
  `SkipIfUnavailableAsync` CI fail-closed (`profile-postgres-persistence-tests.cs`), the RCS1190
  guard (`template-conditional-token-analyzer-tests.cs`), the pwsh backtick rule
  (`deploy-operate-container-apps-given-tests.cs`). The agent-key-proof entry carries the
  TokenIssuance / same-challenge clause again. The pass also went past the listed examples (about
  30 more files gained a Design entry, such as `SpaTestScope.Send`, `EnsureOnlyAdminsAsync`, and
  the `DocumentRootAsync` helpers), as the finding asked.
- **M2 (suggestion) — fixed.** All six named sentences read cleanly; the fixture Purpose no longer
  carries `R2-2`. Same repair applied to `closed-box-app-host.cs`, `base-test.cs`,
  `ask-tag-tests.cs`, `agent-ask-readiness-tests.cs`, and the two feedback files.
- **M3 (suggestion) — fixed.** The five split task numbers and "the 087 lesson" are gone; the
  search returns nothing. Results records the TWA0054 one-line gap for the operator and opens no
  cross-repo work.
- **M4 (nit) — fixed.** The `session-host-fixture.cs` example has its indentation back.
- **M5 (nit) — fixed.** The checklist item now reads "`dev build` 0 warnings; three standalone
  runfiles pass; CI runs the other edited test projects", which matches `### How to validate`.

## Issues

None.

## Observations (not findings)

- Bare task ids with no "task" word survive in region text that this task did not otherwise
  touch, for example `tip-payment-path-tests.cs` (104-009), `metered-capability-gate-tests.cs`
  (104-012), `credential-row-presenter-tests.cs` (248-002/250), `open-api-document-tests.cs`
  (145-003), `get-profile-session-tests.cs` (145-008), and "(127 precedent)" in
  `feature-filename-grammar-analyzer-tests.cs`. The restatement scopes task-number removal to the
  strip and to split numbers, and round 1 reviewed the whole diff without raising these, so they
  are not a finding on this delta. They are the same class as the TWA0054 gap Results already
  reports (the analyzer matches neither a split number nor a bare id); the operator can raise
  both with timewarp-source-generators.
- `sign-in-state-tests.cs:12` now starts a sentence with lowercase "session-issuing" where
  "Task 350:" was removed. It reads correctly; capitalising it is optional.
