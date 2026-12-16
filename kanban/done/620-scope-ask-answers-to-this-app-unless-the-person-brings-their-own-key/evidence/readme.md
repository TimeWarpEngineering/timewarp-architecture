# Evidence for task 620

Captured in Chromium against the in-process web-server and WASM SPA by
`AnswerScope_Given_Wasm.Admin_Should_See_The_Default_Save_Own_Text_And_Reset`
(`./bin/dev test tests/container-apps/web/web-spa-playwright-tests/answer-scope-playwright-tests.cs`).
Signed in with a new virtual passkey (the first account is Administrator). No host `AI:ApiKey`.

- evidence/admin-ai.png route /Admin/AI principal first passkey Administrator look at the new Answer scope card under Whose chat target: Scope select on "Instructions only (answers only about this app)", the Scope text box showing the built-in default (task 509 scope v2) because nothing is stored, "Showing the built-in default.", Save scope text, and Reset to default disabled; covers AiPage, AiPage.razor.cs
- evidence/admin-ai-own-text.png route /Admin/AI principal first passkey Administrator look at the same card after saving a site text and reloading the page: the saved text, "Showing this site's own text.", and Reset to default enabled
