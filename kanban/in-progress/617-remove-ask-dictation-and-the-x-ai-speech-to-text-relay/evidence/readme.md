# Evidence for task 617

Captured by `tests/container-apps/web/web-spa-playwright-tests/ask-sign-in-reprobe-playwright-tests.cs`
(in-process Web.Server, fake upstream, signed in with a new passkey), copied from its
`playwright-screenshots/AskSignInReprobe_Given_Wasm/` output.

- evidence/agent-ask.png route / principal signed-in passkey account (host chat target configured) look at the Ask composer's lead row: Tag, camera, and the Ask first pill, with no microphone button and no voice status line; covers AgentAsk, AgentAsk.razor.css
- evidence/agent-ask-answer.png route / principal signed-in passkey account (host chat target configured) look at a sent prompt and its streamed answer, so chat still works, and the same composer with no microphone button
