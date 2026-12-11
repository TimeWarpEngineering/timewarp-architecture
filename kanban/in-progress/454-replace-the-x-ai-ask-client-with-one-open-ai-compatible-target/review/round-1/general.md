# Round 1 — general
**Date:** 2026-12-11
**Scope reviewed:** Branch `task/454-replace-the-x-ai-ask-client-with-one-open-ai` vs `master`, checked against `task.md` requirements and `## Goal (implementer restatement)`, plus the seven screenshots under `evidence/`.

## Summary

Ask now resolves one OpenAI-compatible chat target (endpoint, model, API key) per turn. Host `AI:ApiKey` wins and uses `AI:Endpoint` / `AI:Model` with the documented defaults. Otherwise Allow uses the user target then the site target, Required uses the user target only, and Off uses the site target. A settings read that throws still fails closed as Required on the resolver. Site and user rows are one protected JSON payload each under `site.chat.api-key` and `user.{id}.chat.api-key` with the `ChatApiKey` purposes. Set validates all three fields, probes `GET {endpoint}/models` with a Bearer key, and stores the endpoint without a trailing slash. Status returns endpoint and model and never the key. Host-managed site status still leaves the suffix null. Speech keeps `https://api.x.ai/v1`, rewrites it to `wss`, and appends `/stt`. It does not read `AI:Endpoint`. The restatement matches the task; there is no misread to record. The recorded `## Results` cover the build, regenerate, the chat-target and failure suites, the factory tests for a non-default endpoint and model, and the Playwright evidence pass. Full `./bin/dev test` and `ganda repo audit` are left to CI and the host audit node, and the record says so. No product defect turned up in the diff or on the evidence pages.

## Issues

<!-- none -->
