# AI not configured is a Setup row, and the assistant can be turned off

## Description

Today "AI not configured" shows only inside the Ask panel (`AgentAsk.razor`, `AgentAskNotConfigured`),
with `dotnet user-secrets` commands and the secrets id. Admin → Setup, the administrator's list of
states to decide or fix (task 615), doesn't mention it. A site that doesn't want the in-app
assistant at all, such as a landing page, has no way to say so: the Ask button stays and every
visitor who opens it sees the setup error.

Decision (Steven 2026-12-18): no template flag. The assistant stays in every generated app, and
turning it off is a runtime choice the administrator makes. Only the in-app assistant (Ask panel)
is in scope. Agent links, agent tokens, WebMCP, metering, and agentic checkout are unchanged.

## Requirements

1. **Setup row.** Add an entry to the setup checklist catalog
   (`features/settings/authentication-setup-checklist-application.cs`) for "the assistant has no
   chat target": no host AI configuration (`AI:Endpoint`/`AI:Model`/`AI:ApiKey`) and no site chat
   target. Use the same notion of "configured" as the Ask panel. The sentence says what a user sees
   (for example "The Ask assistant isn't set up, so it can't answer anyone.") and links to
   Admin → AI. The row is dismissable.
2. **Assistant off is a site setting.** Add a site setting "assistant enabled" (default on),
   editable on Admin → AI. "This is intended" on the Setup row turns it off. The row then stays
   hidden while the assistant is off. Turning it back on from Admin → AI brings the row back if AI
   is still not configured. Fit the existing dismissal model (`AuthenticationSetupIntendedItemIds`,
   `MarkAuthenticationSetupIntended`); the walk decides whether this row uses that store or reads
   the setting directly, and records why in the catalog Design region. Generalize the
   `Authentication`-specific names only if that's needed, and say so in Results.
3. **Off means gone from the UI.** When the assistant is off, the Ask button and panel don't
   render for anyone, the page-assist entry points that open it are hidden, and the agent-chat
   endpoints refuse with a named problem (not a 503 "AI not configured"). Admin → AI still shows
   its controls so it can be turned back on.
4. **Members don't see setup instructions.** When the assistant is on but not configured, a user
   without `settings.write` sees a plain message (for example "The assistant isn't available
   yet."), with no commands, config keys, or secrets id. An administrator still sees today's setup
   hint plus a link to Admin → AI.
5. Agent-facing surfaces (WebMCP page facts, agent-page-facts) report the assistant's state where
   they describe the Ask panel, so an agent isn't told to use an assistant that's off.

## Checklist

- [ ] Setup catalog row for an unconfigured assistant, linking to Admin → AI
- [ ] "Assistant enabled" site setting (default on), on Admin → AI; "This is intended" turns it off
- [ ] Assistant off: no Ask button or panel, entry points hidden, agent-chat endpoints refuse with a named problem
- [ ] Not configured: members see a plain message; admins see the setup hint and a link
- [ ] Agent-facing page facts reflect the assistant's state
- [ ] Tests: row shown or hidden for each state; off hides the UI and refuses the endpoints; member vs admin message; turning back on restores the row
- [ ] Migration if the setting is stored in Postgres; the `!postgres` variant still works
- [ ] `dev build` 0/0; affected tests; `dev template-smoke --matrix`; `ganda repo audit`

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-18), from Steven's Admin/Setup screenshot: "AI not configured" belongs on Setup, and a site may not want the assistant at all. No template flag.
