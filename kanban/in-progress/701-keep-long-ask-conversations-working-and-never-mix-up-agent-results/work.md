## Goal (implementer restatement)

Keep long Ask conversations working and never mix up agent results
An Ask conversation stops working once it is longer than the server accepts, and Retry cannot recover it. Separately, two agent actions that run at the same time can receive each other's result, or nothing.
- Start by reproducing each finding with a failing test. If one does not reproduce, record why and change nothing for it.
- Shorten each text and tool result to its limit, then drop the oldest complete exchanges until the turn and total limits both hold. Count the instructions and tool declarations as well.
- Keep a tool call together with its result, and with the picture turn added for it.
- Tell the person when older parts of the conversation are no longer sent.
- Give each agent call its own result holder. An action started by a person's click must not touch it.
- Reproduce each finding and record the result.
- Test: a conversation over each limit passes through `RelayChatClient` and then the contract's validator.
- Test: the oldest exchange is dropped whole, and no tool result is left without its call.
- Test: a feedback call and a screenshot call overlap, and each gets its own result.
- `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Session

- Implementation by Codex under ganda task work 701.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T23:05:18Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 88a36f89-66e7-4cd9-8c15-b6269ef7584c, max-turns 120, artifacts verdict.json — 2026-12-27T23:08:15Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T23:13:32Z

## Reproduction

Read task 663 challenge round 1 RR-spa-app-02 and RR-spa-app-05. Before production edits, `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/ask-rejection-tests.cs` failed four cases. CompleteAgentChat.Validator rejected 42 turns, 16,001-character user/assistant/result fields, and a request over 256,000 including instructions and a tool. Dispatching a screenshot between feedback success and the caller's read returned ScreenshotRefused in place of ListMyFeedback.Response.

## Results

Ask now shortens oversized text and tool results and removes the oldest complete exchanges from the outgoing request until it fits the server limits. A marker tells the model when a message or tool result is incomplete, so a partial feedback list is identifiable. It uses the validator's character count, keeps tool pictures with their calls and results, and shows a notification when content is omitted. If the latest exchange alone cannot fit, Ask suggests starting a shorter conversation. Ask and WebMCP now capture each action's result separately so overlapping actions and clicks cannot overwrite another caller's response.

### How to validate

- Smoke by sending more than 40 turns in Ask, including a screenshot tool call. Expect a shorter-history notice, the full local transcript and a reply with the current picture available to the model.
- Smoke by pausing a feedback call after its handler writes, running a screenshot call and dispatching another capture directly. Expect the screenshot outcome only on the screenshot call and the feedback list on the original call.
- `./bin/dev build` passed with 0 errors and 0 warnings after correcting TWA0023 names.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/ask-rejection-tests.cs tests/container-apps/web/web-spa-integration-tests/features/application/catalog-agent-test-doubles.cs` ran both project-backed files together. Neither is a standalone JARIBU_MULTI runfile.
  - `ask-rejection-tests.cs` passed all 8 AskRejection tests.
  - `catalog-agent-test-doubles.cs` selected the partial CatalogAgent suite and all 64 tests passed.
- `ganda repo audit --fix` passed 49 checks with 0 failures and 2 warnings. The report mentions the live task 699 and 43 unmatched written paths.

### Fix pass 2 (M1)

- Smoke by sending oversized user text, assistant text and a tool result through the scripted relay. Expect each field to end with the omission marker within 16,000 characters and an emoji spanning the cut to be omitted whole.
- `./bin/dev build` passed with 0 errors and 0 warnings.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/ask-rejection-tests.cs` passed the AskRejection suite through the project runner. This file has no standalone JARIBU_MULTI guard.
- `ganda repo audit --fix` passed 49 checks with 0 failures and 2 warnings concerning live task 699 and 43 unmatched paths.

### Review disposition

- Outcome: clean after 2 rounds, roster `general` (effort 2, then effort 1).
- Final counts: 1 suggestion fixed (M1, the model is now told when text or a tool result was cut), 0 open, 0 wontfix.
- Records: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
