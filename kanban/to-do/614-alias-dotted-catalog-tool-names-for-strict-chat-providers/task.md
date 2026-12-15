# Alias dotted catalog tool names for strict chat providers

## Description

Ask sends catalog tool names that contain dots (`Profile.UpdateProfile`,
`Prefill.Profile.UpdateProfile`). Anthropic rejects the completion with HTTP 400 because a tool
name must match `^[a-zA-Z0-9_-]{1,128}$`. The chat target is saved and the key is accepted. The
banner still says "The model request failed." because that 400 is classified as unknown.

Give every model a legal alias of the catalog name. Leave the catalog name as the identity the
palette, approval, and tool lookup already use. Use the same alias for every provider, including
xAI, which accepts dots today. OpenAI documents the same character class.

## Propagation

likely

The failure is in template Ask, so every generated app sends these names. An instance that only
calls xAI does not see the 400 until someone selects Anthropic or OpenAI. Port the alias when
the instance uses Ask.

## Requirements

- A model-facing tool name matches `^[a-zA-Z0-9_-]{1,128}$`.
- The alias of a catalog name is that name with each `.` replaced by `_`.
  `Profile.UpdateProfile` becomes `Profile_UpdateProfile`.
  `Prefill.Profile.UpdateProfile` becomes `Prefill_Profile_UpdateProfile`.
- A name with no dot stays as it is. `navigate`, `site_map`, and `page_context` are already legal.
- Two different catalog names must not produce the same alias, and an alias must not equal a
  different tool's unchanged name (`site_map`, `page_context`, `navigate`). Fail a test when the
  real catalog collides. Do not drop a tool to hide a collision.
- `CatalogAgentTool.Name`, palette targets, and `FindOfferedAsync` keep the dotted catalog name.
  The palette label is made by splitting that name on the first dot
  (`command-palette-roster.cs`, `DisplayName`). Do not rename catalog entries.
- Shared alias helper beside the catalog. `CatalogAgentTool.WireName` is computed from `Name`
  through that helper. No second stored name. The collision check runs over the real catalog,
  the prefill names, and the built-ins `navigate`, `site_map`, `page_context`.
- Ask: `AIFunction.Name` is `CatalogAgentTool.WireName`. `InvokeCoreAsync` keeps looking up
  `CatalogAgentTool.Name`. `FunctionInvokingChatClient` matches the model's call to
  `AIFunction.Name`, so invocation needs no reverse map. Keep the alias in tool definitions
  and replayed function calls. Resolve it for display without rewriting the conversation.
- Diagnostics and the action field of resolved results (completion, rejection, error) keep
  the canonical catalog name.
- WebMCP publishes aliases in descriptors and `/.well-known/webmcp.json` route-scoped tools.
  Keep the existing discovery filters and page-load `navigate`. Resolve an incoming call once to the
  catalog name before `FindOfferedAsync`. Do not turn `_` back into `.` blindly: `site_map` and
  `page_context` contain underscores. Match an exact catalog name first, otherwise the one
  catalog name whose alias equals the incoming name. Unknown or ambiguous names are rejected
  before any prompt or execution. Reuse the canonical name for approval and all lookups,
  including page-bound and global rechecks in `web-mcp-dispatcher.cs` and the prefill
  recheck in `web-mcp-dispatcher.prefill.cs`. Keep permission and page checks intact.
- Ask's standing instructions (`ask-agent-session.cs`) and both live `page_context.tools`
  lists (`catalog-agent-functions.cs`, `web-mcp-dispatcher.cs`) must list the wire names
  actually offered for the same page, principal, and edit mode.
- Descriptions that tell the model what to call use the wire name. In `form-prefill.cs`,
  identify the draft tool as `Prefill_Profile_UpdateProfile`, not the submit action
  `Profile_UpdateProfile`. Make clear that drafting does not save. Leave unrelated prose alone.
- The approval banner shows the catalog name the person already knows, not the underscored alias.
  WebMCP passes `PendingToolName` through `ShowApproval`. Pass the catalog name there.
  `AgentAsk.razor` approval and reasoning text, including the restored thread, also show the
  dotted canonical name, never the wire alias.
