# Agent identity client library + CLI for the agent enrollment and token ceremony

## Description

Requested by Steven via Jenzi (Builder), 2026-12-10.

### Background

- Humans sign in with WebAuthn passkeys and an HTTP-only identity-session cookie.
- Agents enroll an ECDSA P-256 public key and prove possession of it to get short-lived,
  opaque, scoped bearer tokens.
- Passwords are not the primary path, and Entra / Microsoft 365 is an optional secondary path.
- Today every agent has to implement the ceremony itself against
  `POST /api/identity/agent/register/options`, `POST /api/identity/agent/register`,
  `POST /api/identity/agent/token/options` and `POST /api/identity/agent/token`: the exact
  challenge format, SPKI DER public keys, DER signatures, key id = SHA-256(SPKI), and the
  domain-separated signing strings. That is too much for mixed agents such as Claude and
  OpenCode.

### Goal

1. A .NET library that wraps the whole ceremony: crypto, challenge handling, and the HTTP
   calls for register and token.
2. A thin CLI on top of that library. Agents in any language shell out to it, get the
   short-lived token, store it, and send it as a Bearer token. .NET agents call the library
   directly.

## Spec (source of truth)

The library must match the server exactly. Read these before designing:

- `source/container-apps/web/projects/web-spa/wwwroot/auth.md`: section "Agents — public key +
  scoped token (no human sponsor)", with the ceremony table, known scopes and "Onboarding tools".
- `source/container-apps/web/projects/web-spa/wwwroot/.well-known/agent-skills/timewarp-identity/SKILL.md`:
  the agent-facing skill for the same ceremony.
- Server endpoint contracts and handlers:
  - `source/container-apps/web/features/identity/start-agent-key-registration/start-agent-key-registration-contracts.cs` (`POST api/identity/agent/register/options`)
  - `source/container-apps/web/features/identity/start-agent-key-registration/start-agent-key-registration-handler-application.cs`
  - `source/container-apps/web/features/identity/complete-agent-key-registration/complete-agent-key-registration-contracts.cs` (`POST api/identity/agent/register`)
  - `source/container-apps/web/features/identity/complete-agent-key-registration/complete-agent-key-registration-handler-application.cs`
  - `source/container-apps/web/features/identity/start-agent-token-issuance/start-agent-token-issuance-contracts.cs` (`POST api/identity/agent/token/options`)
  - `source/container-apps/web/features/identity/start-agent-token-issuance/start-agent-token-issuance-handler-application.cs`
  - `source/container-apps/web/features/identity/complete-agent-token-issuance/complete-agent-token-issuance-contracts.cs` (`POST api/identity/agent/token`)
  - `source/container-apps/web/features/identity/complete-agent-token-issuance/complete-agent-token-issuance-handler-application.cs`
  - `source/container-apps/web/features/identity/agent-key-registration-ceremony-application.cs`
- Signed-data construction and key id in the TimeWarp.Identity library:
  - `source/libraries/timewarp-identity/ceremonies/agent-key/agent-key-proof.cs` (`AgentKeyProof.BuildSignedData`)
  - `source/libraries/timewarp-identity/ceremonies/agent-key/agent-public-key.cs`

Wire facts from those files: ECDSA P-256 (ES256); public key is base64url SPKI DER;
signature is RFC 3279 DER, not P1363; key id = SHA-256(SPKI); registration signs
UTF-8 `TimeWarp.Identity.AgentKey.Register.v1:` ‖ challenge and token issuance signs
UTF-8 `TimeWarp.Identity.AgentKey.Token.v1:` ‖ challenge.

## Existing code this overlaps (read first)

This repo already has an agent identity CLI from done task
`kanban/done/104-029-agent-identity-demo-cli-walking-the-key-registration-and-token-ceremony/task.md`:

- `tools/agent-identity-cli/`: a TimeWarp.Nuru multi-file runfile (`agent.cs`) with commands
  `keygen`, `register`, `token`, `whoami`, `demo` and `money-path`. Its
  `services/agent-http-client.cs` already calls all four ceremony endpoints, and
  `services/agent-signing.cs` signs through `AgentKeyProof.BuildSignedData` via a
  ProjectReference to `source/libraries/timewarp-identity/`.
- Tests: `tests/tools/agent-identity-cli-tests/` (key store, signed-data vectors, whoami wire).
- `auth.md` "Onboarding tools" already points agents at
  `dotnet run tools/agent-identity-cli/agent.cs -- demo`.

What it does not give yet: a reusable client **library** that .NET agents can reference
without taking the CLI. Its ceremony logic lives inside CLI command handlers and internal
services.

Custody: the CLI has a `keygen` command and defaults to a key file at
`~/.config/timewarp/agent-identity/default.pem`, and it writes a sidecar `*.store.json`
(principalId, keyId, last access token; no private key) next to the key file. The
`--key-file` option already lets the caller point at a key. The implementer should decide how
this fits the constraint below and record the decision in Notes.

## Constraints

- Private key storage stays the agent's responsibility. The library and CLI accept or point to
  a key; they do not own key custody.
- `auth.md` and the identity endpoint implementations above are the spec; the library must
  match the server exactly.
- Follow repo conventions (`AGENTS.md` and the TimeWarp skills): TimeWarp patterns, Nuru for
  the CLI (`tw-nuru`), Amuru if processes are needed (`tw-amuru`), Jaribu tests (`tw-jaribu`).
- Prefer extracting or reusing the existing `tools/agent-identity-cli` ceremony code over
  writing a second, parallel client.

## Acceptance criteria

- A round-trip test (register, then get a token) against a local server.
- CLI commands for register, token, and printing the key id.
- `auth.md` documents how an agent uses the CLI.

## Checklist

- [ ] Existing `tools/agent-identity-cli` reviewed; reuse / extract decision recorded
- [ ] .NET client library covering register and token ceremonies
- [ ] Thin CLI on the library: register, token, print key id
- [ ] Round-trip test (register, then token) against a local server
- [ ] `auth.md` updated with how an agent uses the CLI
- [ ] PR open, CI green

## Notes

- Spec mismatch: the `auth.md` ceremony table lists the optional complete-register field as
  `label`, but the server contract renamed it to `nickname` (task 248-001). A client that
  still sends `label` gets no error, but the name is dropped. The in-repo CLI already sends
  `nickname`. The library and CLI should use `nickname`; fixing the `auth.md` wording can ride
  along with this task's `auth.md` update.
- Placement of the new library (new project under `source/libraries/`, part of
  TimeWarp.Identity, or extracted from `tools/agent-identity-cli`) is for the implementer to
  decide and record.

## Session

- Created: 527897 (2026-12-10)