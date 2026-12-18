# Round 1 — merged findings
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

## Duplicates / conflicts

- None. One reviewer.

## Evidence

Each file was opened and judged as a product page (title against the content, placement, and copy).

- `evidence/time-warp-page-assistant-off.png`. Page title Setup matches the checklist. After "This is intended" on the assistant row, the green "Marked as intended." banner is the same confirmation the other rows use, the assistant sentence is gone, the passkey row remains, and the app bar has no Ask button. Copy matches the control the task names.
- `evidence/admin-ai.png`. Page title AI matches Admin → AI. "Ask on this site" is the first section, with the status "Off. Nobody sees Ask on this site." The app bar has no Ask button, which matches that sentence. "Turn the assistant on" sits in FormActions under the section rule, the same slot as "Save assistant name" on the next section. Assistant name and Chat target stay on the page so the administrator can turn Ask back on and still set a target.
- `evidence/agent-ask-admin.png`. The docked panel title is the assistant name. The state title "AI not configured" matches the body: the existing setup command (config keys and secrets id) and "Open Admin → AI" under it. The Setup page behind the panel still shows the assistant row.
- `evidence/admin-setup.png`. Page title Setup matches. The new row reads "The Ask assistant isn't set up, so it can't answer anyone." as a link beside "This is intended", under the passkey row. The Ask button is still in the app bar, which is correct while the assistant is on and not set up. The account chip says Member; that is the fixture display name on the administrator passkey, and the Admin nav is present.
- `evidence/agent-ask-member.png`. Page title Settings matches the route. The panel state title "The assistant isn't available yet." is the plain message. The line under it ("Set your chat target on Profile, or ask an admin to set the site chat target.") names no command, config key, or secrets id. There is no "Open Admin → AI" button and no setup command.