- No provider-specific alias. One wire name for xAI, OpenAI, Anthropic, and the other presets.
- Do not copy the provider body into the problem Ask shows. `AiUpstreamFailure` drops provider
  text because it can echo a key. A clearer banner is out of scope.
- Length is not this bug. The longest name in the failing turn is far under 64, and
  `CompleteAgentChat.MaxToolNameLength` is already 128, which matches the pattern Anthropic
  returned. Do not add a truncation scheme.
- No package bump. Chat completions stay on `Microsoft.Extensions.AI.OpenAI` 11.1.0. The
  `Directory.Packages.props` comment says not to float onto the Responses API.

## Checklist

- [ ] Alias helper next to the catalog, with the collision rule above; `CatalogAgentTool.WireName` computed from `Name`
- [ ] `CatalogAgentFunction.Name` returns `WireName`; lookup still uses the catalog name
- [ ] Ask instructions and both live `page_context.tools` lists match the offered wire names
- [ ] WebMCP publication and discovery use aliases; dispatch rejects unknown or ambiguous aliases
- [ ] Resolved canonical name reused for prefill and every post-approval `FindOfferedAsync` recheck
- [ ] Page-load `navigate` unchanged
- [ ] Prefill call-name text uses the alias and says draft, not submit
- [ ] Approval banner, `AgentAsk.razor` approval and reasoning (including restored thread), and WebMCP `PendingToolName` show the catalog name
- [ ] Diagnostics and resolved action results keep dotted names; replayed calls keep aliases
- [ ] Tests: `CatalogAgentTool.Name` stays dotted; `AIFunction.Name`, WebMCP descriptors, and the fake client's offered-tool match use the alias
- [ ] Tests: roundtrip via aliases for approve, reject, retry, and a later turn; dotted UI vs wire
- [ ] Tests: wire-name pattern across the parity matrix, discovery, page context, and synthetic collisions
- [ ] Real catalog has no alias collision, including prefill names and built-ins
- [ ] `dev build` and the touched Jaribu classes pass
- [ ] `./bin/dev template-smoke` passes

## Notes

### What Steven saw (2026-12-15)

Chat target on Admin → AI was saved: model `claude-haiku-5-5`, endpoint
`https://api.anthropic.com/v1`, set `2026-12-15T00:55:11Z`. The key is not stored in this
kitchen. He asked "can you take me to the profile page?" and the panel showed
"The model request failed." with Retry. Three tries failed the same way.

The running AppHost was
`source/container-apps/aspire/projects/aspire-app-host/aspire-app-host.csproj`.
`web-server` was healthy. The failure is not a down service and not a bad key.

### Aspire evidence

Resource `web-server`. Request `POST /api/agent-chat/completions`. Three traces, same body:

- `a22bd3c7ff1e9495738649a8b3bf8d43` (structured logs 168 and 169)
- `4ddacb7a367b1190deca31bf6d8fd792`
- `ee40fb404715b401221254c6f58987be`

Log 168, warning, `Microsoft.Extensions.AI.OpenTelemetryChatClient`, message
`gen_ai.client.operation.exception`:

```text
System.ClientModel.ClientResultException: HTTP 400 (invalid_request_error: invalid_request_error)

tools.0.custom.name: String should match pattern '^[a-zA-Z0-9_-]{1,128}$'
   at OpenAI.Chat.ChatClient.CompleteChatAsync(...)
   at Microsoft.Extensions.AI.OpenAIChatClient.GetResponseAsync(...)
   at Microsoft.Extensions.AI.OpenTelemetryChatClient.GetResponseAsync(...)
   at TimeWarp.Architecture.Features.AgentChats.AiChatUpstream.CompleteAsync(...)
     in source/container-apps/web/features/agent-chat/ai-chat-upstream-server.cs:line 179
```

Log 169, error, `TimeWarp.Architecture.Features.AgentChats.AiChatUpstream`:

```text
Chat completion failed with status 400 body {"error":{"code":"invalid_request_error","message":"tools.0.custom.name: String should match pattern '^[a-zA-Z0-9_-]{1,128}$'","type":"invalid_request_error","param":null}}
```

`tools.0.custom.name` is Anthropic's validation path for the first tool name. The OpenAI chat
client sent the completion to the Anthropic OpenAI-compatible endpoint. The name failed the
pattern. Anthropic stops at index 0, so later illegal names do not appear in the body.

