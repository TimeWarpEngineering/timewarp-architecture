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

## Goal (implementer restatement)

Delete Ask voice dictation from the template so no generated app ships it: the composer mic
button and voice status line, the SPA voice state and JS interop, the TypeScript capture and PCM
worklet, the `/api/agent-chat/transcriptions/stream` WebSocket endpoint and relay, and the xAI
speech-to-text client and its registration and constants. Keep chat (send, stream, tool approval),
chat targets, and model listing working.

Acceptance:
- Ask renders no mic button in any state.
- No mapped transcription route and no OpenAPI exclusion row for it; the route-coverage test no
  longer names it.
- `git grep` for `XaiSpeech`, `TranscribeAgentAudio`, `AskVoice`, `DictationRelay`,
  `SpeechEndpoint`, `transcriptions/stream` finds nothing in `source/`, `tests/`, `skills/`.
- Speech-only config, rate-limit codes, permission-policy entries, and doc text (readme, llms.txt)
  are gone; no package reference removed unless only speech used it.
- `./bin/dev build` clean, Ask render tests pass, evidence screenshot of the composer without a mic.

## Checklist

- [x] Re-run the inventory grep; extend the list above with anything it finds
- [x] Remove the server relay, endpoint, contracts, xAI speech client, and registration
- [x] Remove the SPA state, JS module members, TypeScript capture, and the mic button and its CSS
- [x] Remove speech-only configuration, rate-limit options, and permission-policy entries
- [x] Remove or update the tests; update route-coverage rows
- [x] Update skills, `llms.txt`, `auth.md`, and discovery or catalog text that mention voice
- [x] `git grep` for the removed names returns nothing outside kanban history
- [x] `./bin/dev build` 0 warnings; Ask render and chat tests pass; `./bin/dev template-smoke`
- [x] Evidence: screenshot of the Ask composer with no mic button

## Results

Ask voice dictation is removed end to end, so no generated app ships it. The composer has no mic
button or voice status line. The SPA voice state (`AskVoicePhase`, `AskVoiceCopy`, the `Dictate`
action set, and the capture release in Close and New conversation), the `AskAiJsModule` voice
members, and the TypeScript capture and PCM worklet (`ask-voice.ts`, `ask-voice-pcm-worklet.ts`) are
deleted. On the server, the `/api/agent-chat/transcriptions/stream` WebSocket endpoint and relay
(`TranscribeAgentAudio*`, `DictationRelay`), `IAgentSpeechToText`, `XaiSpeechToText`, the
`AiChatDefaults` speech constants, the DI registrations, the route mapping, `UseWebSockets` (added
only for dictation; SignalR maps its own WebSocket middleware), and the two OpenAPI exclusion rows
are deleted. The route-coverage test no longer checks a dictation route. `readme.md` and
`llms.txt` no longer mention dictation. Chat targets, the chat relay, and model listing are
unchanged. No package reference was removed: speech used only the BCL `ClientWebSocket`.

Inventory re-run: beyond the starting list, the grep also found `ask-composer.ts` (comment),
`AskSendButton.razor` (comment), `agent-surface-state.close-ask-panel.cs` and
`agent-surface-state.new-conversation.cs` (capture release), `readme.md`, the unused
`System.Net.WebSockets` and `System.Threading.Channels` global usings in web-server and
web-application, and `UseWebSockets` in `program.cs`. The rate-limit options, `appsettings*.json`,
`auth.md`, discovery documents, skills, and CSP / Permissions-Policy had no speech entries.
`git grep -nIE 'AskVoice|XaiSpeech|TranscribeAgentAudio|DictationRelay|SpeechEndpoint|SpeechToText|transcriptions/stream|ask-voice|[Dd]ictat|[Mm]icrophone|getUserMedia|grok-voice' -- source tests skills tools readme.md`
returns nothing.

Gates:

- `./bin/dev build`: PASS, 0 errors, 0 warnings (the first run failed on IDE0005 for the now-unused `System.Threading.Channels` global using; removed, rerun clean).
- `./bin/dev test` (one call, csproj test files filtered to their classes; none is a standalone runfile):
  - `tests/container-apps/web/web-server-integration-tests/open-api-served-route-coverage-tests.cs`: PASS (edited)
  - `tests/container-apps/web/web-spa-integration-tests/features/application/agent-ask-readiness-tests.cs`: PASS (covers AgentAsk)
  - `tests/container-apps/web/web-spa-integration-tests/features/application/ask-agent-session-tests.cs`: PASS (covers CloseAskPanel / NewConversation)
  - `tests/container-apps/web/web-spa-integration-tests/features/application/assistant-identity-tests.cs`: PASS (renders AgentAsk)
  - `tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-chat-telemetry-tests.cs`: PASS (covers AiChatRegistration)
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/ask-sign-in-reprobe-playwright-tests.cs`: PASS (sign in, open Ask, send, streamed answer; source of the evidence screenshots)
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/ask-approval-focus-playwright-tests.cs`: PASS (tool approval cards still work)
- `./bin/dev template-smoke`: PASS (default variant)
- `./bin/dev deps check`: not run, no package reference changed.
- Deleted test files: `transcribe-agent-audio-tests.cs`, `ask-voice-input-playwright-tests.cs`.

