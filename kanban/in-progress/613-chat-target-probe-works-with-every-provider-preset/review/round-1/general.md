# Round 1 — general
**Date:** 2026-12-14
**Scope reviewed:** branch `task/613-chat-target-probe-works-with-every-provider-preset` vs merge-base `8f7298ac`, agent-chat probe, request shape, chat-completion headers, problem copy, and the recorded Results.

## Summary

The probe takes one `ChatTargetRequestShape` from each `ChatTargetProviders.Preset` and resolves it with `ShapeFor` from the submitted endpoint. Anthropic sends `anthropic-version: 2023-06-01`, lists with `limit=1000`, and follows `has_more` / `last_id` through `after_id` up to 10 pages. OpenRouter Save calls `GET {endpoint}/key`. Gemini strips a leading `models/` from listed ids. Site, User, and Host chat completions add the same preset headers, and a recorded wire test checks the Anthropic header. A provider 4xx is `ProviderRejected` (401/403) or `ProviderRefused` (any other 4xx) with the scrubbed body; 404/501 on the first list page stay "not supported"; transport failures, timeouts, and 5xx stay unreachable. Save returns the probe problem and does not store. The implementer restatement matches the task. The recorded build and the four named test files cover the change, and the test methods expand to the recorded 16, 26, 21, and 18. No issue found.

## Issues

None.
