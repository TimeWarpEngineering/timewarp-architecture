# Evidence for task 610

Captured in Chromium against the in-process web-server and WASM SPA by
`ChatTargetEditor_Given_Wasm.Admin_And_Profile_Should_Show_The_Shared_Editor`
(`./bin/dev test tests/container-apps/web/web-spa-playwright-tests/chat-target-editor-playwright-tests.cs`).
Signed in with a new virtual passkey (the first account is Administrator; the sidebar name is Member).
A memory secret store and no host `AI:ApiKey` keep both forms editable. The key typed is the fake
`xai-demo-key-610-not-real`.

- evidence/admin-ai.png route /Admin/AI principal first passkey Administrator look at the API key field masked (dots) with the Eye button inside its right end
- evidence/admin-ai-key-shown.png route /Admin/AI principal first passkey Administrator look at the same field after one click: the key reads as plain text and the button shows EyeOff
- evidence/profile.png route /Profile principal first passkey Administrator look at the personal chat target API key field masked with the Eye button inside its right end
- evidence/profile-key-shown.png route /Profile principal first passkey Administrator look at the same field after one click: plain-text key and the EyeOff button
- evidence/chat-target-editor.png route /Admin/AI principal first passkey Administrator look at the shared ChatTargetEditor component (same capture as admin-ai.png): API key masked with the Eye toggle inside the input's end slot, hint text unchanged below it
