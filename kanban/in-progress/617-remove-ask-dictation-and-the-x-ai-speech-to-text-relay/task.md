# Remove Ask dictation and the xAI speech-to-text relay

## Description

Remove voice dictation from Ask, end to end: the mic button, the browser capture, the
`/api/agent-chat/transcriptions/stream` WebSocket relay, and the xAI speech-to-text client.
Every generated app loses it.

Why: operating-system dictation already covers it, for free and in every field (Hex on Linux,
Win+H on Windows, macOS dictation, the mic key on every phone keyboard). The in-app path only
works in the Ask composer, needs a paid xAI key, sends user audio to a third party, and carries a
relay with its own timeouts, rate limit, error codes and fake upstream. It is also broken today:
`XaiSpeechToText` always dials xAI but authenticates with the resolved chat target's key, so a
chat target on any other provider fails with `NotAWebSocket` and the composer shows "The
recording could not be transcribed." before the user speaks. Removing it is cheaper than fixing
the key split.

Starting inventory (`git grep -lE 'AskVoice|XaiSpeech|TranscribeAgentAudio|DictationRelay|SpeechEndpoint|transcriptions/stream'`
on master at filing). Re-run it; it is a start, not the full list.

Server (`source/container-apps/web/features/agent-chat/`):
- `transcribe-agent-audio/` (contracts, endpoint, relay, runfile tests)
- `i-agent-speech-to-text-application.cs`, `xai-speech-application.cs`, `xai-speech-to-text-server.cs`
- Speech references in `ai-chat-contracts.cs` (`AiChatDefaults.SpeechEndpoint` and any other
  speech-only member) and `ai-chat-registration-server.cs`
- `projects/web-server/program.cs` (route mapping) and `web-server-open-api-excluded-routes.cs`

Web SPA (`source/container-apps/web/projects/web-spa/`):
- `features/application/agent-surface-state/agent-surface-state.dictate.cs`, `ask-voice-copy.cs`,
  `ask-voice-phase.cs`, and the dictation members of `agent-surface-state.cs`
- `services/ask-voice-capture-result.cs`, `services/ask-voice-stream-options.cs`, and the voice
  members of `services/ask-ai-js-module.cs`
- `source/features/ask-voice.ts`, `source/features/ask-voice-pcm-worklet.ts`, and any voice code
  in `ask-ai.ts`
- The mic button and voice status line in `features/application/modals/agent-ask/AgentAsk.razor`
  and its CSS

Tests:
- `tests/container-apps/web/web-spa-playwright-tests/ask-voice-input-playwright-tests.cs`
- The transcription route rows in `tests/container-apps/web/web-server-integration-tests/open-api-served-route-coverage-tests.cs`
- Any render, state, or reducer test that asserts the mic button or voice phases

Also check, and remove what is speech-only:
- The abuse rate-limit options for dictation (the `Busy` code), and any configuration section,
  `appsettings*.json` key, or Aspire wiring that exists only for speech
- The microphone permission in any `Permissions-Policy` header or CSP entry
- Skills, `llms.txt`, `auth.md`, agent discovery documents, and WebMCP or catalog entries that
  mention dictation or voice input
- A UI hint or tooltip that offers voice input

Keep: the chat target, chat relay, and model listing. They are not speech code even where they
share a file.

## Requirements

- No mic button in Ask, in any state.
- `/api/agent-chat/transcriptions/stream` is gone: no mapped route, no OpenAPI exclusion row.
- No reference to xAI speech, `TranscribeAgentAudio`, `AskVoice*`, or `DictationRelay` remains in
  `source/`, `tests/`, or `skills/` (`git grep` proves it; kanban history is exempt).
- Chat in Ask still works: send, stream, tool approval.
- No package reference is removed unless only speech used it.

## Checklist

- [ ] Re-run the inventory grep; extend the list above with anything it finds
- [ ] Remove the server relay, endpoint, contracts, xAI speech client, and registration
- [ ] Remove the SPA state, JS module members, TypeScript capture, and the mic button and its CSS
- [ ] Remove speech-only configuration, rate-limit options, and permission-policy entries
- [ ] Remove or update the tests; update route-coverage rows
- [ ] Update skills, `llms.txt`, `auth.md`, and discovery or catalog text that mention voice
- [ ] `git grep` for the removed names returns nothing outside kanban history
- [ ] `./bin/dev build` 0 warnings; Ask render and chat tests pass; `./bin/dev template-smoke`
- [ ] Evidence: screenshot of the Ask composer with no mic button

## Depends on

- 616

## Notes

- Source: Steven 2026-12-15. Voice in Ask showed "The recording could not be transcribed."
  before listening. Root cause from the live web-server log: `xAI speech-to-text stream did not
  open: NotAWebSocket` then `Dictation ended without a transcript: upstream did not open`. The
  relay sends the chat target's key to xAI's speech endpoint (Design region of
  `xai-speech-to-text-server.cs`). Steven: "I just use Hex on the machine. It's free, and it can
  paste into any damn field." Decision: remove, not fix.
- Depends on 616 because both edit `AgentAsk.razor` (616: approval-card focus; this: the mic
  button). 616 also reads how the composer behaves while an approval is pending; its focus rule
  must not depend on voice state.
- Built by tasks 453 (voice input) and 505 (move to streaming STT). Their kitchens are history; do
  not edit them.
- Operator step after merge, on Steven's machine only: `dotnet user-secrets remove XAI:ApiKey
  --project source/container-apps/web/projects/web-server/web-server.csproj`. Nothing has read
  that key since the chat target rename (38058bef4). Not a walk step.

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-15)
