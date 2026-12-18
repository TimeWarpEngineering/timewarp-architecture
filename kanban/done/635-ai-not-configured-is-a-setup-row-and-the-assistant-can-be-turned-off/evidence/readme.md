# Evidence for task 635

Captured in Chromium against the in-process web-server and WASM SPA by
`AssistantOff_Given_Wasm.Admin_Should_Turn_Ask_Off_From_Setup_And_Back_On_From_Admin_Ai`
(`./bin/dev test tests/container-apps/web/web-spa-playwright-tests/assistant-off-playwright-tests.cs`).
No host `AI:ApiKey`, no fake upstream, no site chat target. The first passkey account is
Administrator; a second passkey account in its own browser context is a member.

- evidence/admin-setup.png route /Admin/Setup principal first passkey Administrator look at the new row "The Ask assistant isn't set up, so it can't answer anyone." (links to Admin → AI) with its "This is intended" button, under the existing passkey row; covers SetupPage, AuthenticationSetupChecklist
- evidence/agent-ask-admin.png route /Admin/Setup principal first passkey Administrator look at the Ask panel's not-configured view for an admin: "AI not configured", the setup command, and the new "Open Admin → AI" button; covers AgentAsk
- evidence/time-warp-page-assistant-off.png route /Admin/Setup principal first passkey Administrator look at the shell after "This is intended" on the assistant row: "Marked as intended.", the assistant row gone, and no Ask button in the app bar; covers TimeWarpPage
- evidence/admin-ai.png route /Admin/AI principal first passkey Administrator look at the new "Ask on this site" section with the switch off ("Off. Nobody sees Ask on this site.") and "Turn the assistant on", above the existing Assistant and Chat target sections; still no Ask button; covers AiPage, AiPage.razor.cs
- evidence/agent-ask-member.png route /Settings principal second passkey account (member, no settings.write) look at the Ask panel's not-configured view for a member: "The assistant isn't available yet." and a plain hint, with no command, config keys or secrets id; covers AgentAsk
