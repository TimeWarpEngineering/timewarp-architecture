# Round 1 — general
**Date:** 2026-12-12
**Scope reviewed:** branch vs master, all product files in the diff, the three evidence screenshots, and the kitchen `## Results` / `### How to validate` record.

## Summary

The change adds a well-known provider catalog (`ChatTargetProviders`), `/models` parsing in
`ChatTargetProbe`, site and user list-models endpoints with a stored-key endpoint-match guard,
and a shared `ChatTargetEditor` on Admin → AI and Profile, plus copy changes in `AiByokCopy` and
the AI page. The key-reuse guard is correct: an exact normalized-URL match, with host-managed
deployments refused on the admin side and the site/host key never used on Profile. Stale loaded
lists are hidden once the endpoint changes. The risks are an unbounded response-body read from a
user-chosen host, now on every probe, and an API-key hint that says Save works without a key
when Save rejects a blank key. Recorded gates cover the new tests; the test-copy edits match
deliberate copy changes and are not check weakening.

No commands were run (no targeted check was needed).

## Issues

### Issue 1 — Severity: bug
- File: source/container-apps/web/features/agent-chat/chat-target-probe-server.cs:160
- Description: `SendModelsAsync` now calls `ReadAsStringAsync` on every response, 2xx included,
  with no size cap. The named `chat-target-outbound` client keeps the default
  `MaxResponseContentBufferSize` (about 2 GB), and the only bound is the 10 second budget. The
  endpoint is chosen by the caller, and on Profile that is any user with BYOK not Off. A hostile
  `https://` host can stream a very large body into server memory on each Load models click or
  save. Before this change the save probe returned on a 2xx without reading the body.
  `ValidateAsync` discards the body, so it now pays this cost for nothing. It also turns a
  slow-body 2xx into "unreachable" and blocks a valid save.
- Suggestion: Do not read the body in `ValidateAsync` on 2xx (return the status first, and read
  the body only for 401/403 as before). For the list path, read with a hard cap, either through
  a bounded stream read or by setting `MaxResponseContentBufferSize` on the named client. Treat
  an over-cap body as `Malformed` (manual entry). Cap the 401/403 read too. Add a probe test for
  an oversized body.
- Status: open

### Issue 2 — Severity: bug
- File: source/container-apps/web/projects/web-spa/components/composites/ChatTargetEditor.razor:57
- Description: When a key is stored, the API key hint says "leave blank and Load models / Save
  will use the stored key when the endpoint matches." Save does not do that.
  `SetChatTarget.Validator` and `SetUserChatTarget.Validator` both require `ApiKey`
  (`NotEmpty` + `IsAcceptableApiKey`), so a blank-key Save fails validation. The copy promises
  behavior the product does not have.
- Suggestion: Make the hint describe Load models only (for example "Leave blank to load models
  with the stored key for this endpoint. Paste the key again to save."). The other fix is to
  implement keep-stored-key on Save, but that is a larger contract change outside this task.
- Status: open

### Issue 3 — Severity: suggestion
- File: source/container-apps/web/features/agent-chat/list-chat-target-models/list-chat-target-models-tests.cs:44
- Description: The admin handler refuses the list when `ManagedByHost` is true
  (`list-chat-target-models-handler-application.cs:52`). That branch is the guard that keeps the
  deployment `AI:ApiKey` from being sent to an admin-chosen URL, and no test covers it. The admin
  tests cover only stored-key match and pasted-key-to-new-endpoint.
- Suggestion: Add a test with a host-managed `ISiteChatTarget` that asserts `HostManaged` and
  that the probe is never called.
- Status: open

### Issue 4 — Severity: nit
- File: source/container-apps/web/projects/web-spa/components/composites/ChatTargetEditor.razor:116
- Description: When a preset is selected, the Endpoint field's hint is the endpoint URL itself.
  The page then shows `https://api.x.ai/v1` twice: once in the disabled input and again as
  helper text (visible in all three evidence screenshots). The hint gives no new information and
  does not say why the field is locked.
- Suggestion: Drop the hint, or replace it with a sentence such as "Set by the provider. Choose
  Other to enter a custom endpoint."
- Status: open
