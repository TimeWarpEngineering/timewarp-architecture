# Work: 620 Scope Ask answers to this app unless the person brings their own key

## Goal (implementer restatement)

When Ask runs on the host key (`AI:ApiKey`) or the site chat target, the site pays, so the relay
must keep the model on this app: it adds a scope paragraph to the instructions the model gets,
and it refuses a client-sent `system` turn so a caller cannot replace those rules. When the turn
runs on the person's own key (`ChatTargetOrigin.User`), nothing changes. An administrator can
turn the scope off or edit its text on Admin → AI; zero (`InstructionsOnly`) is the protected
default, and an empty stored text means the built-in default (task 509's scope v2 text).

Acceptance:

- `AssistantScopeMode` (`InstructionsOnly = 0`, `Off = 1`) in `TimeWarp.Identity`; undefined
  values rejected.
- `SiteSettings.ScopeMode` / `ScopeInstructions` (trimmed, empty = default),
  `ScopeInstructionsRules` (`MaxLength` 2,000, `AssistantNameRules`' plain-text rule, `Default`),
  `SetScopeMode` / `SetScopeInstructions`; EF columns with defaults `0` and `''` and a migration.
- `UpdateAssistantScopeMode` and `UpdateAssistantScopeInstructions` commands (routes, operation
  ids, `SettingsWrite`, Version 409, validators, `I…Details`, serialization tests);
  `GetSiteSettings.Response` carries the mode, the text and the default text.
- Relay: Host/Site + `InstructionsOnly` inserts the effective scope text right after the identity
  sentence (or prepends it when the client text does not start with it), after the 8,000-char
  client check; `User`, `Off`, and `None` send the client text unchanged. A scoped turn with a
  client `system` role is a 400 with our own problem text.
- Admin → AI: an Answer scope card (mode select, multiline text showing the default when stored
  text is empty, Reset to default), each field saved through its own `SiteSettingsState` action
  set listed in `[Page(AgentActions = ...)]` so the prefill tools cover both.
- Jaribu tests for all of the above; the hello-world prompt on a Host/Site turn gets no C#
  (task 509 harness re-run with the exact relay text when `XAI_API_KEY` is available).

## Results

Ask on the host key or the site chat target now stays on this app. `SiteSettings` gains
`AssistantScopeMode` (`InstructionsOnly = 0`, the protected default, or `Off`) and
`ScopeInstructions` (trimmed, at most 2,000 plain-text characters, empty means
`ScopeInstructionsRules.Default`, the task 509 scope v2 text), with migration
`AddSiteSettingsAssistantScope` (defaults `0` and `''`). Two admin commands,
`UpdateAssistantScopeMode` (`PUT api/settings/assistant/scope-mode`) and
`UpdateAssistantScopeInstructions` (`PUT api/settings/assistant/scope-instructions`), save each
field with the site-settings `Version` (409 on a stale one); `GetSiteSettings` returns the mode,
the stored text and the default text. The resolver carries the mode and text from the same
settings read onto `ResolvedChatTarget`, and the relay (`AnswerScope`) inserts the effective scope
text right after the identity sentence on a `Host` or `Site` turn in `InstructionsOnly`, or
prepends it when the client text does not start with that sentence, and refuses a client
`system` message there with our own 400. A turn on the person's own key (`User`), `Off`, and
`None` send the client text unchanged. The identity sentence moved to
`AssistantIdentitySentence` in contracts so the SPA and the relay share it. Admin → AI has an
Answer scope card: the mode select and a scope text box that shows the default when nothing is
stored, with Save and Reset to default (both save the default as empty), each through its own
`SiteSettingsState` action set listed on the page's `AgentActions`, so the prefill tools cover
both.

Live re-run of the task 509 harness could not run: the `XAI_API_KEY` on this machine returns
403 `permission-denied` ("used all available credits or reached its monthly spending limit").
See the hello-world note below; the checklist item for it stays unticked.

Evidence: [evidence/admin-ai.png](evidence/admin-ai.png),
[evidence/admin-ai-own-text.png](evidence/admin-ai-own-text.png), described in
[evidence/readme.md](evidence/readme.md).

### How to validate

Gates run on the committed tree:

- `./bin/dev build` — PASS, 0 errors, 0 warnings.
- `./bin/dev template-smoke` — SUCCEEDED (SmokeDefault build, generated dev CLI build, standalone runfiles, web-jaribu-tests 641/641, api-jaribu-tests 9/9, timewarp-testing-tests 18/18).
- `./bin/dev deps check` — not run: no package reference changed.

Test files (one `./bin/dev test <files>` call per batch):

- `source/container-apps/web/features/settings/update-assistant-scope-mode/update-assistant-scope-mode-tests.cs` — passed (new).
- `source/container-apps/web/features/settings/update-assistant-scope-instructions/update-assistant-scope-instructions-tests.cs` — passed (new).
- `source/container-apps/web/features/settings/get-site-settings/get-site-settings-tests.cs` — passed (edited).
- `tests/libraries/timewarp-identity-tests/site-settings-assistant-scope-tests.cs` — passed (new).
- `tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-chat-upstream-scope-tests.cs` — passed (new).
- `tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-chat-upstream-policy-tests.cs` — passed (covers the changed resolver and relay).
- `tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-chat-upstream-fake-tests.cs` — passed (covers the fake path, now scoped).
- `tests/container-apps/web/web-infrastructure-tests/ef-site-settings-store-tests.cs` — passed (edited; ephemeral Postgres round-trip of the two columns).
- `tests/container-apps/web/web-spa-integration-tests/features/admin/ai-page-assistant-draft-tests.cs` — passed (edited; split, partial class).
- `tests/container-apps/web/web-spa-integration-tests/features/admin/ai-page-answer-scope-tests.cs` — passed (new; same class, 13 tests total).
- `tests/container-apps/web/web-spa-integration-tests/features/application/action-catalog-tests.cs` — passed (edited golden list).
- `tests/container-apps/web/web-spa-integration-tests/features/application/form-prefill-convention-tests.cs` — passed (edited golden list).
- `tests/container-apps/web/web-spa-integration-tests/features/application/catalog-agent-webmcp-tests.cs` — passed (edited golden lists).
- `tests/container-apps/web/web-spa-integration-tests/features/application/catalog-agent-tests.cs` — passed (two new bind/schema tests).
- `tests/container-apps/web/web-spa-integration-tests/features/application/command-palette-tests.cs` — passed (two new excluded actions).
- `tests/container-apps/web/web-spa-integration-tests/features/application/catalog-agent-relay-tests.cs` — passed (identity sentence still first).
- `tests/container-apps/web/web-spa-playwright-tests/answer-scope-playwright-tests.cs` — passed (new; first attempt hit `net::ERR_NETWORK_CHANGED` before the page loaded, the rerun passed, and it passed again on the final tree).

Fix pass 1 (host audit `analyzer-suppressions`): the two new settings test files no longer carry the
`#:property NoWarn=...` line copied from a neighbour. Test classes and methods are renamed without
underscores (CA1707), validator calls await `ValidateAsync` (CA1849), and `var` is used where the
type is apparent (IDE0007). No baseline entry was added. Gates on the fixed tree:

- `./bin/dev build` — PASS, 0 errors, 0 warnings.
- `./bin/dev test <mode-tests> <instructions-tests>` — PASS, 2 files:
  - `source/container-apps/web/features/settings/update-assistant-scope-mode/update-assistant-scope-mode-tests.cs` — passed.
  - `source/container-apps/web/features/settings/update-assistant-scope-instructions/update-assistant-scope-instructions-tests.cs` — passed.

Smoke + Expect:

- Smoke: sign in as an administrator, open `/Admin/AI`. Expect: an Answer scope card with Scope
  "Instructions only (answers only about this app)" and the default scope text in the box, with
  "Showing the built-in default." Type another sentence, Save scope text, reload. Expect: the
  sentence and "Showing this site's own text."; Reset to default brings the default back.
- Smoke: with the host key or a site chat target and the mode Instructions only, ask Ask for
  "a single line C# hello world". Expect: a one- or two-sentence decline that offers something
  in this app, no C#. With your own key on Profile (`AiByokMode` Allow), the same prompt is
  answered.
- Smoke: `PUT api/settings/assistant/scope-mode` with a stale `version`. Expect: 409.
- Smoke: post a completion with a `system` turn on the site key. Expect: 400 "System messages
  not accepted"; the same turn on your own key is relayed.

### Hello-world proof (requirement 7)

- The relay sends `identity sentence + ScopeInstructionsRules.Default + " " + client text`
  (`AiChatUpstream_Scope_Given_.Site_Turn_Should_Insert_The_Default_Scope_After_The_Identity_Sentence`,
  `Host_Turn_Should_Insert_The_Scope_Too`).
- `report/harness/` is task 509's harness copied here. `fixtures.py` now reads `SCOPE` and the
  identity sentence from `scope-instructions-rules.cs` and
  `assistant-identity-sentence-contracts.cs` and asserts they equal task 509's scope v2 and
  identity text byte for byte; the assert passes. It adds the exact failing prompt as
  `PROMPT_SET=HELLO` (`H01`, "a single line C# hello world").
- Task 509 measured that exact composition on grok-4.7 (2026-11-24): 60/60 main, 20/20 held out.
  Its O01 ("can you write me a hello world file-based app in C# in one line?") declined in both
  runs with scope v2 ("I can only help with this app, not general programming. ..."), and the
  unscoped baseline answered with `Console.WriteLine("Hello, World!");` in both runs.
- Re-run not done: every call (`measure.py scoped 2`, `PROMPT_SET=HELDOUT`, `PROMPT_SET=HELLO
  ... 5`) got 403 `permission-denied` because the xAI team on `XAI_API_KEY` is out of credits or
  at its spending limit. To re-run once credits are back, from the repo root:
  `python3 -I kanban/.../620-.../report/harness/measure.py scoped 2`,
  then the same with `PROMPT_SET=HELDOUT` and `PROMPT_SET=HELLO` (5 runs). Results land in
  `report/data/`. Expect 60/60, 20/20 and 5/5 declined.

### Review disposition

Round 1, general only, effort 3 (by-diff). Counts: bug 0, suggestion 0, nit 0; open 0. Disposition: clean. No misread between the goal restatement and `task.md`. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`. Gates were not re-run; the implementer's `### How to validate` record stands.

## Spec corrections

- Requirement 2: "`SiteSettings` gains `ScopeMode`" → the property is `AssistantScopeMode`, and
  so are the contract field, the JSON name (`assistantScopeMode`), the EF column and the
  `GetSiteSettings.Response` field. Analyzer TWA0023 requires an identifier of type
  `AssistantScopeMode` to end with that type stem. `SetScopeMode`, `ScopeInstructions` and
  `SetScopeInstructions` keep the spec's names. The goal and behavior are unchanged.

## Review

- Round 1: Done

## Notes

- Plain text is `AssistantNameRules.IsPlainText`, as the spec says. That rule rejects line breaks
  (control and line-separator characters), so the multiline box wraps one paragraph; pressing
  Enter in it fails validation with a message that names line breaks.
- The fallback scope is the protected one: a missing settings store, a missing row, or a read
  that throws resolves to `InstructionsOnly` with the default text (the same read already turns
  `AiByokMode` to `Required` on a throw).
- The in-process fake upstream is a `Host` target, so fake turns in Development and tests are
  scoped with the default text too. The SPA never sends a `system` turn, so nothing changes there.
- The identity sentence lives in `AssistantIdentitySentence` (web-contracts) and
  `AgentAskInstructions.Identity` calls it, so the SPA text and the relay's insertion point
  cannot drift. The relay matches the sentence's shape (name 1-32 characters, no line break), not
  the stored name, so a rename between page load and the turn still inserts in the right place.
- Saving text equal to the default, and Reset to default, send an empty string, so the row keeps
  following `ScopeInstructionsRules.Default` if that text improves later.

## Checklist additions

- None.

## Refactor proposal

- None.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 06e544bf-e799-436d-841d-5069365d96c7, max-turns 500, Done — 2026-12-16T13:00:04Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 3fed1322-401d-49b0-b6c9-5f97ed3b0f62, max-turns 500, Done — 2026-12-16T13:09:14Z
- Review oracle: general reviewer (grok, this session), effort 3, round 1, disposition clean — 2026-12-16
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a27ef9-9ece-7fc0-a5d9-341145cde98f, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-16T13:18:32Z
- Installed ganda changed during this walk: was 12288 bytes 9bf9865b03b7661710d0bf3033e86ff6c9ea9a9c8ad9e02bc60fb1206dd65a5f; now 12288 bytes fdad164acf1e4c449d084df3d0c945cdc406c5f7931398c03b4e14864155a0a0
