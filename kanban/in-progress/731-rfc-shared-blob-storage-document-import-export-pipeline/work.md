# Work — 731 RFC: Shared blob storage and document import/export

## Goal (implementer restatement)

- Author `rfc/rfc.md` under this task folder following `tw-rfc-ballot` (`ganda task work 731 --routine rfc`).
- Ground an evidence matrix in `source/container-apps/web/features/feedback/*blob*`, `Directory.Packages.props`, `skills/tw-slice-isolation/`, `skills/tw-blazor-css-strategy/`, and task `665`.
- Separate objective security and licensing invariants (never trust client `Content-Type` or extension without magic-byte sniffing; `Content-Disposition: attachment` + `X-Content-Type-Options: nosniff` on untrusted downloads; CSV formula-injection neutralization; permissive NuGet license verification) from Decisions 1–5.
- Present first-principles options, trade-offs, and an author lean for each decision.
- Collect independent ballots from different models, including one adversarial review. Record each model and session under `## Reviewer opinions`, re-verify falsifiable package license/AOT/API claims, and complete the tally table.
- Fold accepted decisions into authoritative artifacts on this host task (Design regions, skill/ADR guidance, or foundational contracts as appropriate, plus child implementation tasks created via `ganda kanban reserve --parent 731 --title "..."` with `Lands-with: 731` for multi-slice implementation — never a separate "Apply RFC resolutions" task).
- Record ballot outcomes, child task breakdown / deferrals, and validation steps in `work.md` (`## Results`).

## Session
- Round 2 review by Codex, general, effort 2, uncapped (bound 120). Read-only cross-check by gpt-6.2-sol (trace).
- Round 1 review by Codex, general, effort 3, uncapped. Read-only RFC cross-check by gpt-6-luna (crosscheck).

- RFC oracle: Grok 4.7 (2027-01-01)
- Codex ballot: session `01a2d123-4823-7953-b8f0-bb5ac159078e`, model `gpt-6.3-astra` (the ballot names itself GPT-6)
- Claude adversarial ballot: model `claude-opus-5-6`, effort high. No session id was printed
- grok-4.7 first consult hit max turns (log task `30bf2a91-64e5-4d14-8f66-c5d449fded10`) and cast no ballot. The retry ballot is the one in the tally. No session id was printed
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2d142-5f26-7693-9443-4bc017cbec6e, max-turns 500, Done — 2027-01-01T12:52:54Z
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 200), artifacts verdict.json — 2027-01-01T12:55:59Z
- Implement-fix-2 oracle: grok-4.7, findings M1–M6
- Implement oracle: implement-fix-2 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2d152-851a-7cc0-890f-9b82e9746634, max-turns 500, Done — 2027-01-01T13:20:44Z

## Results

### Review round 2

Clean after two rounds. General, effort 2. Six bugs fixed (M1–M6), zero open, zero wontfix, no suggestions or nits. The goal matches the task. Reviewed the memory store and regression tests, the corrected RFC and child checklists, and the recorded validation including both template variants and version checks. No gates rerun. The print sample in [tokens.png](evidence/tokens.png) clearly labels the paper and ink colors above the home content. See the [framework](review/review-framework.md), [merged review](review/round-2/merged.md) and [disposition in the verdict](review/round-2/verdict.json).

### Review round 1

General, effort 3. Fix pass requested for six open bugs (M1–M6). No suggestions, nits, fixed findings or accepted exceptions. The restatement matches the task. Reviewed the recorded gates and tokens.png without running the gates. See [framework](review/review-framework.md), [merged review](review/round-1/merged.md) and [verdict](review/round-1/verdict.json).

### Implementation

Three reviewers voted A on all five decisions. The shared blob port lives outside `Features`. Puts are proxied and create-only, a default `BlobName` is rejected before a key is built, and delete retires the name so a later put cannot replace the bytes a receipt names. Each read asks for the remaining allowance plus one byte. Untrusted downloads are `Content-Disposition: attachment` and `X-Content-Type-Options: nosniff`. Feedback's verified png, jpeg, gif, and webp responses stay the only inline path, and child `731-001` tests those headers. CSV and Excel are Sep, SpreadCheetah, and Sylvan.Data.Excel. `CsvFormula` neutralizes formula prefixes. Child `731-002` supplies the CSV byte signature (no NUL, and no html, script, or svg prefix) and the rejection tests. No PDF library is pinned. Browser print does not close task 665's unattended-PDF sentence, and that work stays deferred with S3. This task lands the port, the memory store, `CsvFormula`, `ImportPreviewToken`, the print tokens, and the skill rows. Children `731-001`, `731-002`, and `731-003` carry the adapters, the parsers, and the report page. The dark home screen keeps print paper white and print ink dark in [evidence/tokens.png](evidence/tokens.png).

### How to validate

- Smoke: `./bin/dev run`, open http://localhost:63620/ as a signed-out visitor, and read `--twe-print-paper` and `--twe-print-ink` from the loaded stylesheet with the screen dark. Expect `#ffffff` and `#1a1d28`. The sheet in [evidence/tokens.png](evidence/tokens.png) is that computed pair. Notes are in [evidence/readme.md](evidence/readme.md). This fix pass did not change a page, a component, or CSS.
- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s) in 114.0s. Full log: `artifacts/dev-logs/build.log`
- `./bin/dev test source/container-apps/web/platform/blobs/memory-blob-store-tests.cs` — passed in 10.2s. Standalone runfile (`#if !JARIBU_MULTI`). Log: `artifacts/dev-logs/test.log`
- `./bin/dev test source/container-apps/web/platform/documents/document-import-tests.cs` — passed on the product tree before the evidence fix. This fix pass did not edit that file or `CsvFormula`.
- `./bin/dev lint-skills` — 17 skills passed, skill specs valid, on the product tree before this fix pass. This fix pass did not edit `skills/`.
- `./bin/dev check-version` — PASS. Source `2.0.0-beta.56` is one prerelease increment ahead of published `2.0.0-beta.55`.
- `./bin/dev template-smoke` — PASS. SmokeDefault full smoke OK. SmokeNoPostgres solution build OK, 0 Warning(s), 0 Error(s). Both generated apps stamp 11 platform CPM pins at `2.0.0-beta.56`, and those pins stay at that version when the app `<Version>` is `9.9.9-app.621`.
- `ganda repo audit --fix` — 49 passed, 0 failed. `--fix` left no diff. Five non-blocking warnings (build-settings, gitignore-scope, workflow-settings, written-paths, kanban-landed) were already on the tree.

## Checklist additions

- Deferred, not filed: the S3 package, presigned uploads, an antivirus implementation, a native or unattended or emailed PDF, a headless browser, a job runner (task 728), and a second `RecipientPreferences` type
- `731-001` moves Feedback onto the shared store. Its checklist now retires deleted names, rejects a default `BlobName`, bounds each read to the allowance plus one byte, and tests attachment plus nosniff against the verified image path
- `731-002` adds CSV and Excel import and export. Its checklist now rejects a CSV object that contains a NUL or starts with an html, script, or svg prefix before storage
- `731-003` adds the print-sheet report layout

## Refactor proposal

None.

## Spec corrections

Invariant 2's balloted sentence was: `Content-Disposition` is `attachment` unless the feature's allow-list marks that verified type as inline. The resolution withdraws that sentence. Untrusted downloads are `attachment` and `nosniff`. The only inline response is Feedback's existing verified image path. That keeps the task's download invariant.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6
- Fix pass: M1–M6 addressed on this branch. Review round 2 has not run.
- Round 2: Done
