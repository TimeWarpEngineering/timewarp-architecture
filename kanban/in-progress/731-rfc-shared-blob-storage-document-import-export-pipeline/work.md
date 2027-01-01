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
- Round 1 review by Codex, general, effort 3, uncapped. Read-only RFC cross-check by gpt-6-luna (crosscheck).

- RFC oracle: Grok 4.7 (2027-01-01)
- Codex ballot: session `01a2d123-4823-7953-b8f0-bb5ac159078e`, model `gpt-6.3-astra` (the ballot names itself GPT-6)
- Claude adversarial ballot: model `claude-opus-5-6`, effort high. No session id was printed
- grok-4.7 first consult hit max turns (log task `30bf2a91-64e5-4d14-8f66-c5d449fded10`) and cast no ballot. The retry ballot is the one in the tally. No session id was printed
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2d142-5f26-7693-9443-4bc017cbec6e, max-turns 500, Done — 2027-01-01T12:52:54Z
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 200), artifacts verdict.json — 2027-01-01T12:55:59Z

## Results
### Review round 1

General, effort 3. Fix pass requested for six open bugs (M1–M6). No suggestions, nits, fixed findings or accepted exceptions. The restatement matches the task. Reviewed the recorded gates and tokens.png without running the gates. See [framework](review/review-framework.md), [merged review](review/round-1/merged.md) and [verdict](review/round-1/verdict.json).

### Implementation

Three reviewers voted A on all five decisions. The shared blob port lives outside `Features`, puts are proxied and create-only, and the receipt exists only after a signature check and a hash. CSV and Excel are Sep, SpreadCheetah, and Sylvan.Data.Excel. No PDF library is pinned. Browser print does not close task 665's unattended-PDF sentence, and that work stays deferred with S3. This task lands the port, the memory store, `CsvFormula`, `ImportPreviewToken`, the print tokens, and the skill rows. Children `731-001`, `731-002`, and `731-003` carry the adapters, the parsers, and the report page. `ganda repo audit --fix` passed 49 checks, and its released-version check set `<Version>` to `2.0.0-beta.56`. The dark home screen keeps print paper white and print ink dark in [evidence/tokens.png](evidence/tokens.png).

### How to validate

- Smoke: `./bin/dev run`, open http://localhost:63620/ as a signed-out visitor, and read `--twe-print-paper` and `--twe-print-ink` from the loaded stylesheet with the screen dark. Expect `#ffffff` and `#1a1d28`. The sheet in [evidence/tokens.png](evidence/tokens.png) is that computed pair. Notes are in [evidence/readme.md](evidence/readme.md).
- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s) in 139.1s. Full log: `artifacts/dev-logs/build.log`
- `./bin/dev test source/container-apps/web/platform/blobs/memory-blob-store-tests.cs` — passed in 6.4s on the product tree, before this evidence fix. This fix did not edit that file or production code.
- `./bin/dev test source/container-apps/web/platform/documents/document-import-tests.cs` — passed on the product tree, before this evidence fix. This fix did not edit that file or production code.
- `./bin/dev lint-skills` — 17 skills passed, skill specs valid, on the product tree
- `ganda repo audit --fix` — 49 passed, 0 failed. `--fix` left no further diff on this evidence fix.

## Checklist additions

- Deferred, not filed: the S3 package, presigned uploads, an antivirus implementation, a native or unattended or emailed PDF, a headless browser, a job runner (task 728), and a second `RecipientPreferences` type
- `731-001` moves Feedback onto the shared store
- `731-002` adds CSV and Excel import and export
- `731-003` adds the print-sheet report layout

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6