Browser log on the same circuit, before the completions (log 166):

```text
ask-diag event=agent-built path=/Admin/AI mode=AskBeforeEditing generation=0 toolCount=14 prefillTools=Prefill.Profile.UpdateProfile|Prefill.Role.CreateRole|Prefill.SiteSettings.UpdateAiByokMode|Prefill.SiteSettings.UpdateAssistantName|Prefill.SiteSettings.UpdateSiteSettings
```

Then `ask-diag event=status status=Streaming` and `status=Error` for each try (logs 170–171,
175–176, 180–181). Those lines are why the panel looks like a generic failure.

### Why the banner is generic

`AiChatUpstream.ToProblem` reads the status and body and calls `AiUpstreamFailure.ToProblem`.
`Classify` treats 400 as a rejected key only when the message contains "api key". This body
does not, so the kind is `Unknown`, and `AgentChatProblems.UpstreamFailed` returns 502 with
detail "The model request failed." (`agent-chat-problems-application.cs`). That is deliberate.
Do not start returning provider text.

### Why tools[0] is illegal

`CatalogAgentToolSet.SelectAsync` builds the list in this order:

1. Palette commands from `CommandPaletteRoster.BuildAsync` (the catalog overload). A palette
   command needs `ActionVisibility.Human` and no required parameter. The loop then keeps only
   entries that also have `ActionVisibility.Agent`, so the palette contribution is `Both`.
2. Page actions for the current path that have Agent visibility.
3. Prefill tools, sorted ordinal (`FormPrefill.ToolName` is `"Prefill."` plus the action name).
4. `navigate`, then `site_map`.

`CatalogAgentFunctions.Create` appends `page_context` after that. `toolCount=14` includes it.
Five of the fourteen are the prefill names in the diagnostic, plus `navigate`, `site_map`, and
`page_context`, so six others are palette or page actions. Those six use `State.Action` names.

`tools[0]` is the first permitted `Both` palette command in catalog order that still has a page
to offer. Do not hardcode which one. Every `Both` name contains a dot. The ones declared today:

- `Counter.IncrementCounter`
- `Credentials.AddPasskey`
- `Feedback.ListMyFeedback`
- `Feedback.OpenFeedback`
- `Feedback.SubmitFeedback`
- `Role.OpenNewRole`
- `Screenshot.CaptureScreenshot`

Agent-only names are not palette commands. They show up only as page actions or as prefill.
`FormSuggestion.SetFormSuggestion` is never a tool. `Profile.SignOut` is Human only and is not
offered (covered by existing tests).

### Where the name is the catalog name today

- `catalog-agent-functions.cs`: `CatalogAgentFunction.Name` returns `CatalogAgentTool.Name`.
  `PageContextFunction.Name` returns `page_context`. `InvokeCoreAsync` calls
  `FindOfferedAsync` with `CatalogAgentTool.Name`.
- `catalog-agent-tool-set.cs`: `ToTool` stores `actionCatalogEntry.Name`.
- `form-prefill.cs`: `ToolName` returns `"Prefill." + actionName`. The description starts with
  "Draft values for " plus that action name.
- `relay-chat-client.cs`: `ToTool` copies `aiFunction.Name` onto `ToolDefinition.Name`.
- `ai-chat-mapping-server.cs`: `ToTools` passes `toolDefinition.Name` to
  `AIFunctionFactory.CreateDeclaration`. The server does not rewrite names. No server change is
  required if the client sends the alias.
- `web-mcp-publisher.cs`: the descriptor name is `catalogAgentTool.Name`.
- `web-mcp-discovery-catalog.cs`: discovery lists `entryActionCatalogEntry.Name` and
  `catalogAgentTool.Name`.
- `web-mcp-dispatcher.cs`: dispatch compares the incoming name to `page_context`, `site_map`,
  and `navigate`, then `FindOfferedAsync` by that name.
- `ai-fake-chat-client-server.cs`: `CaptureToolName` is `Screenshot.CaptureScreenshot`. The fake
  matches a tool the client offers. After the alias, that match has to look for
  `Screenshot_CaptureScreenshot`.

