# Round 2 — general
**Date:** 2026-12-12
**Scope reviewed:** fix delta `727b47ea9..e4fd075a8` (commit 646b1f003, "close task 600 review round 1 findings") plus the recaptured evidence. Prior IDs M1–M8 were checked again against that diff and the updated `## Results` record.

## Summary

The fix pass changes docs (readme, tw-blazor, tw-deploy, the `dev run` Design region), adds a glossary entry, moves and styles the Ask host line, gates the Profile "Your key is saved" clause, limits the configuration `Endpoint` to the host target, adds a key-without-target preflight lead, extends the drift test, and removes two unused upstream members. Each change matches the M1–M8 suggestion it answers, and each fix that changes behavior has a test. The delta raises no new defects.

## Re-verification of round 1

- **M1 (fixed):** readme.md In-app Ask lists three `dotnet user-secrets set` lines, says there are no defaults, names the `AI__*` variables, and says a partial triplet fails startup. tw-blazor, tw-deploy, and the `run-command.cs` Design region say the same.
- **M2 (fixed):** `AgentAsk.razor` renders `AgentAskHostTarget` after the `twe-agent-ask__status` div closes, so it is outside the live region. The `.twe-agent-ask__host-target` class uses the ask inset, the muted color, and the helper text size. `agent-ask-readiness-tests.cs` checks the class and that the line comes after the status div closes. evidence/agent-ask.png shows the line inset and muted.
- **M3 (fixed):** `AiPreflight.WarningLead` returns `KeyWithoutTargetLead` when names are missing and the key is not one of them. The lead covers one and two missing names. Three tests pin the key-without-endpoint lead, the key-without-both lead, and the missing-key lead.
- **M4 (fixed):** the clause's condition (`Configured && Suffix is not null && !NeedsReplacement`) is the same condition the status line uses for its "Configured, … ends in …" branch, so the two lines cannot contradict each other. Playwright checks that the clause is absent when no key is stored. evidence/profile-page.png agrees.
- **M5 (fixed):** the handler sets `endpoint = hostChatTarget?.Endpoint`. The only SPA consumer (`AgentSurfaceState.ChatEndpoint` in `AgentAsk.razor`) reads it only when `ChatManagedByHost` is true. Handler tests cover a site target (endpoint null) and a host target (endpoint set). The Design regions and the contract `[Description]` are updated.
- **M6 (fixed):** the drift test checks `DefaultEndpoint = "https://api.x.ai/v1";` and `DefaultModel = "grok-4.7";` in the contracts source and the matching lines in dev-cli's `SetupCommand`.
- **M7 (fixed):** glossary.md defines "deployment chat target" and maps it to the code names. The user-facing copy on AiPage, ProfilePage, AgentAsk, and the HostManaged problem detail uses that term. A search of the web project finds "host target" only in API `[Description]` text and comments, which are not user-facing.
- **M8 (fixed):** `ResolvedChatTargetOrigin` and `ResolvedEndpoint` are gone from the interface and the implementation, and the Design text no longer names them.

## Issues

None.

## Gate record

The `## Results` fix-pass block records `./bin/dev build` (0 warnings, 0 errors), the four touched test files (all PASS), and `./bin/dev lint-skills` (the fix edited skills). The audit is left to the host. That covers the delta. I ran no gates and no targeted command.
