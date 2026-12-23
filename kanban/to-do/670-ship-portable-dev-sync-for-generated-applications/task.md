# Ship portable dev sync for generated applications

## Description

Give maintainers of TimeWarp Architecture–generated applications a repeatable way to adopt a newer template release while keeping application changes. Architecture owns the command and upgrade behavior. Ganda may orchestrate the command across repositories as an external caller. Fleet orchestration and changes to Ganda are outside this task.

## Requirements

- Ship `dev sync` as a thin entry point in generated applications backed by an independently versioned NuGet engine. Run it from the instance checkout with Git and its own tooling dependencies, even if Ganda is absent and the application cannot restore or compile. Keep tool bootstrap and package resolution independent of the application build and restore.
- Record a reproducible generation baseline with immutable template version or source identity, effective generation options, app identity, and the metadata needed to reproduce output. Track deliberate deviations separately from the pristine output. Generate the original and explicitly requested target deterministically in isolated directories with the same effective inputs, and diagnose unavailable artifacts or inputs before touching the checkout.
- Use Git three-way merge semantics with the pristine original as base, the local application tree as ours, and pristine target output as theirs. Support skipped template releases, additions, renames, deletes, modifications, and overlapping edits. Preserve local changes, deliberate deviations, and previously verified selective ports. Surface conflicts and ambiguous matches for resolution, including delete/modify and rename collisions.
- Provide read-only status and diff preview, an explicit target, and an explicit apply operation. Show paths and operations, conflicts, protected changes, and unresolved decisions. Check the checkout still matches the preview inputs before apply and preserve staged, unstaged, and untracked work. Design for safe abort or recovery and retry without duplicate effects.
- Protect app-specific configuration, identity and deployment IDs, secrets, migration history, and app data. Preserve protected values and files, and report changes requiring a deliberate decision. Keep secret values out of the metadata, scratch artifacts, and emitted reports.
- Keep selective ports available before and between syncs. Reconcile the instance upstream ledger only after verifying the relevant changes in the instance. Keep dispositions traceable to instance evidence and leave unresolved or deferred items visible. Advance the generation baseline only when the resulting sync is verified, and never imply that a baseline version accounts for every upstream task.
- When an existing app has a missing, ambiguous, or unreproducible baseline, show what evidence is required and provide an explicit, reviewable rebaseline operation. Do not guess a base, overwrite the app, or mark upstream changes as adopted merely by recording a baseline.

## Checklist

- [ ] Ship the separate NuGet engine, generated entry point, and reproducible baseline metadata.
- [ ] Implement deterministic regeneration, three-way merge, preview, explicit apply, and conflict recovery.
- [ ] Implement protected-path and value handling, ledger reconciliation after verification, and explicit rebaseline.
- [ ] Add end-to-end tests for a direct upgrade across skipped versions, prior selective ports, rename/delete/modify conflicts, protected app state, preview immutability, stale apply, retries, and missing baseline. Exercise the normal generated-app entry point without Ganda and with application restore/build broken.
- [ ] Document upgrading, reviewing diffs, resolving conflicts, verifying and recording adoption, and onboarding existing apps.

## Session

- Created: 01a2a3b4-db26-7ef2-a4e6-5465888e1e53 (2026-12-23)

## Notes

Use Crunchit task 060's Architecture beta.41 to beta.46 gap and the selective-port context in Crunchit task 072 as a representative integration case or fixture. Keep the tests reproducible and independent of private app state.
