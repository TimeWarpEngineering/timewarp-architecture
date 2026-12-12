# Round 2 — general
**Date:** 2026-12-12
**Scope reviewed:** fix delta `9ba5a66a6..c1119f757` (commit c1119f757: `chat-target-probe-server.cs`,
`list-chat-target-models-tests.cs`, `ChatTargetEditor.razor`, `chat-target-probe-tests.cs`), the
recaptured evidence, and the updated `## Results` / `### How to validate` record.

## Summary

The fix pass addresses all four round-1 findings. `SendModelsAsync` now completes at headers
(`HttpCompletionOption.ResponseHeadersRead`), skips the body on a save-time 2xx, and reads a list
body through `ReadCappedAsync` with a 1 MiB cap (Content-Length checked first, then a streamed
read of at most cap + 1 bytes into a pooled buffer; over cap → `null` → `Malformed`). A 401/403
body is read up to 4 KiB and truncated, then scrubbed and capped to 200 characters as before. A
body-read `IOException` maps to unreachable. Truncating at 4 KiB cannot leave a partial key in
the 200-character detail, because a key that straddles the byte cap sits well past character 200.
The new Design-region lines describe the behavior; no comment sits outside a region. The copy
fixes (M2, M4) match the round-1 suggestions, and no test asserts the old hint text. The new
admin host-managed test asserts the 409 problem and an untouched probe (M3). The recorded gates
cover each changed file (build, probe class 18/18, admin list 4/4, editor bUnit 3/3). The
Playwright editor test was not rerun; it does not assert hint text, so that is acceptable.

No new defects found on the fix delta.

## Issues

<!-- None. -->

## Prior findings re-verified

| ID | Round-1 severity | Verified | Evidence |
|----|------------------|----------|----------|
| M1 | bug | fixed | `chat-target-probe-server.cs:165-182`, `ReadCappedAsync` at :198; tests `List_Models_Treats_An_Oversized_Body_As_Manual_Entry`, `..._Without_Length_...`, `Validate_Accepts_A_2xx_Without_Reading_The_Body`, `Oversized_Rejection_Is_Capped_And_Scrubbed` |
| M2 | bug | fixed | `ChatTargetEditor.razor:59` hint limited to Load models |
| M3 | suggestion | fixed | `list-chat-target-models-tests.cs:86` `Host_Managed_Target_Refuses_Without_Calling_The_Probe` |
| M4 | nit | fixed | `ChatTargetEditor.razor:55,118` `LockedEndpointHint`; visible in all three screenshots |
