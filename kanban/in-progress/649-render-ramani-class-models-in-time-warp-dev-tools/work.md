## Goal (implementer restatement)

Make DevTools Diagrams show the actual Ramani class models already defined in the architecture template. Task 648 shipped Diagrams with only Muundo's Observed packages because a trial of the Ramani reader could not resolve the app's domain profile and stereotypes. Render models from their C# definitions in the existing catalog.
- Reproduce and diagnose Ramani's model-reader failure against the real solution, including project and metadata reference resolution as applicable. Fix the cause without suppressing reader diagnostics, using pre-generated SVGs, or changing valid domain semantics to hide the error.
- Register a compatible Ramani DevTools provider alongside Muundo. Keep Observed packages, State, Repo Explorer and About functional and preserve the existing development-only Aspire and template-feature behavior.
- Verify the actual development catalog includes and renders all real Ramani class-model definitions in the solution, including Roles, Agent Human Links, Profiles, Ledger and identity credentials. Ensure navigation and first selection are usable and verify source-backed rendering in a generated web app.
- Add focused regression coverage for the real model reader and catalog/rendering failure. Run the changed tests and repo build and template-smoke gates. Record the observed model inventory and visual evidence.

## Session

Investigating the development host against the template solution and generated web app.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-22T11:12:55Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 014b751b-4dab-4d57-a6bc-cda4bdc7365e, max-turns 80, artifacts verdict.json — 2026-12-22T11:14:57Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-22T11:21:24Z

### Fix pass 2

- M1. Document Ramani class models, project dependencies and when to reload Diagrams.
- M2. Explain the domain reader registration and the Diagrams smoke assertions in their Design regions.

### Reader diagnosis

- A temporary runfile passed the real agent-human-links-model.cs to RamaniClassModelReader from TimeWarp.Ramani.DevTools 1.0.0-beta.34. With no workspace involved it returned no SVG, CM010 on line 16 and CM015 for AggregateRoot on line 19.
- RamaniSourceCompilation.Create builds a compilation from one source file and global usings. LoadReferences supplies framework metadata and the Ramani assembly closure. The domain profile is a separate source input in web-domain and web-infrastructure. Identity's CompileDomainProfile target rewrites its namespace. Adding a project reference to the host would leave that reader compilation unchanged.
- The first catalog run with profile resolution exposed CM015 at Profiles lines 35 and 36. The two column lengths are constants defined in profile-avatar-limits-ids.cs in web-ids. The adapter now includes that source for references to ProfileAvatarLimits. No model, diagnostic filter or generated drawing changed.
- The solution workspace still reports unmatched metadata references to api-contracts and web-contracts. YARP and AppHost reference those projects with Private=false and ExcludeAssets=runtime. These messages remain visible and are independent of the single-file reader failure.
- This adapter supports the current file-scoped model and dependency namespaces. Reload Diagrams after editing a shared input alone. The catalog watches individual model files and does not track these cross-file dependencies.

### Inventory

Playwright selected each sidebar button on the Release development host and checked the heading and nonzero SVG width. All 17 entries drew with text and no error badge.

- Web (10) — agent-human-links, feedback-attachment-bytes, feedback-attachments, feedback-items, ledger, principal-agent-scope-grants, principal-role-assignments, profiles, protected-secrets, roles.
- Identity (3) — credentials, principals, site-settings.
- Test models (3, hidden by default) — gadgets, two-ids, widgets.
- Solution (1) — Observed packages.

## Results

DevTools Diagrams now draws the app's Ramani class models alongside Muundo's Observed packages. The host supplies the domain profile, Identity namespace and avatar limits from the selected repository to Ramani's published reader. The Aspire smoke test checks the real catalog for model errors and verifies that the first selection renders a class SVG.

### How to validate

- Smoke — run the development app, open DevTools Diagrams and select Credentials. Toggle Show source, then select Profiles in a generated web app.
- Expect — [Agent Human Links](evidence/diagrams.png) opens with a drawing, [Credentials](evidence/credentials.png) points to line 10 and [generated Profiles](evidence/generated-profiles.png) shows both classes. State, Repo Explorer and About remain accessible.
- `./bin/dev check-version` passed at 2.0.0-beta.45.
- `./bin/dev build` passed with 0 errors and 0 warnings after correcting TWA0023 names. Fix pass 2 also passed with zero errors and warnings.
- `./bin/dev test tests/container-apps/aspire/aspire-tests/ingress-smoke-tests.cs --no-build --verbose` passed all 13 tests across two classes on both the implementation and fix pass 2. This is a project test without a standalone guard. The first run caught the Profiles error badge before the web-ids fix.
- `./bin/dev template-smoke` passed generated build, CLI, standalone and Jaribu aggregator checks. The temporary generated repository has no HEAD, so its internal build log includes Git metadata warnings.
- Playwright CLI against the Release development hosts passed all 17 repository entries and all 11 default visible SmokeDefault entries (10 web models and Observed packages). Identity ships as a package there. Renaming DisplayName to DisplayNameLive649 in the generated Profiles definition changed the live SVG without a rebuild. Restoring the file restored the label.
- `ganda repo audit --fix` passed all 47 checks with zero warnings and failures on both passes.

### Review disposition

- Clean after two rounds with one general reviewer (effort 1).
- Final counts are 0 open, 2 fixed (M1 suggestion, M2 nit) and 0 wontfix.
- Findings are in `review/round-1/` and `review/round-2/`.

## Review

- Round 1: Blocked — open M1, M2
- Fix pass 2 addressed M1 and M2 in the README, home page Markdown and both Design regions. No runtime behavior changed.
- Round 2: Done
