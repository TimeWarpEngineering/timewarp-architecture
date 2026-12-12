# Round 1 — general
**Date:** 2026-12-12
**Scope reviewed:** `git diff master...HEAD` (head 727b47ea9), the task.md `## Results` / `### How to validate` record, and evidence/ai-page.png, evidence/profile-page.png, evidence/agent-ask.png.

## Summary

The core change is sound. `HostChatTarget.From` no longer falls back to the xAI defaults. `IncompleteReason` names the missing `AI:Endpoint` / `AI:Model`. `AiChatOptionsStartupValidator` with `ValidateOnStart` fails boot on a partial triplet. Host `http` endpoints are allowed and site/user endpoints stay https-only. `GetClientAsync` throws instead of defaulting. The host endpoint and model reach Admin → AI, Profile and Ask, never the key. Unit tests cover complete, non-xAI, local-http, and partial triplets. The remaining problems are in the parts around that core. The packed readme and two shipped skills still document the old key-only setup with defaults. The new Ask notice has no styling. The `dev run` partial-target warning tells the operator the wrong thing. There are a few smaller copy and contract issues.

The goal restatement matches the task. Ask is in the task checklist, so it is not a misread.

## Issues

### Issue 1 — Severity: bug
- File: readme.md:93
- Description: The README ships in every generated app (`template.json` does not exclude it). It still says to set only `AI:ApiKey` (lines 90–94), names only `AI__ApiKey` for deployed environments (line 99), and documents `AI:Endpoint` (default `https://api.x.ai/v1`) and `AI:Model` (default `grok-4.7`) (lines 100–101). After this change, an operator who follows that text gets a web-server that fails `ValidateOnStart`. The same stale contract is in shipped skills: `skills/tw-blazor/SKILL.md:226-231` (defaults, and a key-only copy block) and `skills/tw-deploy/SKILL.md:393` (the host target is `AI:ApiKey` with defaulted endpoint and model). The Design region in `tools/dev-cli/endpoints/run-command.cs:28` still says the warning fires when `AI__ApiKey` and `AI:ApiKey` are both absent.
- Suggestion: Update readme.md, tw-blazor and tw-deploy to the three-key setup. Show the three `dotnet user-secrets set` lines, name `AI__Endpoint` / `AI__Model` / `AI__ApiKey`, drop "default", and say that a key without an endpoint and model fails startup. Update the run-command Design region to the triplet check.
- Status: open

### Issue 2 — Severity: bug
- File: source/container-apps/web/projects/web-spa/features/application/modals/agent-ask/AgentAsk.razor:716
- Description: The new `AgentAskHostTarget` paragraph has no class. Its sibling `twe-agent-ask__expired` gets `margin: var(--twe-space-2) var(--twe-ask-inset) 0` and padding from AgentAsk.razor.css. This paragraph gets nothing, so in evidence/agent-ask.png the text sits flush against the panel's left edge, in a white band between the header and the conversation area. It reads like a layout bug, not a designed notice. It also sits inside `role="status"`, so a screen reader announces it as a live status on every probe. With `UseFakeUpstream` plus the placeholder triplet that the Playwright design and screenshot tests use, the line appears in every Ask design shot.
- Suggestion: Give it an isolated class (for example `twe-agent-ask__host-target`) with the same inset and spacing as the expired notice, styled as quiet meta text (ink-2, small). Consider moving it out of the `role="status"` live region, because it is static configuration, not a status change.
- Status: open

### Issue 3 — Severity: bug
- File: tools/dev-cli/services/ai-preflight.cs:98
- Description: In one case `WarningLead` prints the wrong outcome: `AI:ApiKey` is set but `AI:Endpoint` or `AI:Model` is missing. That is the case this task targets. The warning reads "host chat target is incomplete. Missing AI:Endpoint. Ctrl-K Ask will show this command:". But web-server now fails `ValidateOnStart` in that case, so the app does not start and Ask shows nothing. The operator is sent to look for an Ask hint and finds a crashed web-server resource. The "Ctrl-K Ask will show this command" ending is right only when the key is the missing piece. No test pins the partial-with-key wording.
- Suggestion: When `AI:ApiKey` is present and endpoint or model is missing, say that web-server will fail to start until the named keys are set. Keep "Ctrl-K Ask will show this command" for the no-key case. Add a test for each branch.
- Status: open

