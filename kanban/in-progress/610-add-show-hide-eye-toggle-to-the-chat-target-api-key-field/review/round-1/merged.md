# Round 1 — merged findings
**Date:** 2026-12-13
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

None.

## Duplicates / conflicts

One reviewer. Nothing to collapse.

## Evidence

Viewed all five files under `kanban/in-progress/610-add-show-hide-eye-toggle-to-the-chat-target-api-key-field/evidence/`. `evidence/readme.md` says `chat-target-editor.png` is the same capture as `admin-ai.png`. The two frames match.

### evidence/chat-target-editor.png

Admin → AI, scrolled to the chat-target section (nav item AI is selected). The page title "AI" and the assistant block sit under the sticky header; the visible heading is "Chat target", and the form under it is the chat target (provider, endpoint, API key, load models, model). That title matches the content. The API key is masked. An open eye sits inside the right end of the field, on the same row as the dots, not beside the field. Hint copy is "Paste a key. It is never shown again after you save it." The section line says the key is never shown again after save. Both stay accurate: the eye reveals the unsaved paste, and save clears the command so the key is not shown again. The "No key stored" card matches an unsaved paste.

### evidence/admin-ai.png

Same frame as `chat-target-editor.png`. Same title, placement, and copy.

### evidence/admin-ai-key-shown.png

Same Admin → AI section. The field reads `xai-demo-key-610-not-real` in plain text. The button is an eye with a slash, still inside the right end of the input. Hint and section copy are unchanged. Placement does not collide with the text.

### evidence/profile.png

Profile, chat-target section. The visible heading is "Chat target". The profile name fields are scrolled under the header, leaving that section's Cancel and Save. The heading matches the provider, endpoint, key, and model form. Intro copy is the profile sentence about billing the key to the provider account, plus "The key is never shown again after you save it." "No key stored." matches the unsaved paste. The API key is masked, with an open eye inside the right end of the field. Hint copy matches the Admin field.

### evidence/profile-key-shown.png

Same Profile section after one click. The field shows `xai-demo-key-610-not-real`. The button is the slashed eye, still inside the field. Copy is unchanged.
