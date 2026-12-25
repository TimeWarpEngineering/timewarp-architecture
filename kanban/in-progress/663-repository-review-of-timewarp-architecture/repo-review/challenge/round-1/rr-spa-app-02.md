# RR-spa-app-02 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-app-02 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding claims the relay hard-stops a long Ask conversation and Retry cannot recover it. I'll check the contract limits and whether the SPA trims history before send.

The contract caps are real. Next I’ll see whether anything trims history before the relay, and what Retry actually resends.

RR-spa-app-02 Revise

The 40-turn stall is real, and Retry cannot clear it. The finding's trigger, impact, and remedy each overreach.

`CompleteAgentChat` rejects more than 40 turns, any text or tool result over 16,000 characters, and a summed size over 256,000 (`complete-agent-chat-contracts.cs:34`, `:35`, `:43`, validator at `:148`, `:180`, `:181`, `:264`). `FluentValidationBehavior` puts those sentences in `Detail` (`fluent-validation-behavior.cs:63`), and `ChatReadinessProbe.UserText` shows that detail. The sentence does not mention starting a new conversation.

`RelayChatClient.ToCommand` sends `ToTurns` of the whole list (`relay-chat-client.cs:106`, `:112`). `ToTurns` drops empty turns and caps images. No SPA code reads `MaxMessages`, `MaxMessageTextLength`, or `MaxRequestCharacters` to trim turns or text. The only mention of the text limit is the picture note in `agent-image-outcome.cs:8`. `AgentAskInstructions` caps instructions at 7,000, under the separate 8,000 instruction limit.

`UIAgent` appends the outgoing user message to its history before the call, and appends the response only after `GetStreamingResponseAsync` finishes. `FunctionInvokingChatClient` yields each tool round (the assistant call, then the tool result) and those messages are kept when the stream completes. A successful tool-using exchange therefore grows the committed transcript by the user message plus at least two more. After enough exchanges the next request has more than 40 turns. `AgentContext.RetryAsync` resubmits the same user message, and `SendMessagesAsync` appends it again onto that already-over-limit history, so Retry fails. `SendMessageAsync` still accepts a new message while status is `Error` (it blocks only `Streaming` and `AwaitingInput`), and that send fails the same way. `NewConversation` builds an empty thread. A reload does too: `AskConversationThread` is memory only.

An oversized tool result does not cause that permanent stall. `ListMyFeedback` returns every filing (items omit the body; the list is uncapped) and `OpenFeedback` returns the body (max 8,000) plus an uncapped thread, and neither tool cuts the payload. The follow-up model call that carries the result fails. Because the response is committed only after the stream completes, that result is not kept. Retry of that turn runs the tool again and fails again. A later message that does not include the result can succeed.

Keeping the last 40 turns and cutting tool results to 16,000 still leaves a request over 256,000 characters: 40 fields of 16,000 are 640,000, and `FitsBudget` also counts instructions and tool declarations. User and assistant text are subject to the same 16,000 cap, and the composer sets no max length.

Corrected claim: **Violation.** A committed Ask transcript that exceeds the relay limits cannot continue, and Retry cannot recover it. Trigger: produced — enough successful exchanges that the next request has more than 40 turns, a committed user or assistant text over 16,000 characters, or a summed size over 256,000. Impact: every later send fails validation with the validator detail, which does not say to start over. Retry appends the same user message again and sends the full transcript. A new message while status is Error fails the same way. New conversation, and a reload, start empty. An oversized tool result fails only that turn: it is not committed, Retry re-runs the tool and fails again, and a later message that omits it can succeed. Fix: in `RelayChatClient`, shorten every text and tool result to `MaxMessageTextLength`, then drop oldest complete exchanges until both `MaxMessages` and `MaxRequestCharacters` hold, keeping each tool call with its result and with the picture turn `ToTurns` adds for that run. Recurrence: a test that runs an over-limit history through `ToCommand` and then the contract validator.

ORACLE_RESULT: Done

Status: complete