### Issue 4 — Severity: suggestion
- File: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:364
- Description: In evidence/profile-page.png the section says "No key stored." and then, a line later, "...Your key is saved and applies when the host target is removed." The sentence was rewritten in this change but still always claims a saved key, even when none is stored.
- Suggestion: Add "Your key is saved and applies when the host target is removed." only when `UserChatTargetState.Configured` (or a suffix) is true. Otherwise say, for example, "A key you save here applies when the host target is removed."
- Status: open

### Issue 5 — Severity: suggestion
- File: source/container-apps/web/features/agent-chat/get-agent-chat-configuration/get-agent-chat-configuration-handler-application.cs:78
- Description: `Response.Endpoint` is `ResolvedEndpoint` for whichever target won: host, user, or site. So every signed-in Ask user now receives the site admin's endpoint URL. The previous Design said "The upstream URL is not returned", and Admin → AI renders the site target's endpoint as `MetaSecret` (AiPage.razor:35, 408). The task asks only for the host endpoint and model to be shown. The SPA uses `Endpoint` only when `ManagedByHost`, so the site and user values go over the wire with no consumer.
- Suggestion: Set `Endpoint` only when the host target won (`ManagedByHost`), and keep the old "site endpoint not returned" rule in the Design region. Otherwise, document why a site endpoint is safe to send to every user.
- Status: open

### Issue 6 — Severity: suggestion
- File: tools/dev-cli/services/ai-preflight.cs:39
- Description: dev-cli's `SetupCommand` now hard-codes `https://api.x.ai/v1` and `grok-4.7`. `AiChatDefaults.SetupCommand` builds the same lines from `DefaultEndpoint` and `DefaultModel`. The drift test (`tests/tools/dev-cli-tests/ai-preflight-tests.cs`, `SetupCommand_Should_AppearInTheContractsSource`) checks the key names but not the default values. If someone bumps `DefaultModel`, `dev run` keeps printing `grok-4.7` while Ask prints the new model. AGENTS.md: "When two things must agree, generate one from the other or add a build check."
- Suggestion: In that test, assert that ai-chat-contracts.cs contains `DefaultEndpoint = "https://api.x.ai/v1"` and `DefaultModel = "grok-4.7"`, matching the dev-cli literals. Or pull the two literals into dev-cli constants and pin those.
- Status: open

### Issue 7 — Severity: suggestion
- File: source/container-apps/web/projects/web-spa/features/admin/ai/pages/AiPage.razor:481
- Description: The new copy uses four names for one thing: "deployment chat target", "host chat target", "host target", and "host endpoint and model". Example: "The deployment chat target is set, so this policy has no effect. The host endpoint and model always win." It also appears as the "Managed by the host" problem detail and in the Profile and Ask notices. `glossary.md` has no entry for it. The review rules say a term used two ways gets a glossary definition in the same PR.
- Suggestion: Add a `glossary.md` entry, for example "Host (deployment) chat target: the `AI:Endpoint` + `AI:Model` + `AI:ApiKey` triplet from configuration; when set it overrides site and personal targets". Use one user-facing term in AiPage, ProfilePage and AgentAsk copy.
- Status: open

### Issue 8 — Severity: nit
- File: source/container-apps/web/features/agent-chat/i-agent-chat-upstream-application.cs:47
- Description: `ResolvedChatTargetOrigin` was added to `IAgentChatUpstream` and `AiChatUpstream` (ai-chat-upstream-server.cs:214) and is documented in the Design region, but nothing reads it. The handler gets `ManagedByHost` from `HostChatTarget.From` instead.
- Suggestion: Remove the member and its Design sentence, or use it for `ManagedByHost` so the flag reflects the target that actually resolved.
- Status: open
