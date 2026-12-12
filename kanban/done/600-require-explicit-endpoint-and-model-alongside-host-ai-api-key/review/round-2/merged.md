# Round 2 — merged findings
**Date:** 2026-12-12
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 4 | 0 |
| nit | 0 | 1 | 0 |

Carried from round 1: M1–M8, all fixed and checked again in this round. New findings: none.

## Evidence

I opened and judged each screenshot as a product page:

- **evidence/ai-page.png** (/Admin/AI): the title "AI" matches the content. In the Chat target section, "Managed by the host." is followed by Endpoint `https://llm.example.test/v1`, Model `example-host-model`, and "The deployment chat target overrides the site target. This page cannot show or change the API key." No key is shown. The placement and copy are fine, and the copy uses the glossary term.
- **evidence/profile-page.png** (/Profile): the Chat target section says "No key stored.", then "The deployment chat target overrides your personal target. Ask uses example-host-model at https://llm.example.test/v1." The contradictory "Your key is saved" clause from round 1 (M4) is gone. The editable personal form is below the notice. The copy is consistent.
- **evidence/agent-ask.png** (/Admin/AI with Ask open): "Deployment chat target: example-host-model at https://llm.example.test/v1. It overrides site and personal targets." sits under the panel header. It is now inset to match the panel, in muted helper-size text, with no flush-edge band. M2 is resolved. The greeting and the starter cards below it are not affected.

## Issues

### M1 — Severity: bug — Status: fixed
- File: readme.md:93
- Description: The shipped docs described the key-only setup with endpoint and model defaults.
- Source: general (round 1)
- Disposition notes: Checked in round 2. The readme, tw-blazor, tw-deploy, and the `run-command.cs` Design region describe three keys with no defaults and say a partial triplet fails startup.

### M2 — Severity: bug — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/application/modals/agent-ask/AgentAsk.razor:716
- Description: The Ask host line had no inset and sat inside the status live region.
- Source: general (round 1)
- Disposition notes: Checked in round 2. The line is outside the status div and has `twe-agent-ask__host-target` (inset, muted). The readiness test pins this, and evidence/agent-ask.png confirms it.

### M3 — Severity: bug — Status: fixed
- File: tools/dev-cli/services/ai-preflight.cs:98
- Description: With the key set and endpoint or model missing, the preflight said Ask would show the command, but web-server fails to start in that case.
- Source: general (round 1)
- Disposition notes: Checked in round 2. `KeyWithoutTargetLead` says web-server will not start. Tests pin the one-name, two-name, and missing-key leads.

### M4 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:364
- Description: "Your key is saved" appeared after "No key stored.".
- Source: general (round 1)
- Disposition notes: Checked in round 2. The clause's condition matches the status line's configured branch. Playwright checks that the clause is absent with no key, and evidence/profile-page.png confirms it.

### M5 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/features/agent-chat/get-agent-chat-configuration/get-agent-chat-configuration-handler-application.cs:78
- Description: The site or user endpoint was sent to every Ask user.
- Source: general (round 1)
- Disposition notes: Checked in round 2. `Endpoint` is now `hostChatTarget?.Endpoint` only, and the only SPA consumer requires `ChatManagedByHost`. The site and host handler tests are added.

### M6 — Severity: suggestion — Status: fixed
- File: tools/dev-cli/services/ai-preflight.cs:39
- Description: The drift test did not check the example endpoint and model.
- Source: general (round 1)
- Disposition notes: Checked in round 2. The drift test checks the `DefaultEndpoint` and `DefaultModel` lines and the matching dev-cli `SetupCommand` lines.

### M7 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/admin/ai/pages/AiPage.razor:481
- Description: One concept had four user-facing names and no glossary entry.
- Source: general (round 1)
- Disposition notes: Checked in round 2. glossary.md defines "deployment chat target", and the user-facing copy uses it. "host target" remains only in code comments and API descriptions, which the glossary maps.

### M8 — Severity: nit — Status: fixed
- File: source/container-apps/web/features/agent-chat/i-agent-chat-upstream-application.cs:47
- Description: `ResolvedChatTargetOrigin` was unused.
- Source: general (round 1)
- Disposition notes: Checked in round 2. It is removed along with `ResolvedEndpoint`, and the Design text is updated.

## Duplicates / conflicts

- None. One reviewer (general).

## Gate record check

The fix-pass `## Results` block records `./bin/dev build` (0 warnings, 0 errors), each touched test file (PASS), and `./bin/dev lint-skills` (PASS, since the skills were edited). The audit is left to the host. I ran no gates and no targeted command.