Evidence: [evidence/agent-ask.png](evidence/agent-ask.png) (composer with no mic button; also covers AskSendButton),
[evidence/agent-ask-answer.png](evidence/agent-ask-answer.png) (chat send and stream); see
[evidence/readme.md](evidence/readme.md).

Operator step after merge (Steven's machine only, not a walk step): `dotnet user-secrets remove XAI:ApiKey --project source/container-apps/web/projects/web-server/web-server.csproj`.

Review round 1 (general, effort 3) raised M1: removing the host `UseWebSockets` would drop the WebSocket transport from the chat hub and the InteractiveAuto circuit. Fix pass 2 marked it wontfix: SignalR's `MapConnections` (ASP.NET Core 11.0.1, decompiled) adds `UseWebSockets()` inside both the negotiate and the connection endpoint pipelines, so every hub keeps WebSockets without the host middleware. Only the deleted raw dictation endpoint needed it. Evidence is in `review/round-1/merged.md` M1. No product change in this pass, so no gate was rerun; the gate results above still cover the tree. Paths: `review/review-framework.md`, `review/round-1/merged.md`.

Review round 2 (general, effort 1) re-checked M1 against ASP.NET Core tag v11.0.1. `MapHub` calls `MapConnections`, and `MapConnections` calls `UseWebSockets()` on the negotiate pipeline and the connection pipeline. M1 stays wontfix. No new findings. Final counts: bug 0 open / 0 fixed / 1 wontfix; suggestion 0; nit 0. Disposition: accepted-exceptions. The Goal restatement matches the task. Paths: `review/review-framework.md`, `review/round-2/merged.md`, `review/disposition.md`.

### How to validate

Smoke: `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/ask-sign-in-reprobe-playwright-tests.cs`,
or by hand: `dev run`, sign in, open Ask, type a prompt and press Enter.

Expect:

- The composer lead row shows Tag, the camera button, and the edit-mode pill. There is no mic button in any state.
- The prompt sends and the answer streams. A tool call shows an approval card that Approve and Reject answer.
- No endpoint maps `/api/agent-chat/transcriptions/stream`, and `/openapi/v1.json` `x-timewarp-excluded-routes` has no transcription row.
- `git grep -E 'AskVoice|XaiSpeech|TranscribeAgentAudio|DictationRelay|transcriptions/stream' -- source tests skills` prints nothing.

## Depends on

- 616

## Review

- Round 1: M1 wontfix (SignalR `MapConnections` adds `UseWebSockets` per hub endpoint)
- Round 2: Done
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
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session eadcc735-7579-4461-9392-f763fb03a55a, max-turns 500, Done — 2026-12-15T05:11:14Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 28019ebc-293a-45a7-bb84-57b9b3086eff, max-turns 500, Done — 2026-12-15T05:11:37Z
- Review round 1: general (grok, session 01a2781d-11ea-7c53-8eae-551b7cd6571c), effort 3, turn cap 200, 2026-12-15. One open bug (M1). Disposition is not written. See `review/round-1/merged.md`.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2781d-11ea-7c53-8eae-551b7cd6571c, max-turns 200, artifacts general.md, merged.md — 2026-12-15T05:18:13Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 5cc83cd1-6e24-403a-8efb-be40afee0c5d, max-turns 500, Done — 2026-12-15T05:19:05Z
- Review round 2: general (grok), effort 1, turn cap 80, 2026-12-15. M1 stays wontfix. Disposition accepted-exceptions. Session id was not supplied to this oracle. See `review/round-2/merged.md` and `review/disposition.md`.
- Installed ganda changed during this walk: was 12288 bytes bb8d025c9a5cadd7e8cf749e434f22a85f2de6464d8442c83957a6f1b016f46c; now 12288 bytes 8f2c40d45d9159849cfdaf27187fdf35c9db96d1c11a65ed9105cdcdc8ce4d45
