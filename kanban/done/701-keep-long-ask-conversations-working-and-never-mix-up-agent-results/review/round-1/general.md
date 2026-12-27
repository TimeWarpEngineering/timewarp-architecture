# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 96ba26e875ed4334fcd788412c6e3e655fd965d8..9ee41db89e778b782971c75542a5fd19f2cd1d76
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/container-apps/web/projects/web-spa/features/application/agent/relay-chat-client.cs:152

Opportunity. Shorten cuts text and tool results to a bare 16,000-character prefix, and nothing in the turn tells the model it was cut. Only the person sees the OutcomeNotification. Trigger (produced): a tool result over MaxMessageTextLength. ListMyFeedback serializes every filing with no cap, and OpenFeedback returns the body plus an uncapped thread. Impact: before this change that request failed with a visible error. Now the model receives JSON that stops mid-record and can answer a count or a 'did I report X' question as if the list were complete. The same file already avoids this for pictures: OmittedPictureText exists 'so the model knows one existed'. Fix: when Shorten cuts, append a short constant marker (for example '\n[Cut here: the rest was too long to send.]') and reserve its length, so prefix plus marker stays within MaxMessageTextLength. Keep the surrogate-pair check at the new cut point. The marker also makes the separate whitespace-only '…' case unnecessary. Add the reason to the Design region. Recurrence: change Relay_Shortens_Text_And_Results to assert that each shortened field ends with the marker and is no longer than MaxMessageTextLength. The scripted API already runs the contract validator on the command.

## Reviewer notes

Scope: the diff from 96ba26e87 to 9ee41db89, the CompleteAgentChat contract and validator, the Ask client chain (AskTagChatClient, AskScreenshotChatClient, FunctionInvokingChatClient, RelayChatClient), NotificationState, every AgentCallOutcome writer and reader, the changed tests, and the recorded results in work.md.

Trimming: exchange starts are recorded before picture turns are inserted, and only for user messages that survive the empty-turn filter. Approval responses and tool pictures therefore never start an exchange. The loop skips starts that would still leave more than 40 turns, removes from the front up to a start, and rechecks with Validator.FitsBudget, so the relay and the server share one total. Every cut lands on a user turn, so a call, its result and its picture stay together. If the latest exchange alone cannot fit, the person is told to start a new conversation with a shorter request. The visible history is not changed.

Notice: OutcomeNotification collapses identical bars, so the requests of one tool loop show one bar. A dismissed bar returns on the next shortened request, which fits the requirement to tell the person.

Result holder: AsyncLocal flows the holder into the awaited handler, and each CaptureAsync restores the previous value even on failure. Set does nothing when there is no holder, so a click cannot write to an agent's result. Both callers, the WebMCP dispatcher and the catalog function, use it, and no reader of the old shared slot remains.

Tests: the scripted API runs the contract validator on each command, and a validation failure makes the relay throw, so the three new relay tests prove the output is valid. The overlap test covers a feedback write, a captured screenshot call and a direct dispatch before the feedback call reads its result. No assertion or check was weakened. The recorded build, test and audit results cover the change, and I ran no gate or targeted command.

Conclusion: both findings are fixed. One suggestion is open: tell the model when its input was cut.
