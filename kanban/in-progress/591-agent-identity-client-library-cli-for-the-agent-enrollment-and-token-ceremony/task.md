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

## Goal (implementer restatement)

Give agents one supported way to run the agent key ceremony instead of each one rebuilding it.

- A reusable .NET client a .NET agent can reference without the CLI: it holds a P-256 key the
  caller supplies (PEM) or generates, computes key id = SHA-256(SPKI), signs the
  domain-separated `Register.v1` / `Token.v1` data in DER through `AgentKeyProof.BuildSignedData`,
  and makes the two-step HTTP calls for register and for token over a caller-owned `HttpClient`.
  It sends `nickname`, not `label`.
- `tools/agent-identity-cli` is rebuilt on that client (no second copy of the ceremony) and gains
  machine-friendly commands: `register`, `token`, and `key-id`, with output an agent in another
  language can capture (`--json`, `--raw` for the bare token).
- Key custody stays with the agent: the library never touches the file system, and the CLI only
  reads the key from a path (or stdin) the agent names.

Acceptance: a test registers a key and then gets a token from a running local server through the
library; the CLI has register, token, and key-id commands; `auth.md` tells an agent how to use the
CLI (and says `nickname`).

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

- [x] Existing `tools/agent-identity-cli` reviewed; reuse / extract decision recorded
- [x] .NET client library covering register and token ceremonies
- [x] Thin CLI on the library: register, token, print key id
- [x] Round-trip test (register, then token) against a local server
- [x] `auth.md` updated with how an agent uses the CLI
- [ ] PR open, CI green

## Review

- Round 1: M1, the round-trip test exclude sat on the `(!postgres)` list. Fix pass moved it to the unconditional `(true)` list.
- Round 2: Done
## Notes

- Spec mismatch: the `auth.md` ceremony table lists the optional complete-register field as
  `label`, but the server contract renamed it to `nickname` (task 248-001). A client that
  still sends `label` gets no error, but the name is dropped. The in-repo CLI already sends
  `nickname`. The library and CLI should use `nickname`; fixing the `auth.md` wording can ride
  along with this task's `auth.md` update.
- Placement of the new library (new project under `source/libraries/`, part of
  TimeWarp.Identity, or extracted from `tools/agent-identity-cli`) is for the implementer to
  decide and record.

### Implementer decisions (task 591)

- **Placement: inside TimeWarp.Identity, folder `clients/agent-key/`.** No new package. The
  ceremony's server half (`AgentKeyProof`, `AgentPublicKey`) already ships there, the CLI already
  references it, and a separate package would add release and pin plumbing for one consumer
  (the org). A .NET agent references TimeWarp.Identity and uses `AgentKeyPair` +
  `AgentIdentityClient`. Public surface: `AgentKeyPair` (Generate, FromPem, KeyId, PublicKey,
  ExportSubjectPublicKeyInfo, ExportPkcs8Pem, Sign), `AgentIdentityClient` (RegisterAsync,
  IssueTokenAsync, route constants), `AgentKeyRegistration`, `AgentAccessToken`,
  `AgentIdentityRequestException`.
- **Extract, not a second client.** The CLI's ceremony code (`services/agent-signing.cs`, the
  four ceremony calls in `agent-http-client.cs`, and the ceremony wire DTOs) was removed. `register`,
  `token`, `demo`, and `money-path` now call `AgentIdentityClient`. `AgentHttpClient` keeps only
  whoami and the metered call.
- **Custody.** The library never touches the file system: it takes PEM text or generates a key the
  caller persists. The CLI reads the key only from the path the agent names (`--key-file`), or from
  stdin with `--key-file -`, so a key in a secret manager never has to be written to disk. `keygen`
  stays as a convenience that writes to the path the caller picks. The sidecar `*.store.json` (no
  private key) is kept for `whoami`; `--no-store` or a stdin key skips it.
- **CLI for other languages.** New `key-id` command (bare key id; `--json` adds the public key).
  `register --json` and `token --json` / `--raw` print one stdout line and nothing else. `register
  --label` became `--nickname` to match the contract.
- **Round-trip test placement.** `web-server-integration-tests/features/identity/agent-identity-client-round-trip-tests.cs`,
  excluded from the template in `.template.config/template.json` in the unconditional `(true)` list
  beside `tests/libraries/timewarp-identity-tests/**`: generated apps pin a published
  TimeWarp.Identity that may predate the client (2.0.0-beta.37 has no `AgentIdentityClient`). Round
  1 M1 found it in the `(!postgres)` list, which left it in the default app.
- **`auth.md`:** ceremony table now says `nickname`; "Onboarding tools" documents the CLI commands,
  output flags, stdin keys, the sidecar, and a .NET snippet. `SKILL.md` was not changed (its
  digest is pinned in `agent-skills/index.json`).

## Results

