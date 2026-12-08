# Evidence for task 581

Captured from the running app (`aspire start --isolated`, Development) with playwright-cli. Signed in with a new passkey. The `/api/agent-chat/configuration` response was mocked to `configured: true` (no xAI key on this machine), and `/api/agent-chat/completions` was mocked to return the 502 `AI credits exhausted` problem the web server now builds for a site key under `XaiByokMode.Allow`.

- evidence/ask-turn-error-light.png route / (Ask panel open) principal new passkey Member look at the Ask error banner showing the site-key credits sentence with Retry in light mode
- evidence/ask-turn-error-dark.png route / (Ask panel open) principal new passkey Member look at the same banner in dark mode: --twe-danger text on --twe-danger-tint, not pink on Bootstrap pink
- evidence/agent-ask.png route / (Ask panel open) principal new passkey Member look at the AgentAsk drawer after a failed turn: the user message, then the error banner with the site-key credits sentence and Retry (light mode)
- evidence/ask-turn-footer.png route / (Ask panel open) principal new passkey Member look at the AskTurnFooter error alert alone in dark mode: --twe-danger text on --twe-danger-tint with Retry
