# Evidence for task 600

Fix pass (review round 1): recaptured in Chromium against the in-process web-server and WASM SPA by `ClearChatTarget_Given_Wasm.HostKey_Should_Show_The_Policy_As_Having_No_Effect` (`./bin/dev test tests/container-apps/web/web-spa-playwright-tests/clear-chat-target-playwright-tests.cs`), with a complete host triplet (`https://llm.example.test/v1`, `example-host-model`) and a memory secret store so Profile renders the personal form. Signed in with a new passkey (first account is Administrator). The API key is never shown. The first captures came from `dev run` at https://arch.timewarp.work with playwright-cli.

- evidence/ai-page.png route /Admin/AI principal first passkey Administrator look at Managed by the host with Endpoint https://llm.example.test/v1 and Model example-host-model, never the API key
- evidence/profile-page.png route /Profile principal first passkey Administrator look at "No key stored." followed by the deployment chat target notice, with no "Your key is saved" clause
- evidence/agent-ask.png route /Admin/AI principal first passkey Administrator look at the muted, inset deployment chat target line under the Ask header (example-host-model at https://llm.example.test/v1)
