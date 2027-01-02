## Session

- Filing: 01a2a3b4-db26-7ef2-a4e6-5465888e1e53 (2026-12-23)

- Implementation: Codex, task 670, 2027-01-02
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2027-01-02T01:00:25Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session bc6dbb16-ff49-4d2d-bd04-ea4721f5f753, max-turns 120, artifacts verdict.json — 2027-01-02T01:05:19Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-02T01:33:01Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-02T01:44:16Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-02T02:21:44Z

## Goal (implementer restatement)

CI fix pass for run 53231599733. Cover the generated sync paths in both workflow filters and register the separate NuGet engine with the template solution.

Round 2 M8. Keep selective ports available before and between syncs. Leave unrelated ledger rows untouched and report deferred items by disposition.

Fix pass for round 1 covers protected changes already adopted, source literal detection, ledger baselines, unsupported parameters, engine version reuse, evidence history and command discovery.

Give maintainers of TimeWarp Architecture–generated applications a repeatable way to adopt a newer template release while keeping application changes. Architecture owns the command and upgrade behavior. Ganda may orchestrate the command across repositories as an external caller. Fleet orchestration and changes to Ganda are outside this task.
- Ship `dev sync` as a thin entry point in generated applications backed by an independently versioned NuGet engine. Run it from the instance checkout with Git and its own tooling dependencies, even if Ganda is absent and the application cannot restore or compile. Keep tool bootstrap and package resolution independent of the application build and restore.
- Record a reproducible generation baseline with immutable template version or source identity, effective generation options, app identity, and the metadata needed to reproduce output. Track deliberate deviations separately from the pristine output. Generate the original and explicitly requested target deterministically in isolated directories with the same effective inputs, and diagnose unavailable artifacts or inputs before touching the checkout.
- Use Git three-way merge semantics with the pristine original as base, the local application tree as ours, and pristine target output as theirs. Support skipped template releases, additions, renames, deletes, modifications, and overlapping edits. Preserve local changes, deliberate deviations, and previously verified selective ports. Surface conflicts and ambiguous matches for resolution, including delete/modify and rename collisions.
- Provide read-only status and diff preview, an explicit target, and an explicit apply operation. Show paths and operations, conflicts, protected changes, and unresolved decisions. Check the checkout still matches the preview inputs before apply and preserve staged, unstaged, and untracked work. Design for safe abort or recovery and retry without duplicate effects.
- Protect app-specific configuration, identity and deployment IDs, secrets, migration history, and app data. Preserve protected values and files, and report changes requiring a deliberate decision. Keep secret values out of the metadata, scratch artifacts, and emitted reports.
- Keep selective ports available before and between syncs. Reconcile the instance upstream ledger only after verifying the relevant changes in the instance. Keep dispositions traceable to instance evidence and leave unresolved or deferred items visible. Advance the generation baseline only when the resulting sync is verified, and never imply that a baseline version accounts for every upstream task.
- When an existing app has a missing, ambiguous, or unreproducible baseline, show what evidence is required and provide an explicit, reviewable rebaseline operation. Do not guess a base, overwrite the app, or mark upstream changes as adopted merely by recording a baseline.
- Ship the separate NuGet engine, generated entry point, and reproducible baseline metadata.
- Implement deterministic regeneration, three-way merge, preview, explicit apply, and conflict recovery.
- Implement protected-path and value handling, ledger reconciliation after verification, and explicit rebaseline.
- Add end-to-end tests for a direct upgrade across skipped versions, prior selective ports, rename/delete/modify conflicts, protected app state, preview immutability, stale apply, retries, and missing baseline. Exercise the normal generated-app entry point without Ganda and with application restore/build broken.
- Document upgrading, reviewing diffs, resolving conflicts, verifying and recording adoption, and onboarding existing apps.
Use Crunchit task 060's Architecture beta.41 to beta.46 gap and the selective-port context in Crunchit task 072 as a representative integration case or fixture. Keep the tests reproducible and independent of private app state.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7
- Round 2: Blocked — open M8
- Round 3: Done
- Round 4: Done
## Notes

