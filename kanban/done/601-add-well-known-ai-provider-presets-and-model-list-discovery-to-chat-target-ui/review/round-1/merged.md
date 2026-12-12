# Round 1 — merged findings
**Date:** 2026-12-12
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/agent-chat/chat-target-probe-server.cs:160
- Description: `SendModelsAsync` buffers the whole response body (`ReadAsStringAsync`) for every
  status, 2xx included, with no size cap. The named client keeps the default ~2 GB
  `MaxResponseContentBufferSize`, and the only limit is the 10 second budget. Any user with BYOK
  not Off picks the host, so a hostile `https://` endpoint can push a very large body into server
  memory on each Load models or save. `ValidateAsync` used to return on 2xx without reading;
  now it reads and discards the body. A slow body on a 2xx also becomes "unreachable" and blocks
  a valid save.
- Suggestion: Do not read the body for `ValidateAsync` on 2xx. Read the list body (and the
  401/403 body) with a hard byte cap, and treat an over-cap body as `Malformed`. Add a probe test
  for an oversized body.
- Source: general
- Disposition notes: Fixed: `ResponseHeadersRead`; no body read on a save-time 2xx; list body capped at `MaxListBodyBytes` (1 MiB, over cap → Malformed, Content-Length checked first); 401/403 body capped at `MaxRejectionBodyBytes` (4 KiB). Probe tests added for oversized bodies and an unread 2xx body.

### M2 — Severity: bug — Status: fixed
- File: source/container-apps/web/projects/web-spa/components/composites/ChatTargetEditor.razor:57
- Description: The stored-key hint says "leave blank and Load models / Save will use the stored
  key when the endpoint matches". `SetChatTarget` and `SetUserChatTarget` validators require
  `ApiKey` (`NotEmpty`), so a blank-key Save fails. The copy promises behavior Save does not have.
- Suggestion: Limit the hint to Load models (for example "Leave blank to load models with the
  stored key for this endpoint. Paste the key again to save.").
- Source: general
- Disposition notes: Fixed: hint now "Leave blank to load models with the stored key for this endpoint. Paste the key again to save."

### M3 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/features/agent-chat/list-chat-target-models/list-chat-target-models-tests.cs:44
- Description: The `ManagedByHost` refusal in the admin list handler
  (`list-chat-target-models-handler-application.cs:52`) keeps the deployment `AI:ApiKey` from
  going to an admin-chosen URL, and no test covers it.
- Suggestion: Add a host-managed test that asserts `HostManaged` and that the probe is not called.
- Source: general
- Disposition notes: Fixed: `Host_Managed_Target_Refuses_Without_Calling_The_Probe` in list-chat-target-models-tests.cs.

### M4 — Severity: nit — Status: fixed
- File: source/container-apps/web/projects/web-spa/components/composites/ChatTargetEditor.razor:116
- Description: With a preset selected, the Endpoint hint repeats the URL already shown in the
  disabled input. Every screenshot shows `https://api.x.ai/v1` twice, and nothing says why the
  field is locked.
- Suggestion: Drop the hint, or use "Set by the provider. Choose Other to enter a custom endpoint."
- Source: general
- Disposition notes: Fixed: locked hint is "Set by the provider. Choose Other to enter a custom endpoint."; screenshots recaptured.

## Evidence

I opened and judged each screenshot as a product page:

- `evidence/chat-target-editor.png`: the shared editor alone. The "Chat target" heading matches
  the content. The fields run Provider → Endpoint → API key → Load models → Model in a sensible
  order. The intro copy ("Ask sends chat completions to this OpenAI-compatible endpoint with this
  model and key…") is clear. Defect: the endpoint URL appears twice (input + hint), M4.
- `evidence/ai-page.png`: Admin → AI at `/Admin/AI`. The editor sits under "Chat target" with
  the IntegrationCard status ("Chat API · No key stored · No key") above it, and AI is selected
  in the nav. Placement and title fit. The site Save button is below the fold in this capture, so
  it is not visible here. The same duplicated endpoint hint appears (M4).
- `evidence/profile-page.png`: Profile at `/Profile`. The same editor appears under "Chat
  target" with the personal intro copy ("Ask can send your chats to this OpenAI-compatible
  endpoint and bill this key to your provider account…") and a "Save chat target" button.
  Terminology matches Admin. The "No key stored." line is plain text, not the Admin card; that
  is the Profile layout from before this change, so it is not a finding. The duplicated endpoint
  hint appears again (M4).

None of the screenshots shows a loaded model list or a load message. Those flows rest on the
recorded bUnit and Playwright tests, not on visual evidence.

## Duplicates / conflicts

- None. Single reviewer.

## Goal restatement check

The `## Goal (implementer restatement)` matches the task: catalog + Other, canonical URL
persisted with preset mapping on load, pasted-key or same-endpoint stored-key auth, non-blocking
handling of 401/403/404/501/malformed/unreachable, shared editor, copy alignment, and tests. No
misread. One deliberate design deviation, not counted as a finding: the task asked for one
"searchable combobox … that always allows manual free-text entry". The implementation has a
free-text Model input plus a separate "Loaded models" combobox that appears after a successful
load. Both write the same value, so the requirement's intent (searchable pick + free text) is met.
