# RR-spa-app-01 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-app-01 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding says Ask keeps only the last tool result when the model calls two tools in one step. I'll read the relay, the contract, and the server mapping next.

RR-spa-app-01 Uphold

The collapse is in the code that runs. `FunctionInvokingChatClient.CreateResponseMessages` (`Microsoft.Extensions.AI` 11.1.0) puts every result of one step into a single `ChatMessage(ChatRole.Tool, …)`. `RelayChatClient.ToTurn` (`relay-chat-client.cs:226-235`) assigns `ToolCallId` and `ToolResult` on each `FunctionResultContent`, so only the last pair remains. Assistant calls are appended to `Turn.ToolCalls` and survive. `AiChatMapping.ToMessages` (`ai-chat-mapping-server.cs:38-46`) then emits every call and one `FunctionResultContent`. `ChatMessage.Text` is only `TextContent`, so the dropped result is not kept as text.

The trigger is produced. `page_context` and `site_map` are ordinary invocable tools with no approval wrap. `Ask` builds `ChatOptions` with tools and instructions only (`ask-agent-session.cs:280-284`) and never sets `AllowMultipleToolCalls` to false. The OpenAI adapter copies that flag into `AllowParallelToolCalls` only when it has a value (`OpenAIChatClient.ToOpenAIOptions`). xAI’s function-calling guide says parallel calls are on unless `parallel_tool_calls` is false, and the default target is `https://api.x.ai/v1` with `grok-4.7` (`ai-chat-contracts.cs:45-47`). The contract allows 8 calls per message (`complete-agent-chat-contracts.cs:41`, `182-183`) and one `ToolCallId` per turn (`:82`). `Relay_Sends_Tool_Arguments_And_Page_Context_As_Json` uses two tool messages with one result each, so it does not cover this shape.

Impact holds for that follow-up request: two calls, one result, and the model does not receive the first result. The in-memory tool message still holds both results. `UIAgent` commits that message after the stream finishes, and the next send collapses it again, so the gap repeats until a new conversation. A provider that rejects the mismatched payload would fail the stream before that commit (`UIAgent.SendMessagesAsync` adds response messages only after the stream completes). The finding already marks that refusal as not run. xAI’s own troubleshooting says an unmatched tool result is accepted and the model cannot tell which call it answers. Either way the first result does not come back as its own tool turn.

The remedy matches the contract. One tool turn per `FunctionResultContent` is enough: the server already maps one result per turn, and the OpenAI adapter already emits one tool message per `FunctionResultContent`. No contract change.

Status: complete
