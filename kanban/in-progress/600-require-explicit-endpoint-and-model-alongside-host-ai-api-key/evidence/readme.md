# Evidence for task 600

Captured from `dev run` at https://arch.timewarp.work with playwright-cli after a complete host triplet (`https://llm.example.test/v1`, `example-host-model`). Signed in with a new passkey (first account is Administrator). The API key is never shown.

- evidence/ai-page.png route /Admin/AI principal first passkey Administrator look at Managed by the host with Endpoint https://llm.example.test/v1 and Model example-host-model, never the API key
- evidence/profile-page.png route /Profile principal first passkey Administrator look at the Chat target host notice naming example-host-model at https://llm.example.test/v1
- evidence/agent-ask.png route /Admin/AI principal first passkey Administrator look at Deployment chat target example-host-model at https://llm.example.test/v1 overriding site and personal targets
