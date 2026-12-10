# Round 2 — general
**Date:** 2026-12-10
**Scope reviewed:** fix delta `135006c8f..1f05db702` (product commit `3c366e314`) and the updated task.md `## Results` / `### How to validate`.

## Summary

The fix pass closes all four round-1 findings. The directory now signs `"@authority";req` from `HttpAppBaseUrlAccessor.GetRequestOrigin` (forwarded host, else Host) and no longer takes `SiteMetadata`. The signing handler takes `IHostEnvironment` and falls back to the inbound origin only in Development and Testing, after `AgentOrigin` and `SiteMetadata:BaseUrl`. `KeyId` is removed from options, validator, key factories, and docs; `WebBotAuthKey.KeyId` is the thumbprint. The template-smoke record covers the `api`-off variants. No new defects found in the delta.

## Re-verification of round-1 findings

- **M1 fixed.** `web-bot-auth-directory-server.cs:53` uses `HttpAppBaseUrlAccessor.GetRequestOrigin`; `Serve` and `Render` no longer take `SiteMetadata`. Test `Directory_Render_Should_Sign_The_Public_Authority_The_Verifier_Requested` verifies over `agent.example` and fails over the internal `web-server:8080`. The response `Vary` is `AgentDiscoveryEndpoints.VaryOriginHeaders` (`Host, X-Forwarded-Host, X-Forwarded-Proto`), so a shared cache with `public, max-age=60` cannot serve one authority's signature for another.
- **M2 fixed.** `web-bot-auth-signature-server.cs:57` `ResolveAgentOrigin(..., allowRequestOrigin)` drops the request when not allowed, so `LinkPreview.ResolveOrigin` returns `SiteMetadata:BaseUrl` or null. The handler (`web-bot-auth-signing-handler-server.cs:64`) passes `IsDevelopment() || IsEnvironment("Testing")`, the same test the key source and other dev-only features use. Production with neither setting throws before send (`Handler_In_Production_Should_Not_Take_Signature_Agent_From_The_Inbound_Host`, `recordingHandler.Calls` 0). Design regions and the deploy reference say the same.
- **M3 fixed.** `rg "KeyId"` over `source/ tests/ skills/ tools/` finds no remaining Web Bot Auth option or factory use; the remaining hits are the unrelated agent-identity `KeyId`. `WebBotAuthKey.KeyId => Thumbprint`. The validator's printable-ASCII rule went with the setting, and the signature Design region now grounds the ASCII base on the base64url thumbprint.
- **M4 fixed.** Results record `SmokeNoApi` and `SmokeWebOnly` SUCCEEDED by `--variant` after the matrix command hit the command cap, and say which variants were not run. The change under `#if(api)` is test-only, and CI runs the full matrix nightly. Accepted.

## Record check

Fix-pass gates recorded in `## Results`: build 0/0, the three targeted test files (signing 18 incl. the 4 new tests, directory HTTP 1, agent readiness 21), template-smoke variants, lint-skills. How to validate adds the forwarded-host and production-origin expectations. The `## Goal (implementer restatement)` acceptance criteria were updated to match the fixes and still match `## Requirements` (requirement 1 names the key id as the RFC 7638 thumbprint). No misread.

## Issues

None.