- The template carries a local NuGet tool feed. Both entry points resolve the same engine pin outside the instance. The template pack checks both pins against the engine project.
- The original and target packages must be available in SYNC_FEED. The fixture models the fixed IDs in the beta.41 tag and the generated IDs in beta.46. A separate API-off generation of Demo.App matched regenerated status with no deviations.
- Git detects upstream renames and merges text. Protected and unresolved paths require a manual port or an explicit keep decision. Apply never stages. Verification checks the expected bytes and clean paths after an instance commit. The reviewer remains responsible for functional testing and the meaning of a selective port.

### Round 1 fixes

- M1 and M2. Compare the target bytes before requesting a protected decision, including absent deletes and completed renames. Match whole path names and sensitive literals so ordinary CancellationToken defaults under data-protection can merge.
- M3 and M6. Require the committed fork baseline. Record the latest commit touching the evidence path, even after a kanban landing commit, and compare its current checkout bytes with HEAD.
- M4. Use the explicit compatibility error and upgrade instructions option. A new parameter needs an engine that knows how to reproduce it. No parameter defaults are guessed.
- M5. Bump the engine and both launchers to 1.0.1. The template pack checks for changes under sync since the nearest release tag. Template smoke uses full history because shallow clones and source archives can lack that tag.
- M7. Link sync.md from the shipped CLI skill and ledger guide. Explain argument forwarding in the CLI Design region and diagnose a missing .sync before starting NuGet.

### Round 2 fix

- M8. Port, status and diff share a ledger reader. It keeps escaped pipes inside cells and checks the cell count only on the target row. Port preserves unrelated rows and names the line when a target is ambiguous. No release tag contains the engine yet, so the version remains 1.0.1.

## Results

Generated applications can preview and apply a direct upgrade between explicit template releases without restoring the application or installing Ganda. The bundled TimeWarp.Sync tool replays the recorded generation inputs, preserves local edits, reports conflicts and protected paths, and checks the committed result before advancing the baseline. Selective ports require a fork baseline and identify the commit that last changed the reviewed file. A manually adopted protected change needs no permanent keep entry. Notes containing pipes no longer block unrelated ports, and only the Disposition column determines which tasks appear as deferred. The shipped sync.md covers recovery and existing-app onboarding. The template solution includes the independent engine, and the master push and smoke filters cover the packaged sync files.

### How to validate

- Smoke with the generated launcher using the original and target packages in SYNC_FEED. Run status, diff, apply with the preview hash, commit the reviewed files and verify with the result hash.
- Expect no preview writes, no automatic protected changes and no ledger updates from advancing the baseline. An intervening edit must invalidate the preview.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev check-version` passed for 2.0.0-beta.56 against beta.55.
- `./bin/dev template-smoke --matrix` passed all eight variants and the distinct port and UserSecretsId checks across nine generations.
- `python3 timewarp-templates/sync-tests.py artifacts/template-smoke/packages/TimeWarp.Architecture.[0-9]*.nupkg` passed using the installed CLI and fresh-clone launcher. This Python process fixture runs directly in template-smoke CI, outside the Jaribu runfile runner.
- `ganda repo audit --fix` passed after switching the fixture step to the workflow's default PowerShell shell. PowerShell selected exactly one template package. Audit reported 49 passes, 0 failures and 5 warnings (build settings, gitignore scope, TimeWarp.Mail release lookup, workflow settings and unmatched documentation paths).

### Validation after round 1

- Smoke a generated instance with the packaged 1.0.1 tool and the fixture releases. Expect a normal C# merge, a protected literal, an already adopted settings file, a refusal for missing ledger evidence and a specific upgrade diagnostic for a new flag.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev sync status` at the template root refused with guidance to run in a generated app.
- A temporary MSBuild probe of CheckSyncVersion using HEAD as the prior release and its 1.0.0 pin rejected the changed engine as expected.
- `./bin/dev template-smoke` passed SmokeDefault and SmokeNoPostgres with TimeWarp.Sync 1.0.1.
- `python3 timewarp-templates/sync-tests.py artifacts/template-smoke/packages/TimeWarp.Architecture.[0-9]*.nupkg` passed. The Python integration fixture runs directly, outside Jaribu.
- `./bin/dev check-version` passed.
- `./bin/dev lint-skills` passed all 19 skills and both eval files.
- `ganda repo audit --fix` passed with 49 passes, 0 failures and 5 warnings covering build settings, gitignore scope, TimeWarp.Mail lookup, workflow settings and unmatched paths.

