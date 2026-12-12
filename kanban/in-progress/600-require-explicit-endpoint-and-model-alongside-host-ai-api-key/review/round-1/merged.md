# Round 1 — merged findings
**Date:** 2026-12-12
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 4 | 0 |
| nit | 0 | 1 | 0 |

## Evidence

I opened and judged each screenshot as a product page:

- **evidence/ai-page.png** (/Admin/AI): the title "AI" matches the content. The Chat target section reads "Managed by the host.", then Endpoint `https://llm.example.test/v1` and Model `example-host-model`, then the override sentence. No key or suffix is shown. Placement and copy are fine. The section description still says "The key is never shown again after you save it." That text predates this change, so it is not a finding. Minor naming drift is under M7.
- **evidence/profile-page.png** (/Profile): the Chat target section names the host model and endpoint, and the editable personal form stays below it. The copy contradicts itself: "No key stored." is followed by "Your key is saved and applies when the host target is removed." (M4).
- **evidence/agent-ask.png** (/Admin/AI with Ask open): the host-target line "Deployment chat target: example-host-model at https://llm.example.test/v1. It overrides site and personal targets." has no padding. It sits flush against the panel's left edge in a white band under the header and looks like a layout bug (M2).

## Issues

### M1 — Severity: bug — Status: fixed
- File: readme.md:93
- Description: Shipped docs still describe the old key-only setup and say the endpoint and model have defaults. The packed readme.md (lines 90–101) says to set only `AI:ApiKey` and gives `AI:Endpoint` / `AI:Model` defaults. `skills/tw-blazor/SKILL.md:226-231` and `skills/tw-deploy/SKILL.md:393` say the same. The Design region in `tools/dev-cli/endpoints/run-command.cs:28` still describes a key-only check. An operator who follows the readme now gets a web-server that fails `ValidateOnStart`.
- Suggestion: Document the three-key setup in all four places: three user-secrets lines, `AI__Endpoint` / `AI__Model` / `AI__ApiKey`, no defaults, and a partial triplet fails startup.
- Source: general
- Disposition notes: Fixed: readme.md In-app Ask, tw-blazor, tw-deploy, and the run-command Design describe the three keys, no defaults, and that a partial triplet fails startup.

### M2 — Severity: bug — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/application/modals/agent-ask/AgentAsk.razor:716
- Description: The `AgentAskHostTarget` paragraph has no class, so it gets none of the inset and spacing that `twe-agent-ask__expired` has. It renders flush against the panel edge (evidence/agent-ask.png). It is also inside the `role="status"` live region, although it is static configuration.
- Suggestion: Add an isolated class with the same inset as the expired notice and quiet meta styling. Move it out of the live region.
- Source: general
- Disposition notes: Fixed: the line moved out of the role="status" region and got `twe-agent-ask__host-target` (ask inset, muted helper text, overflow-wrap). Readiness test pins class and placement; evidence/agent-ask.png.

### M3 — Severity: bug — Status: fixed
- File: tools/dev-cli/services/ai-preflight.cs:98
- Description: When `AI:ApiKey` is set and `AI:Endpoint` or `AI:Model` is missing, the partial-target warning ends "Ctrl-K Ask will show this command". web-server actually fails `ValidateOnStart` in that case, so Ask never shows anything. No test covers this wording.
- Suggestion: When the key is present, say that web-server will not start until the named keys are set. Keep the Ask wording for the no-key case. Test both branches.
- Source: general
- Disposition notes: Fixed: `AiPreflight.KeyWithoutTargetLead` says web-server will not start when the key is set and endpoint/model are missing; the no-key case keeps the Ask wording. Both branches tested.

### M4 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:364
- Description: The host notice always says "Your key is saved...", even right after "No key stored." (evidence/profile-page.png).
- Suggestion: Add that clause only when a personal key is stored. Otherwise use neutral copy.
- Source: general
- Disposition notes: Fixed: the "Your key is saved" clause renders only when a readable personal key is stored. Playwright host test now uses a memory store and asserts it is absent with no key; evidence/profile-page.png.

### M5 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/features/agent-chat/get-agent-chat-configuration/get-agent-chat-configuration-handler-application.cs:78
- Description: `Response.Endpoint` now carries the site or user endpoint to every signed-in Ask user. The earlier Design said "the upstream URL is not returned", and Admin → AI treats the site endpoint as `MetaSecret`. The task asks only for the host endpoint, and the SPA reads `Endpoint` only when `ManagedByHost`.
- Suggestion: Return `Endpoint` only when the host target won, and say so in the Design region.
- Source: general
- Disposition notes: Fixed: `Endpoint` is the host target's endpoint only; null otherwise. Design regions updated; handler tests cover site (null) and host (set).

### M6 — Severity: suggestion — Status: fixed
- File: tools/dev-cli/services/ai-preflight.cs:39
- Description: dev-cli's `SetupCommand` hard-codes `https://api.x.ai/v1` and `grok-4.7`. The web copy builds the same lines from `AiChatDefaults.DefaultEndpoint` and `DefaultModel`. The drift test `SetupCommand_Should_AppearInTheContractsSource` does not check those values.
- Suggestion: Assert that the contracts source contains the matching `DefaultEndpoint = "…"` and `DefaultModel = "…"` lines.
- Source: general
- Disposition notes: Fixed: the drift test asserts `DefaultEndpoint = "https://api.x.ai/v1";` and `DefaultModel = "grok-4.7";` in the contracts source and the matching lines in dev-cli's SetupCommand.

### M7 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/admin/ai/pages/AiPage.razor:481
- Description: One concept appears under four names in the new copy: "deployment chat target", "host chat target", "host target", and "host endpoint and model". It is not in glossary.md.
- Suggestion: Add a glossary.md entry for the host (deployment) chat target triplet. Use one user-facing term on AiPage, ProfilePage and AgentAsk.
- Source: general
- Disposition notes: Fixed: glossary.md defines "deployment chat target" (code: host chat target). AiPage, ProfilePage, AgentAsk, and the HostManaged problem detail use that term.

### M8 — Severity: nit — Status: fixed
- File: source/container-apps/web/features/agent-chat/i-agent-chat-upstream-application.cs:47
- Description: `ResolvedChatTargetOrigin` was added to the interface and the implementation (ai-chat-upstream-server.cs:214), but nothing reads it.
- Suggestion: Remove it, or use it to compute `ManagedByHost` from the target that actually resolved.
- Source: general
- Disposition notes: Fixed: removed `ResolvedChatTargetOrigin` (and `ResolvedEndpoint`, unused after M5) from the interface and implementation.

## Duplicates / conflicts

- None. One reviewer (general).

## Gate record check

`## Results` / `### How to validate` covers: `./bin/dev build` (0 warnings, 0 errors), the touched non-Playwright test files, and the standalone clear-chat-target Playwright file. The other edited Playwright files are not standalone runfiles and are left to the nightly CI. The audit is left to the host. That covers the change. I ran no gates and no targeted command.
