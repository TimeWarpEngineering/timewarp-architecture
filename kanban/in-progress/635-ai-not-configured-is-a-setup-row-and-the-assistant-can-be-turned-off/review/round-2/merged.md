# Round 2 — merged findings
**Date:** 2026-12-18
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

No issues.

## Resolved prior

Round 1 raised no findings. None to carry. This round reviewed the delta since `45c617a33`.

## Duplicates / conflicts

- None. One reviewer.

## Evidence

Each file was opened and judged as a product page (title against the content, placement, and copy).

- `evidence/time-warp-page-assistant-off.png`. Page title Setup matches the checklist and the selected Admin → Setup item. Breadcrumb is Home / Setup. After "This is intended", the green "Marked as intended." banner with Dismiss sits above the remaining row, the assistant sentence is gone, and the passkey row ("Anyone can create an account with a passkey, without Microsoft 365.") remains with its own "This is intended". The app bar has search, the theme control, and the Member chip, and no Ask button. That is the off state the task asks for.
- `evidence/admin-ai.png`. Page title AI matches Admin → AI and the breadcrumb Home / AI. "Ask on this site" is the first section. Its status reads "Off. Nobody sees Ask on this site." The app bar has no Ask button, which matches that sentence. "Turn the assistant on" sits in the actions row under the section rule, the same slot as "Save assistant name". Assistant name (Akili) and Chat target stay on the page. The host setup commands under "Set the chat target on the host. Admin cannot store one here." render in one paragraph (`AiPage.razor` `ChatTargetSetupHint`), so the newlines in the command string collapse. That paragraph is unchanged from master and is outside this round's delta. The Ask panel on the next screenshot shows the same commands on separate lines.
- `evidence/agent-ask-admin.png`. The docked panel title is the assistant name (Akili / Akili conversation). The state title "AI not configured" matches the body: the three `dotnet user-secrets` commands on separate lines, the secrets id, the profile-or-admin sentence, and "Open Admin → AI" under them. The Setup page behind the panel still shows "The Ask assistant isn't set up, so it can't answer anyone." beside "This is intended", under the passkey row. The app bar still has "Ask Akili", which is correct while the assistant is on and not set up.
