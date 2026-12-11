# Evidence

Screenshots from the in-process Web.Server Playwright suites (en-US, 1280 wide), run on this branch with `./bin/dev test` and copied from the test bin output (`playwright-screenshots/<test class>/`).

- evidence/ai-page.png route /Admin/AI principal first passkey account (Administrator) look at the Chat target section: Endpoint, Model, and API key fields, "Save chat target" / "Clear chat target", and the status line "Configured, grok-4.7 at https://api.x.ai/v1, ends in …5821" (`PageContextRedaction_Given_Wasm`)
- evidence/authentication-page.png route /Admin/Authentication principal mock identity session (Member, settings.write) look at the page rendering with the site settings now read through `AiByokMode` (`AuthenticationPage_Given_Wasm`)
- evidence/agent-ask.png route / (Ctrl-K Ask) principal mock identity session (Member) look at the "AI not configured" copy naming `AI:ApiKey` and the Profile / site key hint, with no xAI wording (`AskSurface_Given_Wasm`)
- evidence/ask-privacy-banner.png route / (Ask panel) principal mock identity session (Member) look at the "Chats are recorded. Privacy" notice driven by `AI:RecordChats` and `AI:PrivacyUrl` above the composer (`AskPanelDesign_Given_Wasm`)
- evidence/ask-starter-prompts.png route / (Ask panel) principal mock identity session (Member) look at the four starter cards from `AI:StarterPrompts` defaults under the greeting (`AskPanelDesign_Given_Wasm`)
- evidence/ask-turn-footer.png route / (Ctrl-K Ask) principal mock identity session (Member) look at the turn footer (copy, feedback, Support) under a fake-upstream reply (`AskSurface_Given_Wasm`)
- evidence/profile-page.png route /Profile principal first passkey account (Ada Redaction) look at the personal Chat target section: Endpoint, Model, and API key fields and the status line with model, endpoint, and key suffix (`PageContextRedaction_Given_Wasm`)
