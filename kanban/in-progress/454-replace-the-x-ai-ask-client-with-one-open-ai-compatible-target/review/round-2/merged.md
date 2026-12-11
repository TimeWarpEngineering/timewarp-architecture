# Round 2 — merged findings
**Date:** 2026-12-11
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

No findings.

## Resolved prior

Round 1 raised no findings. No `M#` ids to carry.

## Duplicates / conflicts

- Single reviewer. Nothing to collapse.

## Evidence

Each file was opened and judged as a product page (title against the content, placement, and copy). `sha256sum` shows `evidence/ask-privacy-banner.png` and `evidence/ask-starter-prompts.png` are the same bytes. Both subjects are in that frame.

- `evidence/ai-page.png` — Nav item AI is selected. The visible section title is Chat target. The intro says Ask sends chat completions to an OpenAI-compatible endpoint with this model and key, and that the key is never shown again. The status card is titled Chat API and reads "Configured, grok-4.7 at https://api.x.ai/v1, ends in …5821" with a Configured badge. Endpoint, Model, and API key (password placeholder "Paste a key") sit in that order. Save chat target and Clear chat target sit at the right of the section. Below that, Ask API key explains whose target is used when `AI:ApiKey` is unset, the select is labeled Personal chat target and shows "Allow (user key, then the site key)", and the button is Save key policy. "Save assistant name" at the top of the frame is the action of the Assistant section scrolled just out of view. Copy does not say xAI. The header shows Member; `evidence/readme.md` calls this principal Administrator. The page is still Admin → AI.
- `evidence/authentication-page.png` — Title Authentication matches the page: setup checklist, Microsoft 365 sign-in policy, accepted tenants, and passkeys. Breadcrumb is Home / Authentication. The nav item Authentication is selected. No chat-target control belongs on this page. Copy and placement are the authentication settings page.
- `evidence/agent-ask.png` — Panel header is Akili, conversation title New conversation, which matches an unconfigured empty Ask. Body title is "AI not configured". The setup block is the Development command `dotnet user-secrets set "AI:ApiKey" "<your-api-key>" --id 0e53fdd3-6f93-4d5a-9c86-040621f7929e`. The hint is "Set your API key on Profile, or ask an admin to set the site key." No xAI wording. The command wraps inside the narrow panel so `--id` breaks across the line; the source string in `AiChatDefaults.SetupCommand` is one line, and the id matches the web-server user-secrets id.
- `evidence/ask-privacy-banner.png` — Same pixels as `evidence/ask-starter-prompts.png`. Header Akili / New conversation matches the empty conversation. The privacy notice "Chats are recorded." with a Privacy link and a dismiss control sits directly above the composer. Copy is short and the notice is in the right place.
- `evidence/ask-starter-prompts.png` — Same capture as the privacy banner. Under "Hi, I'm Akili — what can I help with?" the four starter cards are Find a page, Explain this page, Run an action, and Check approvals, each with a one-line subtitle. They sit in the empty-state body, above the privacy notice and the composer. Titles match the cards.
- `evidence/ask-turn-footer.png` — Header still says New conversation above a finished turn (user text "one two three" and a fake-upstream reply that begins `page_context:`). That reply is the in-process fake client's scripted tool answer, not product copy from this change. Under the reply, the turn footer shows copy, thumbs up, thumbs down, and Support. The footer sits between the reply and the composer. Support is a text link beside the icon buttons. Placement of the footer is correct.
- `evidence/profile-page.png` — Signed in as Ada Redaction. The frame shows the profile card (Region, Theme, Notifications, Cancel, Save) and the Chat target section under it. The section says Ask can send chats to this OpenAI-compatible endpoint and bill the key to the provider account, and that the key is never shown again. Status is "Configured, grok-4.7 at https://api.x.ai/v1, ends in …7342." Endpoint, Model, and API key follow, with Save chat target and Clear chat target. The profile Save stays on the profile card. Copy and field order match the personal target.