TimeWarp.Identity now ships an agent identity client in `clients/agent-key/`: `AgentKeyPair`
holds an ECDSA P-256 key the caller supplies (PEM) or generates, derives key id = SHA-256(SPKI),
and signs the domain-separated Register.v1 / Token.v1 data in DER through
`AgentKeyProof.BuildSignedData`; `AgentIdentityClient` runs both two-step ceremonies over a
caller-owned `HttpClient` and sends `nickname`. `tools/agent-identity-cli` is rebuilt on it (its
private ceremony code is gone) and adds a `key-id` command, `--json` / `--raw` single-line output
for agents in other languages, `--key-file -` for a key piped on stdin, and `--no-store`. A
round-trip integration test registers a key and gets a token from the local web server through
the client, then calls `/api/identity/agent/me` with the bearer. `auth.md` documents the CLI and
the .NET client and fixes the `label` → `nickname` field name.

### How to validate

Gates run (this pass):

- `./bin/dev build` — PASS, 0 errors, 0 warnings (run after the last edit).
- `./bin/dev test` with the four files below — PASS, 4 runs, 0 failed:
  - `tests/libraries/timewarp-identity-tests/clients/agent-key-pair-tests.cs` — passed (8 tests)
  - `tests/libraries/timewarp-identity-tests/clients/agent-identity-client-tests.cs` — passed (6 tests)
  - `tests/tools/agent-identity-cli-tests/signed-data-vectors.cs` — passed (9 tests)
  - `tests/container-apps/web/web-server-integration-tests/features/identity/agent-identity-client-round-trip-tests.cs` — passed (3 tests)
- `./bin/dev deps check` — not run: no package reference changed.

Fix pass (review round 1 M1, template exclude moved to the unconditional list):

- `./bin/dev build` — PASS, 0 errors, 0 warnings.
- No test file touched; the change is `.template.config/template.json` only.
- `./bin/dev template-smoke` (default variant) — SUCCEEDED; the generated `SmokeDefault` and
  `Contoso.Shop` apps have no `agent-identity-client-round-trip-tests.cs`.
- `dotnet run tools/agent-identity-cli/agent.cs -- --help` — compiles warning-free and lists
  `key-id`, `register`, `token` (the CLI runfile is not part of `dev build`).

Smoke:

```bash
A="dotnet run tools/agent-identity-cli/agent.cs --"
$A keygen -k /tmp/a.pem
$A key-id -k /tmp/a.pem                  # bare key id
$A key-id -k /tmp/a.pem --json           # {"keyId":…,"publicKey":…}
cat /tmp/a.pem | $A key-id -k -           # same key id from stdin
openssl ecparam -name prime256v1 -genkey -noout -out /tmp/o.pem
$A key-id -k /tmp/o.pem
openssl ec -in /tmp/o.pem -pubout -outform DER | openssl dgst -sha256 -binary | basenc --base64url | tr -d '='
$A token -k /tmp/a.pem --raw -s https://localhost:1; echo $?
# with `dev run` up:
$A register -k /tmp/a.pem --nickname smoke --json
$A token -k /tmp/a.pem --raw
```

Expect: `key-id` prints the same id from the file and from stdin; the openssl SEC1 key's id equals
the openssl-computed SHA-256 of its SPKI (checked: both `9fTHVvhc…`); the unreachable-server
token prints the error on stderr and exits 1; against a running host, `register --json` prints
one `{"principalId","keyId"}` line and `token --raw` prints only the bearer. The round-trip test
is the automated form of the last two lines.

### Review disposition

- Rounds: 2. Roster: general. Round 1 effort 3 (2057 lines, cap 200). Round 2 effort 1 (by-diff 100 lines, general, cap 80).
- Counts (round 2 ledger): bug 0 open, 1 fixed, 0 wontfix. Suggestion 0. Nit 0.
- Disposition: clean. M1 is fixed. Round 2 found no new issues and no misread between the implementer restatement and the original task.
- Paths: `review/review-framework.md`, `review/round-2/merged.md`, `review/disposition.md`. Prior round: `review/round-1/merged.md`.

## Session

- Created: 527897 (2026-12-10)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 998db982-406a-4295-a8a9-cba3745d68ef, max-turns 500, Done — 2026-12-10T07:30:12Z
- Review oracle round 1: grok, effort 3, roster general, turn cap 200. Vendor session id not exposed to this process. 2026-12-10. Open findings: review/round-1/merged.md (M1).
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25edc-25bd-7562-9571-1ba3e7111d7c, max-turns 200, artifacts general.md, merged.md — 2026-12-10T07:39:53Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 9d29a690-1462-4af6-b2ec-40a1887ddfcf, max-turns 500, Done — 2026-12-10T07:50:10Z
- Review oracle round 2: grok, effort 1, roster general, turn cap 80. Vendor session id not exposed to this process. 2026-12-10. Disposition clean, 0 open. Artifacts: review/round-2/general.md, review/round-2/merged.md, review/disposition.md.