## Goal (implementer restatement)

- Give the agent id rule its own diagnostic id. Renumber the rule in this repository to TWA0058, or the next free id.
- RR-basecall-01: TWA0055 names two unrelated rules in one compilation.
- Keep TWA0055 for the rule in TimeWarp.SourceGenerators, override-calls-base-analyzer.cs, and preserve the exempt_methods settings.
- Change the id in source/analyzers/timewarp-architecture-convention-analyzers/agent-id-reference-analyzer.cs, the release notes and the shipped skills.
- List TWA0055 in this repository's id ledger as owned by TimeWarp.SourceGenerators.
- Check that each place still looks as described before changing it. The review read snapshot 55e110f47.
- This card is also recommendation T29 of the repository review in task 663. Do not file it twice.
- Change only what this card names. Stop before a release.

## Session

- 2026-12-26, task 706. Confirmed the agent rule and the override exemption share TWA0055. The convention analyzer ledger lists TWA0058 as free.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T17:07:34Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 8dec9ece-a7b2-4444-a3f5-c6e2c4ed7b8f, max-turns 80, artifacts verdict.json, disposition.md — 2026-12-26T17:09:43Z

## Results

AgentIdReferenceAnalyzer now reports TWA0058 for agent-visible typed ids without a list query. TWA0055 stays with the TimeWarp.SourceGenerators override rule, so existing override exemptions still apply and the two warnings can be configured independently. The diagnostic ledger, shipped contract references and analyzer test expectations now agree.

### How to validate

- Smoke with an agent-visible action taking a typed id without a referenceable list query. Expect TWA0058 on the id. Add the list query and expect the warning to disappear. An override that omits its required base call still uses TWA0055.
- `./bin/dev build` passed with zero warnings and zero errors.
- `./bin/dev test tests/analyzers/timewarp-architecture-analyzers-tests/agent-id-reference-analyzer-tests.cs` passed all 15 tests. This is a project test file without a standalone JARIBU_MULTI guard. The CLI selected its class.
- `./bin/dev lint-skills` passed all 17 skills and both eval specs with the pinned vally 0.19.0 installed temporarily because the active Node shim lacked vally.
- `./bin/dev check-version` passed for 2.0.0-beta.47 against published 2.0.0-beta.46.
- `./bin/dev template-smoke` passed. Both generated skill references use TWA0058. The generated build logged Git metadata warnings because its temporary repository had no HEAD.
- `ganda repo audit --fix` passed with 49 checks passed, zero failures and two warnings. The report noted 42 unmatched written paths and a separate claim for task 710.

### Review disposition

- Round 1, effort 1, roster `general`, reviewed commit 280ff31bd393de8e4f14571ea4541ee91e702dfe.
- Disposition: accepted-exceptions. Bugs 0, suggestions 0, nits 1 (`wontfix`), open 0.
- M1 (nit, `wontfix`): the analyzer package `<Description>` still names the range TWA0002–TWA0056. It already missed TWA0057, and this card limits changes to the places it names.
- `BannedSymbols.txt` also changed: its line now matches the `ganda repo audit --fix` baseline text (`tw-amuru`).
- Files: `review/review-framework.md`, `review/round-1/`, `review/disposition.md`.

## Review

- Round 1: Done
