## Session

- 2026-12-26 implementer-codex, uncapped
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T02:09:09Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 03ffd777-6d8d-44e1-9690-d0c9fb98763d, max-turns 80, artifacts verdict.json — 2026-12-26T02:11:20Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T03:47:04Z

## Goal (implementer restatement)

Omit the Feedback link from default Ask scope instructions without Postgres
With a host chat key, InstructionsOnly mode and empty stored instructions, AnswerScope.InstructionsFor suggests /Feedback even when the generated app has no such page. The shared TimeWarp.Identity package has no postgres flag. Supply the variant default in the app and keep the measured wording for apps with Feedback.
- Omit the Feedback clause from the NoPostgres relay default and the DefaultScopeInstructions returned by GetSiteSettings and UpdateAssistantScopeInstructions.
- Keep explicit site instructions and the Postgres default unchanged.
- Test both variants for agreement between the relay and settings, including reset to empty. Expect /Feedback only in the Postgres default.
Task 694 round 1 M3. See ScopeInstructionsRules.Default and task 509 for the measured wording.

## Fix pass 2

- M1. Exercised the packed default and no-Postgres apps.
- M2. Removed the public one-argument Effective overload. Callers must now supply the app default. The identity tests cover both choices.
- M3. Explained why the app selects the default and which wording was measured.

## Results

The web app selects one Ask default for the relay, GetSiteSettings and UpdateAssistantScopeInstructions. Without Postgres the decline ends after “suggest one thing you can do here.” Postgres retains the exact wording measured in task 509. Explicit site text still takes precedence, and clearing it restores the selected default. Callers of ScopeInstructionsRules.Effective must now pass the default explicitly.

### How to validate

- Smoke both generated variants with a host key and InstructionsOnly. Read settings, save “Only the counter.”, then reset to empty and capture the relay instructions.
- Expect both settings responses to advertise the same default the relay uses after reset. Only the Postgres default contains /Feedback. The custom turn uses “Only the counter.” in both variants.
- `./bin/dev build` passed with zero warnings and errors on the fix pass.
- `./bin/dev test source/container-apps/web/features/settings/get-site-settings/get-site-settings-tests.cs source/container-apps/web/features/settings/update-assistant-scope-instructions/update-assistant-scope-instructions-tests.cs` passed both runfiles.
  - get-site-settings-tests.cs passed the settings snapshot checks.
  - update-assistant-scope-instructions-tests.cs passed the write and reset checks including host relay agreement.
- `./bin/dev test tests/libraries/timewarp-identity-tests/site-settings-assistant-scope-tests.cs tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-chat-upstream-scope-tests.cs` passed both selected classes through their projects (neither file is a standalone runfile).
  - site-settings-assistant-scope-tests.cs passed for both defaults, including null, empty, whitespace and explicit text.
  - ai-chat-upstream-scope-tests.cs passed with Postgres enabled.
- ai-page-answer-scope-tests.cs compiled. CI runs this project test (no JARIBU_MULTI guard).
- answer-scope-playwright-tests.cs compiled. Nightly CI runs this browser test (no JARIBU_MULTI guard).
- `./bin/dev template-smoke --variant SmokeNoPostgres --app-tests` passed. The packed app ran 604 web Jaribu tests and all eight generated test projects, including 738 web server integration tests and 61 Playwright tests. The earlier task 131 processing issue did not recur in the packed template.
- `./bin/dev template-smoke --matrix` passed all eight variants, including SmokeDefault and SmokeNoPostgres.
- `ganda repo audit --fix` passed all 47 checks with zero warnings.

### Review disposition

- Two rounds, effort 1, roster general. Disposition: clean.
- Final counts: 0 open, 3 fixed (1 bug, 1 suggestion, 1 nit), 0 wontfix.
- Records: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
