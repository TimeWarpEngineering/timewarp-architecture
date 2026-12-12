# Evidence for task 600

Captured from the in-process Web.Server Playwright host (`ClearChatTarget_Given_Wasm.HostKey_Should_Show_The_Policy_As_Having_No_Effect`) with a complete non-xAI host triplet (`https://llm.example.test/v1`, `example-host-model`). Signed in with a new passkey (Administrator). The API key is never shown.

- evidence/admin-ai.png route /Admin/AI principal first passkey Administrator look at Managed by the host with Endpoint https://llm.example.test/v1 and Model example-host-model, never the API key
- evidence/profile-page.png route /Profile principal first passkey Member look at the Chat target host notice naming example-host-model at https://llm.example.test/v1
- evidence/agent-ask.png route /Admin/AI (Ask panel open) principal first passkey Member look at Deployment chat target example-host-model at https://llm.example.test/v1 overriding site and personal targets