### Validation after round 2

- Smoke the packaged launcher against a ledger with an escaped pipe in the selected title, a conditional expression in another note and a ported task mentioning deferred work.
- Expect a malformed target to fail on line 7 without writing, a corrected port to preserve unrelated rows byte for byte, and status and diff to report only task 216 as deferred.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `dotnet pack timewarp-templates/source/timewarp-architecture-template/*.csproj -c Release -o artifacts/sync-round-2` produced the beta.56 template with the updated engine.
- `python3 timewarp-templates/sync-tests.py artifacts/sync-round-2/TimeWarp.Architecture.[0-9]*.nupkg` passed. This Python integration fixture runs directly outside Jaribu.
- `ganda repo audit --fix` passed with 49 passes, 0 failures and 5 warnings on build settings, gitignore scope, TimeWarp.Mail lookup, workflow settings and unmatched paths.

### Validation after CI run 53231599733

- Smoke with `dotnet sln timewarp-templates/timewarp-templates.slnx list`. Confirmed the pack project and sync engine both belong to the template solution. Expect the application solution to exclude both and the workflow filters to cover every packaged path.
- `./bin/dev build` passed with 0 errors and 0 warnings.
- `./bin/dev test tests/tools/dev-cli-tests/template-package-paths-tests.cs tests/architecture/architecture-conformance-tests/architecture-conformance-tests.cs --no-build --max-parallel 1` passed all three class runs. Both files are project tests without a standalone Jaribu guard.
- `tests/tools/dev-cli-tests/template-package-paths-tests.cs` passed the push and template smoke checks for the package, including .sync/ and sync.md.
- `tests/architecture/architecture-conformance-tests/architecture-conformance-tests.cs` passed the model and solution checks, including Check_Should_FindNoRefusedEdge.
- `ganda repo audit --fix` passed with 49 passes, 0 failures and 5 warnings covering build settings, gitignore scope, TimeWarp.Mail lookup, workflow settings and unmatched paths.

### Review

- Round 1 (effort 2, roster: general) reviewed 7beef7b82. Open: M1, M2 and M3 (bug), M4 to M7 (suggestion). Fix pass requested, so there is no disposition yet. Findings are in `review/round-1/`.
- Round 2 (effort 2, roster: general) reviewed 7bd746ac8. M1 to M7 are fixed. Open: M8 (bug), the ledger row parser refuses Crunchit's real ledger. Fix pass requested, so there is no disposition yet. Findings are in `review/round-2/`.
- Round 3 (effort 2, roster: general) reviewed efb342ce2. M1 to M8 are fixed and there are no new findings. Final counts: bug 4 fixed, suggestion 4 fixed, 0 open, 0 wontfix. Disposition: clean. The framework is `review/review-framework.md` and the findings are in `review/round-3/`.
- Round 4 (effort 1, roster: general) reviewed 7ffc765b1, the fix for CI run 53231599733. M1 to M8 stay fixed. New: M9 (nit, wontfix), the Design region of `workflow-path-classes.cs` does not list the `.sync/` root. Final counts: bug 4 fixed, suggestion 4 fixed, nit 1 wontfix, 0 open. Disposition: accepted-exceptions, in `review/disposition.md`. CI has not yet run on this commit.
