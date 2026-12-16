# Work

## Goal (implementer restatement)

The design-system page contract checks that a source product name never appears in the rendered page or in that feature's source. That check is for this template repository. It must not ship inside a generated app.

An app created with a name the check would reject (the name is split in source so the client-name scan does not see it) must still pass those contract tests with no hand edit. The rest of the contract stays. Only the two assertions and the helper that builds the name leave the generated output.

The check still runs when this repository builds and tests. Other guards that name one product and would ship in a generated app get the same treatment, or get recorded if they are a different kind of problem.

## Results

The design-system page contract still checks, in this repository, that a guarded product name is absent from the rendered page and from that feature's source. Those two assertions, the helper that composes the name, and the SPA test project's `templateRepository` constant sit in regions generation strips, so a generated app keeps the rest of the contract. A probe `dotnet new` with the guarded name leaves the contract methods in place, writes that name where the template's source name was, and drops the helper and the conditional. A scan of shipping `.cs` and `.razor` files fails if another one-line literal `string.Concat` or string `+` chain composes a client name outside a template-repository region. Playwright tests that hard-code the template brand are task 625: source-name replacement rewrites that brand, and they are a different problem. The probe reads the three generated files. It does not restore, build, or run the generated SPA tests. `./bin/dev deps check` was skipped because `./bin/dev --capabilities` has no deps command. The test project references `TimeWarp.Amuru.Tools` at the version already pinned in `Directory.Packages.props`.

### How to validate

Smoke: `./bin/dev build`, then the contract tests and the name-guard generation tests.

Expect: the build is 0 errors and 0 warnings. In this repository the contract tests still pass, including the absence checks. The probe generation succeeds, the generated contract still names `List_Every_Part_In_Page_Order` and `Keep_Stored_Choices_On_The_Form_Fields_Only`, the generated files contain the guarded name and do not contain the helper or the template-repository directives, and the shipping-source scan reports no composed client name outside those regions.

- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s) in 110.7s.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/design-system/design-system-page-contract-tests.cs tests/container-apps/web/web-spa-integration-tests/features/design-system/design-system-page-contract-test-fixture.cs` — PASS `DesignSystemPage_Should_` in 11.7s. Not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it.
- `./bin/dev test tests/tools/dev-cli-tests/design-system-name-guard-generation-tests.cs` — PASS `Generate_Given_` in 7.3s and `ShippingSources_Given_` in 6.0s. Not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it.
- `./bin/dev deps check` — skipped. `./bin/dev --capabilities` lists no deps command.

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

## Review

- Round 1: Blocked — open M1
