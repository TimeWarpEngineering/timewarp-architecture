# Task 635 work

## Goal (implementer restatement)

"AI not configured" belongs on Admin → Setup, and a site that does not want the in-app assistant
(the Ask panel) can turn it off at runtime. No template flag; agent links, agent tokens, WebMCP,
metering and agentic checkout are unchanged.

1. Setup row: a setup checklist catalog entry for "the assistant has no chat target" (no host AI
   configuration `AI:Endpoint`/`AI:Model`/`AI:ApiKey` and no site chat target), using the Ask
   panel's notion of "configured", with a sentence that says what a user sees, linking to
   Admin → AI, dismissable.
2. Assistant off is a site setting: "assistant enabled" (default on), editable on Admin → AI.
   "This is intended" on the Setup row turns it off; the row stays hidden while it is off;
   turning it back on brings the row back if AI is still not configured. Fit the dismissal model
   and record in the catalog Design region whether the row uses the intended store or reads the
   setting; generalize `Authentication` names only if needed and say so in Results.
3. Off means gone from the UI: no Ask button or panel for anyone, page-assist entry points that
   open it are hidden, agent-chat endpoints refuse with a named problem (not a 503 "AI not
   configured"); Admin → AI still shows its controls.
4. Members don't see setup instructions: with the assistant on but not configured, a user without
   `settings.write` sees a plain message with no commands, config keys or secrets id; an
   administrator still sees today's setup hint plus a link to Admin → AI.
5. Agent-facing surfaces (WebMCP page facts, agent-page-facts) report the assistant's state where
   they describe the Ask panel.

Checklist items:

- Setup catalog row for an unconfigured assistant, linking to Admin → AI
- "Assistant enabled" site setting (default on), on Admin → AI; "This is intended" turns it off
- Assistant off: no Ask button or panel, entry points hidden, agent-chat endpoints refuse with a named problem
- Not configured: members see a plain message; admins see the setup hint and a link
- Agent-facing page facts reflect the assistant's state
- Tests: row shown or hidden for each state; off hides the UI and refuses the endpoints; member vs admin message; turning back on restores the row
- Migration if the setting is stored in Postgres; the `!postgres` variant still works
- `dev build` 0/0; affected tests; `dev template-smoke --matrix`; `ganda repo audit`

## Results

"AI not configured" is now a row on Admin → Setup, and an administrator can turn the in-app
assistant (Ask) off for the whole site. The new row reads "The Ask assistant isn't set up, so it
can't answer anyone." and links to the new "Ask on this site" section on Admin → AI. It shows
when the assistant is on, there is no host AI target (`AI:Endpoint`/`AI:Model`/`AI:ApiKey`) and
no site chat target, and the site is not in "Required" bring-your-own-key mode. The check is the
same one the Ask panel uses (`ISiteChatTarget` plus the dev/test fake upstream), behind a new
`IAssistantChatTargetCheck`. Pressing "This is intended" on that row turns the assistant off.
It does not store a dismissed id: the row reads the new `SiteSettings.AssistantEnabled` setting
(default on, new Postgres column with migration `AddSiteSettingsAssistantEnabled`), so it stays
hidden while Ask is off and comes back when Ask is turned on again and AI is still not set up.
The catalog Design region records this. When Ask is off:

- the app-bar Ask button, the docked panel and the Ctrl-K Ask row are gone for everyone, and
  `OpenAskPanel` does nothing;
- `GetAgentChatConfiguration` and `CompleteAgentChat` answer a named problem
  `urn:timewarp:problem:assistant-off` (409 "Assistant turned off"), not a 503;
- Admin → AI still shows every control, plus a button to turn Ask back on (new
  `UpdateAssistantEnabled` command, `PUT api/settings/assistant/enabled`, operation
  `assistant-enabled.update`, SettingsWrite);
- `GetAssistantIdentity` (anonymous) carries `Enabled`, so the SPA knows before anyone signs in;
- the WebMCP `page_context` envelope has `assistant: { name, enabled, readiness }`, where
  readiness is `Off` when Ask is off, and the site-settings agent page facts carry
  `siteSettings.assistantEnabled`.

When Ask is on but not set up, a caller without `settings.write` now gets a plain message ("The
assistant isn't available yet.") with no command, config key or secrets id. The server sends no
setup command to that caller (`CanSetUp` false). An administrator still sees today's setup hint
plus a new "Open Admin → AI" button.

Names: `AuthenticationWiring` and `AuthenticationSetupChecklist` are not renamed. The checklist
already holds a non-authentication row (passkey host), and renaming would touch every Setup
handler and test for no behavior change. The only addition is
`AuthenticationWiring.AssistantHasChatTarget`. Its Design note says the name is kept.

Decisions worth a look in review:

- the row is hidden in `Required` BYOK mode, because there each person brings their own key and
  the site does not need a target;
- the refusal is 409 with a problem type, so the SPA probe maps it to a new `Off` readiness;
- the Ask button can show for a moment on first load, until `GetAssistantIdentity` answers;
- the toggle command implements no `I*Details` interface on purpose, so FormPrefill derives no
  Prefill tool for a one-click switch (see its Design region).

Evidence (`evidence/readme.md`):

- [evidence/admin-setup.png](evidence/admin-setup.png): the new Setup row.
- [evidence/agent-ask-admin.png](evidence/agent-ask-admin.png): the admin's not-configured panel
  with "Open Admin → AI".
- [evidence/time-warp-page-assistant-off.png](evidence/time-warp-page-assistant-off.png): after
  "This is intended", the row is gone and there is no Ask button.
- [evidence/admin-ai.png](evidence/admin-ai.png): "Ask on this site" switched off.
- [evidence/agent-ask-member.png](evidence/agent-ask-member.png): the member's plain message.

### How to validate

Gates run on this tree:

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test <files>`: one call over the files below. All passed; the two that failed on the
  first run were fixed and rerun.
  - `source/container-apps/web/features/settings/assistant-setup-row-tests.cs` (new): passed on the
    rerun, after an IDE0007 fix.
  - `source/container-apps/web/features/settings/update-assistant-enabled/update-assistant-enabled-tests.cs`
    (new): passed.
  - `source/container-apps/web/features/settings/get-site-settings/get-site-settings-tests.cs`: passed.
  - `source/container-apps/web/features/settings/mark-authentication-setup-intended/mark-authentication-setup-intended-tests.cs`:
    passed.
  - `source/container-apps/web/features/settings/passkey-host-setup-row-tests.cs`: passed.
  - `source/container-apps/web/features/settings/update-site-settings/update-site-settings-tests.cs`: passed.
  - `source/container-apps/web/features/agent-chat/complete-agent-chat/complete-agent-chat-tests.cs`: passed.
  - `source/container-apps/web/features/agent-chat/get-agent-chat-configuration/get-agent-chat-configuration-tests.cs`:
    passed.
  - `tests/container-apps/web/web-infrastructure-tests/ef-site-settings-store-tests.cs`: passed.
  - `tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-chat-upstream-key-tests.cs`:
    passed. It uses the edited `ai-chat-upstream-fixture.cs`.
  - `tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-chat-upstream-policy-tests.cs`:
    passed. It uses the edited fixture.
  - `tests/container-apps/web/web-spa-integration-tests/features/application/assistant-off-tests.cs`
    (new): passed on the rerun, after a test-data fix.
  - `tests/container-apps/web/web-spa-integration-tests/features/application/action-catalog-tests.cs`: passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/application/agent-ask-readiness-tests.cs`: passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/application/ask-starter-prompts-tests.cs`: passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/application/command-palette-tests.cs`: passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/application/assistant-identity-tests.cs`: passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/application/form-prefill-convention-tests.cs`: passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/application/catalog-agent-webmcp-tests.cs`: passed.
  - `tests/container-apps/web/web-spa-playwright-tests/assistant-off-playwright-tests.cs` (new): passed.
    It writes the evidence shots.
  - `tests/container-apps/web/web-spa-playwright-tests/ask-sign-in-test-fixture.cs` (edited) is a
    fixture, not a test file. The nightly Playwright run covers it.
- `./bin/dev template-smoke`: the `--matrix` run did not fit one 10-minute foreground call, so
  each variant ran on its own with `--variant`. All 8 passed: SmokeDefault, SmokeNoPostgres,
  SmokeNoApi, SmokeNoWeb, SmokeNoGrpc, SmokeNoYarp, SmokeNoApiNoGrpc and SmokeWebOnly.
- `ganda repo audit --fix`: clean (see the commit).

Fix pass 2 (CI red, `ci (integration)` run 50210749026): `site-settings-endpoint-tests.cs`
`Anonymous_Assistant_Identity_Should_Return_Only_Name_And_Avatar` pinned the public identity
JSON to `["avatar", "name"]`; this task adds `enabled` to `GetAssistantIdentity.Response` on
purpose. The test is renamed `..._Should_Return_Only_Name_Avatar_And_Enabled` and now expects
`["avatar", "enabled", "name"]`; its Purpose and Design regions say so. Gates on this tree:

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `tests/container-apps/web/web-server-integration-tests/features/settings/site-settings-endpoint-tests.cs`:
  not a standalone runfile (no `#if !JARIBU_MULTI` guard); ran its class with
  `./bin/dev test --project web-server-integration-tests --filter-class SiteSettingsEndpoints`:
  PASS, 17 of 17.
- `ganda repo audit --fix`: clean (see the commit).

Smoke:

1. `dev run` with no `AI:ApiKey` and no site chat target. Sign in with the first passkey
   (Administrator) and open Admin → Setup.
2. Expect the row "The Ask assistant isn't set up, so it can't answer anyone." Its link opens
   Admin → AI at "Ask on this site".
3. Open Ask. Expect "AI not configured", the setup command and an "Open Admin → AI" button.
4. Press "This is intended" on the assistant row. Expect the row and the app-bar Ask button to
   go, and the Ctrl-K palette to have no Ask row.
5. While signed in, `GET /api/agent-chat/configuration` and `POST /api/agent-chat/completions`
   answer 409 with type `urn:timewarp:problem:assistant-off`.
6. Open Admin → AI. Expect "Off. Nobody sees Ask on this site." Press "Turn the assistant on".
   Expect the Ask button back, and Admin → Setup shows the assistant row again.
7. Sign in as a second account (a member) and open Ask. Expect "The assistant isn't available
   yet." with no `dotnet user-secrets` command, no `AI:`/`AI__` key and no secrets id.

Review disposition: clean. Round 1, roster general, effort 3, raised no findings. Round 2, roster general, effort 1, reviewed the delta since round 1 (the public assistant-identity JSON pin in `site-settings-endpoint-tests.cs`, and the kitchen note for CI run 50210749026) and re-opened `evidence/time-warp-page-assistant-off.png`, `evidence/admin-ai.png`, and `evidence/agent-ask-admin.png`. Counts: bug 0, suggestion 0, nit 0, all open 0. No wontfix and no escalation. The goal restatement matches the task. Paths: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`. Round 2 did not re-run build, test, or audit. Fix pass 2 already records `./bin/dev build` (0/0), `./bin/dev test --project web-server-integration-tests --filter-class SiteSettingsEndpoints` (17 of 17), and `ganda repo audit --fix` clean.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 5a8c6759-629a-4cb3-8438-ddb97f8570f9, max-turns 500, Done — 2026-12-18T02:27:16Z
- Review oracle: general reviewer, effort 3, round 1, disposition clean — 2026-12-18
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a286fa-da62-7392-9a4d-5cfb18eb6ea2, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-18T02:36:19Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 3798eb4a-c4dc-47bc-9c2f-fda62eb218eb, max-turns 500, Done — 2026-12-18T03:00:00Z
- Review oracle: review-2 by reviewer-grok (grok, vendor xai, model grok-4.7), session 01a28718-5850-7392-8fd0-9ed6ac7b4ff5, effort 1, turn cap 80, artifacts round-2/general.md, round-2/merged.md, disposition.md — 2026-12-18

## Review

- Round 1: Done
- Round 2: Done
