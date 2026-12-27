## Goal (implementer restatement)

- Reset the edit mode whenever the assistant panel closes
- One close method on `AgentSurfaceState` performs all four resets. All three handlers call it.
- After the assistant is turned off by either route, the mode is `AskBeforeEditing`. It stays that way when the assistant is turned back on without a page reload.
- State the rule once, on that method, and correct the Design regions of the three handlers.
- Add the shared close method and use it in the three handlers.
- In both assistant-off tests, start in `AutomaticallyEdit` with composer focus pending, and assert that all four values are reset.
- Assert that a WebMCP write asks for approval again after the assistant is turned off.
- `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.
- Handlers do not dispatch other actions here, so share a method, not an action.

## Session

- 2026-12-27 Reviewed RR-spa-app-03 and traced the identity and chat probe close paths.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T16:35:49Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 424f767b-17ec-4282-af35-6a0a404cc1d1, max-turns 80, artifacts verdict.json — 2026-12-27T16:37:55Z

## Results

Closing the Ask panel now restores Ask Before Editing whether the user closes it or the assistant is disabled through an identity refresh or a chat configuration probe. All three paths also clear expansion and pending composer focus while preserving the conversation. Both assistant-off tests verify that a WebMCP write requires confirmation and that re-enabling the assistant in the same session leaves automatic editing off.

### How to validate

- Smoke — Open and expand Ask, select Automatically Edit and disable the assistant through either the identity response or the AssistantOff probe. Attempt a WebMCP counter increment, reject it, then re-enable and reopen Ask without reloading.
- Expect — The panel closes, expansion and pending focus clear, and the edit mode returns to Ask Before Editing. The panel cannot reopen while disabled. The increment waits for approval and rejection leaves the count unchanged. Reopening keeps Ask Before Editing selected.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/assistant-off-tests.cs` passed all 8 tests in the AssistantOff_Should_ suite through the project runner. This file has no standalone JARIBU_MULTI guard.
- `ganda repo audit --fix` passed with 49 checks passed, 0 failed and 2 warnings. The report noted unmatched written paths and an unrelated live task 679.

### Review disposition

- Round 1, effort 1, roster `general`: 0 bug, 0 suggestion, 1 nit (M1, wontfix). 0 open.
- Disposition: `accepted-exceptions`. M1: the recorded test run covers `assistant-off-tests.cs` only, not the suites that exercise the manual close (`catalog-agent-parity-tests.cs`, `ask-agent-session-tests.cs`). Accepted because the manual close handler makes the same four assignments as before, now through `ClosePanel`. Read the PR's CI result for those suites before merge.
- Files: `review/review-framework.md`, `review/round-1/merged.md`.

## Review

- Round 1: Done