`ApprovalRequiredAIFunction` wraps the inner function. Existing tests see the dotted name on
`CatalogAgentFunctions.Tools`, so the wrapper exposes the inner `Name`. Changing the inner name
changes what those tests observe.

`RecordChats` is the privacy-notice flag (`AiChatDefaults.RecordChats` is false). It does not
store transcripts. There is no persisted tool-name migration. A circuit rebuilt after this
change sends only aliases.

### Tests that must keep the dotted name

Assertions on `CatalogAgentTool` from `SelectAsync` stay dotted. Examples already in tree:
`catalog-agent-tests.cs`, `catalog-agent-webmcp-tests.cs`, `catalog-agent-navigation-tests.cs`,
`catalog-agent-feedback-page-context-tests.cs`, `command-palette-tests.cs`,
`action-catalog-tests.cs`.

Assertions on `AIFunction.Name`, a WebMCP descriptor name, or the fake client's offered name
move to the alias. Known lookups of the function name include `catalog-agent-tests.cs`,
`catalog-agent-parity-tests.cs`, `catalog-agent-webmcp-tests.cs`, and
`catalog-agent-navigation-tests.cs`.

### Test plan

- Real catalog: every wire name (palette, page actions, prefill, `navigate`, `site_map`,
  `page_context`) matches `^[a-zA-Z0-9_-]{1,128}$`, and no two distinct names share an alias or
  equal a built-in. Fail the test on collision; do not drop a tool.
- Synthetic collision: `A_B.C` and `A.B_C` both produce `A_B_C`. Fail the uniqueness
  check and verify that dispatch of `A_B_C` neither prompts nor runs either action.
- WebMCP resolution: exact catalog name wins; `site_map`, `page_context`, `navigate` resolve to
  themselves; a unique alias resolves to its canonical name; an unknown or ambiguous name is
  rejected with no prompt and no execution.
- In `navigation-destinations-tests.cs`, expect `Credentials_AddPasskey` in route discovery.
  Check that human-only aliases remain absent. Keep catalog identity assertions dotted.
- Extend the existing parity matrix to check both sets of published names against the pattern.
  Compare the embedded and live `page_context.tools` lists with the actual offers for the
  same context. Route discovery is not the full per-user offer list.
- Exercise approved and rejected calls by alias, including WebMCP prefill. Assert dotted
  approval labels and resolved action names. Verify Ask retry, a later turn and thread
  restoration: the UI shows dotted names while the relay still sends aliases.
- Update scripted calls in `catalog-agent-test-doubles.cs` and wire-name lookups in
  `ask-agent-session-tests.cs`, `ask-rejection-tests.cs` and `ask-diagnostics-wiring-tests.cs`.
  Keep `PendingToolName` and diagnostic assertions dotted.

### Out of scope

- Renaming `ActionCatalogEntry` or palette targets.
- An Anthropic-only translation inside `AiChatMapping`.
- Surfacing the provider 400 in the Ask banner.
- Raising or rewriting `Microsoft.Extensions.AI.OpenAI`.
- Truncating names to a shorter provider limit.

### How to validate

Automated: `./bin/dev build`, then `./bin/dev test` for the Jaribu classes that cover
`CatalogAgentToolSet`, `CatalogAgentFunctions`, WebMCP publish/dispatch, form prefill,
`AiFakeChatClient`, and the test-plan files above. Then `./bin/dev template-smoke`.

Smoke, with a real Anthropic key on the saved chat target (this walk may not have one):

1. `dev run`, open Admin → AI, confirm the target is `claude-haiku-5-5` at
   `https://api.anthropic.com/v1`.
2. Ask "can you take me to the profile page?"
3. Expect a model reply or a navigate tool call, not "The model request failed."
4. The web-server log for `/api/agent-chat/completions` is not
   `tools.0.custom.name: String should match pattern`.

The same question against the xAI target still completes. Tool calls resolve to the dotted
catalog action, and the WebMCP approval line shows that catalog name.

## Session

- Created: a6130d8a-ce84-483c-8da2-91e4286cbdc6 (2026-12-15)
- Spec review and amendment: 3f1a9db7-6380-49af-9147-1bb5f2623e39 (2026-12-15).
  Clarified wire names versus catalog identity across Ask, WebMCP, approvals and replay.
