# Evidence for task 601

Captured from this worktree's AppHost (`aspire start`, ingress https://arch.timewarp.work) with playwright-cli after `dev db reset`. Signed in with a new passkey (first account is Administrator; sidebar display name Member). No host `AI:ApiKey`, so both forms stay editable. The API key is never shown. Recaptured in the review round 1 fix pass for the new locked-endpoint hint.

- evidence/chat-target-editor.png route /Admin/AI principal first passkey Administrator look at the shared ChatTargetEditor: Provider xAI, locked Endpoint https://api.x.ai/v1 with the hint "Set by the provider. Choose Other to enter a custom endpoint.", API key, Load models, and Model grok-4.7
- evidence/ai-page.png route /Admin/AI principal first passkey Administrator look at Chat target with Provider xAI, the locked-endpoint hint, Load models, and Model grok-4.7
- evidence/profile-page.png route /Profile principal first passkey Administrator look at the same shared editor (Provider, locked Endpoint hint, API key, Load models, Model) under Chat target with Save chat target
