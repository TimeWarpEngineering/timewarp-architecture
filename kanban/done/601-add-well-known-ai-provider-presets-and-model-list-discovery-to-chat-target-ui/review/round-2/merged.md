# Round 2 — merged findings
**Date:** 2026-12-12
**Sources:** general
**Scope:** fix delta `9ba5a66a6..c1119f757` plus recaptured evidence; effort 2, roster general.

## Counts

Final status across both rounds (round-1 IDs carried; no new findings this round).

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/agent-chat/chat-target-probe-server.cs:165
- Description: Unbounded `/models` body read on every status.
- Disposition notes: Re-verified. Headers-read send, no body read on save-time 2xx, list body
  capped at 1 MiB (over cap → Malformed, Content-Length short-circuit), 401/403 body capped at
  4 KiB then scrubbed. Four probe tests cover the oversized and unread-body paths; recorded PASS 18/18.

### M2 — Severity: bug — Status: fixed
- File: source/container-apps/web/projects/web-spa/components/composites/ChatTargetEditor.razor:59
- Description: Stored-key hint promised a blank-key Save.
- Disposition notes: Re-verified. Hint now limits stored-key reuse to Load models and says to paste
  the key again to save.

### M3 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/features/agent-chat/list-chat-target-models/list-chat-target-models-tests.cs:86
- Description: No test for the admin host-managed refusal.
- Disposition notes: Re-verified. New test asserts the HostManaged status and detail and that the
  probe recorded no endpoint and no key; recorded PASS 4/4.

### M4 — Severity: nit — Status: fixed
- File: source/container-apps/web/projects/web-spa/components/composites/ChatTargetEditor.razor:118
- Description: Locked Endpoint hint repeated the URL.
- Disposition notes: Re-verified in code and in all three screenshots.

## Evidence

I opened and judged each screenshot as a product page:

- `evidence/chat-target-editor.png`: the shared editor alone under the "Chat target" heading,
  which matches the content. Order is Provider (xAI) → Endpoint (`https://api.x.ai/v1`) → API key
  → Load models → Model (`grok-4.7`). The endpoint now shows once, with the hint "Set by the
  provider. Choose Other to enter a custom endpoint.", which explains the lock (M4 fixed). The
  intro and key hint copy are clear.
- `evidence/ai-page.png`: Admin → AI at `/Admin/AI`, AI selected in the nav, breadcrumb Home / AI.
  "Assistant" section with its own Save button, then "Chat target" with the Chat API card ("No key
  stored." / "No key") and the same editor. Placement and title fit; the locked-endpoint hint
  replaces the duplicated URL. The site save button for the chat target is below the fold in this
  capture.
- `evidence/profile-page.png`: Profile at `/Profile`. Preferences card (Region, Theme,
  Notifications, Save) above, then "Chat target" with the personal intro ("Ask can send your chats
  to this OpenAI-compatible endpoint and bill this key to your provider account…"), "No key
  stored.", the same editor, and "Save chat target". Terminology matches Admin.

Observation, not a finding: the locked Endpoint input is styled nearly the same as an editable one;
the new hint now carries the explanation, so this does not mislead. The M2 stored-key hint is not
shown in any screenshot because storing a key needs a provider that accepts it; it rests on the
code read and the recorded bUnit run.

## Duplicates / conflicts

- None. Single reviewer.

## Goal restatement check

Unchanged from round 1: the `## Goal (implementer restatement)` matches the task. No misread.
