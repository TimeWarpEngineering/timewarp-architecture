# Work

## Goal (implementer restatement)

The design-system page contract checks that a source product name never appears in the rendered page or in that feature's source. That check is for this template repository. It must not ship inside a generated app.

An app created with a name the check would reject (the name is split in source so the client-name scan does not see it) must still pass those contract tests with no hand edit. The rest of the contract stays. Only the two assertions and the helper that builds the name leave the generated output.

The check still runs when this repository builds and tests. Other guards that name one product and would ship in a generated app get the same treatment, or get recorded if they are a different kind of problem.

The check that a composed client name stays inside a template-repository region covers every `.cs` and `.razor` file generation keeps. That set is this repository minus the unconditional excludes in `.template.config/template.json`. `tools/dev-cli` is in that set, because the template ships it. A file those excludes name is not checked.

## Results

The design-system page contract still checks, in this repository, that a guarded product name is absent from the rendered page and from that feature's source. Those two assertions, the helper that composes the name, and the SPA test project's `templateRepository` constant sit in regions generation strips, so a generated app keeps the rest of the contract. The helper's region has a blank line on only one side, so stripping it does not leave two blank lines and the generated app builds. A probe `dotnet new` with the guarded name leaves the contract methods in place, writes that name where the template's source name was, drops the helper and the conditional, and leaves no pair of blank lines in the generated contract files. The scan that catches another one-line literal `string.Concat` or string `+` chain composing a client name follows `.template.config/template.json`: it walks every `.cs` and `.razor` file generation keeps, including `tools/dev-cli`, and skips the unconditional excludes. A file that exclude list names is not scanned. Playwright tests that hard-code the template brand are task 625: source-name replacement rewrites that brand, and they are a different problem. The probe reads the three generated files. It does not restore, build, or run the generated SPA tests. `./bin/dev deps check` was skipped because this change edits no package reference.

### How to validate

Smoke: `./bin/dev build`, then the name-guard generation tests and the design-system page contract tests.

Expect: the build is 0 errors and 0 warnings. The probe generation succeeds, the generated contract still names `List_Every_Part_In_Page_Order` and `Keep_Stored_Choices_On_The_Form_Fields_Only`, the generated files contain the guarded name, do not contain the helper or the template-repository directives, and do not contain two blank lines in a row. The shipping-source scan reports no composed client name. The scan includes `tools/dev-cli/dev.cs` and the design-system fixture, and it does not include `tools/dev-cli/services/client-name-scan.cs`. The contract tests pass in this repository.

- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s) in 155.0s.
- `./bin/dev test tests/tools/dev-cli-tests/design-system-name-guard-generation-tests.cs tests/container-apps/web/web-spa-integration-tests/features/design-system/design-system-page-contract-tests.cs` — PASS.
- `tests/tools/dev-cli-tests/design-system-name-guard-generation-tests.cs` — PASS `Generate_Given_` in 10.0s and `ShippingSources_Given_` in 6.1s. Not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it. `design-system-name-guard-generation.cs` and `shipping-source-scan.cs` declare no test class; this file covers them.
- `tests/container-apps/web/web-spa-integration-tests/features/design-system/design-system-page-contract-tests.cs` — PASS `DesignSystemPage_Should_` in 11.8s. Not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it. `design-system-page-contract-test-fixture.cs` declares no test class; this file covers it.
- `./bin/dev deps check` — skipped. This change edits no package reference.

### Review disposition

- Rounds: 3. Roster: general (review oracle, claude-opus-5-5), effort 2 in rounds 1 and 2, effort 1 in round 3.
- Final counts: bug 0; suggestion 1 fixed (M1); nit 2 wontfix (M2, M3); open 0.
- Disposition: `accepted-exceptions`. M2 wontfix: the shipping scan walks a conservative superset of what the template pack ships (it also reads `evals/`, `goldens/ingress`, and one `kanban/done` research script), so it never misses a shipped file. Intersecting the walk with the pack csproj would add a second parser to keep in sync. M3 wontfix: no `template-smoke` run is recorded after fix-3, but the failed CI run's only error was the IDE2000 that fix-3 removes, and PR CI re-runs `template-smoke` before the host `ci` node allows the merge.
- Files: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`, `review/round-3/general.md`, `review/round-3/merged.md`, `review/disposition.md`.

## Checklist additions

None.

## Refactor proposal

None.

## Spec corrections

None.

## Session

- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a28006-5ba7-7e30-a60b-43f146089996, max-turns 500, Done — 2026-12-16T18:28:18Z
- Review oracle round 1: general reviewer (claude-opus-5-5, effort 2, roster general). 1 open suggestion (M1: the shipping-source scan leaves out `tools/dev-cli`). Fix pass requested. Files: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`. The goal restatement matches the task; no misread. — 2026-12-17
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session f8e05d1b-cf7d-40c6-b24c-536f3c7cbacd, max-turns 120, artifacts general.md, merged.md — 2026-12-16T18:30:55Z
- Implement-fix-2: the shipping scan reads the unconditional excludes from `.template.config/template.json` and walks every `.cs` and `.razor` file generation keeps, including `tools/dev-cli`. M1. — 2026-12-17
- Implement oracle: implement-fix-2 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2801f-3b59-7922-9e70-2bd112a4a573, max-turns 500, Done — 2026-12-16T18:43:31Z

- Review oracle round 2: general reviewer (claude-opus-5-5, effort 2, roster general). M1 verified fixed. New nit M2 (the scan walks a superset of shipped files) marked wontfix. Disposition `accepted-exceptions`, 0 open. The goal restatement's new scan paragraph matches checklist item 2; no misread. — 2026-12-17
- Implement-fix-3: template-smoke failed IDE2000 because the helper region had a blank line on both sides. The blank line before the region is removed, and the generation probe rejects two blank lines in a row in the generated contract files. — 2026-12-17
- Implement oracle: implement-fix-3 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a28140-49ab-76c3-bcd4-bc1b2f837ecb, max-turns 500, Done — 2026-12-16T23:55:54Z
- Review oracle round 3: general reviewer (claude-opus-5-5, effort 1, roster general), reviewing the fix-3 delta `ab1634f5f`. The IDE2000 fix is verified against CI run 49932433372, whose only error it removes. New nit M3 (no `template-smoke` run recorded after fix-3) marked wontfix, because PR CI gates that. Disposition `accepted-exceptions`, 0 open. The goal restatement matches the task; no misread. — 2026-12-17

## Review

- Round 1: Blocked — open M1
- Round 2: Done
- Round 3: Done
## Parked

2026-12-16 at ci: No CI checks ran on PR #830 into fix/crunchit-regen (waited 10m; saw no workflow run for head 99702d7); a workflow on fix/crunchit-regen triggers pull_request, but no check registered; checked .github/workflows/workflow.yml on fix/crunchit-regen: its pull_request trigger has no paths filter, so a filter is not the cause; GitHub starts no pull_request run while a pull request conflicts with its base, and a later push to fix/crunchit-regen starts none; once the head merges cleanly with fix/crunchit-regen, a push to the head starts a run. Refusing merge. Exception only: --allow-no-ci merges unverified.

No failing command output.
