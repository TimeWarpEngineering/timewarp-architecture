# Round 2 — general
**Date:** 2026-12-11
**Scope reviewed:** Branch `task/454-replace-the-x-ai-ask-client-with-one-open-ai` vs merge-base `a0c537bf`, the post-round-1 skill and audit delta, `## Goal (implementer restatement)` against the numbered requirements, the recorded `## Results` and `### How to validate`, and the seven evidence screenshots.

## Summary

Ask now resolves one OpenAI-compatible chat target (endpoint, model, API key) per turn. Host `AI:ApiKey` wins and supplies `AI:Endpoint` and `AI:Model`, with blanks falling back to `https://api.x.ai/v1` and `grok-4.7`. Otherwise Allow uses the user row then the site row, Required uses the user row only, Off uses the site row and hides Profile, and a failed settings read on the resolver stays Required. Site and user rows are protected JSON under the new names and `ChatApiKey` purposes. Set validates all three fields, probes `GET {endpoint}/models` before save, and does not echo the key. Speech still opens `wss://api.x.ai/v1/stt` with the resolved key. Round 1 had no findings. The later skill edit keeps the AI-key rules and is 498 lines. The audit pin bump is the Ramani 1.0.0-beta.30 set. No new defect.

## Issues

No findings.

## Prior round

Round 1 raised no findings. Nothing to re-open.
