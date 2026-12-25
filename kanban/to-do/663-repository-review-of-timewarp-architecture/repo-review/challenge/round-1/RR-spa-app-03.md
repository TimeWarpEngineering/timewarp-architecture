# RR-spa-app-03 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-app-03 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding says closing the panel when the assistant is off leaves automatic edit on. I'll read those handlers and how WebMCP uses the mode.

RR-spa-app-03 Uphold

The stated rule is in the code. `CloseAskPanel` (`agent-surface-state.close-ask-panel.cs:31-34`) sets `IsPanelOpen` and `IsPanelExpanded` false, drops `ComposerFocusPending`, and sets `AgentEditMode` back to `AskBeforeEditing`. Its Design says automatic edit is bounded to an open panel because WebMCP reads the same mode. `SetEditMode` (`agent-surface-state.set-edit-mode.cs:9-10`) and `AgentSurfaceState` (`agent-surface-state.cs:19-20`) record the same rule. `LoadAssistantIdentity` (`agent-surface-state.load-assistant-identity.cs:52-57`) and `LoadChatConfiguration` (`agent-surface-state.load-chat-configuration.cs:73-78`) close the panel and clear the expanded flag, and leave `AgentEditMode` and `ComposerFocusPending` as they are. Nothing else assigns `AgentEditMode` except `NewConversation`, `SetEditMode`, and `Initialize`.

The trigger is produced. The Admin AI toggle dispatches `UpdateAssistantEnabled` (`AiPage.razor:440-442`). A successful save reloads the identity in that circuit (`agent-surface-state.assistant-identity-refresh-handler.cs:34-42`). The docked panel survives navigation because it lives on `AgentSurfaceState`, so Ask can be open on `/Admin/AI` in `AutomaticallyEdit` (`AskEditModePill.razor:61-70`). The same gap exists when the chat probe returns the assistant-off problem.

The impact holds. `WebMcpAgentSurface` stays mounted when the assistant is off (`TimeWarpPage.razor:428` hides the Ask button; `:483` does not). `OpenAskPanel` does nothing while `AssistantEnabled` is false (`agent-surface-state.open-ask-panel.cs:31-33`), so the pill cannot be reached. Publish ignores `RequiresApproval` (`web-mcp-tool-descriptor.cs:8-9`); `InvokeTool` recomputes it from the current mode (`web-mcp-dispatcher.cs:179`, `:326`, `:399`, and the prefill path at `web-mcp-dispatcher.prefill.cs:42`). `CatalogAgentApproval.RequiresApproval` returns false for every tool in `AutomaticallyEdit` (`catalog-agent-approval.cs:39-41`), so the confirm banner is skipped and the call runs. A null conversation credential is allowed (`agent-conversation-authority.cs:35-37`), and these two handlers do not clear a credential that is already present. `page_context` reports `assistant.enabled` (`page-agent-context.cs:157`) and does not refuse the call. `assistant-off-tests.cs` checks that the panel closes (`:61-62`, `:87-88`) and never reads `AgentEditMode`.

A reload runs `Initialize` and returns the mode to `AskBeforeEditing` (`agent-surface-state.cs:172`). Turning the assistant back on without a reload does not: the identity handler sets `AssistantEnabled` and leaves the mode. The pill returns only after the panel can open again. That is a longer window than the finding's "until the page reloads," and the violation is the same.

The remedy fits. Handlers do not dispatch actions, so the three close paths should share one method that performs `CloseAskPanel`'s four assignments. An assertion on `AgentEditMode` in the two assistant-off tests locks it.

ORACLE_RESULT: Done

Status: complete
