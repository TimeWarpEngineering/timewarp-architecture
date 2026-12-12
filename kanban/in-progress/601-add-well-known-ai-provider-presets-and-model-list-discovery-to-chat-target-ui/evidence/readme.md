# Evidence for task 601

Captured against the in-process web-server and WASM SPA by `ChatTargetEditor_Given_Wasm.Admin_And_Profile_Should_Show_The_Shared_Editor` (`./bin/dev test tests/container-apps/web/web-spa-playwright-tests/chat-target-editor-playwright-tests.cs`). Signed in with a new passkey (Administrator; sidebar display name Member). Memory secret store, no host `AI:ApiKey`, so both forms stay editable. The API key is never shown.

- evidence/admin-ai.png route /Admin/AI principal first passkey Administrator look at Provider xAI, locked Endpoint https://api.x.ai/v1, API key, Load models, and Model grok-4.7
- evidence/profile.png route /Profile principal first passkey Administrator look at the same shared editor (Provider, Endpoint, API key, Load models, Model) under Chat target
