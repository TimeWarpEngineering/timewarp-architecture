# Round 2 — merged findings
**Date:** 2026-12-12
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 3 | 0 |

## Issues

Round 1 IDs are carried forward with their re-verified status. The fix delta produced no new findings.

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/identity/agent-token-authentication-scheme-server.cs:188; source/container-apps/api/platform/identity-host/agent-token-authentication-handler-server.cs:149
- Description: The expected DPoP `htu` was built from the internal hop behind the YARP ingress.
- Source: general (round 1)
- Disposition notes: Re-verified in round 2. Both handlers use `PublicRequestOrigin.Resolve` + `Request.Path` (null → fail). Forwarded-origin positive and negative tests are present, and the ingress run is recorded.

### M2 — Severity: bug — Status: fixed
- File: tools/agent-identity-cli/services/os-agent-key-store.cs:209
- Description: The macOS keychain write put the private key on the `security` argv.
- Source: general (round 1)
- Disposition notes: Re-verified. The key goes to `security -i` on stdin and the write is confirmed by reading it back. The macOS run is not verified (Linux host), and that is recorded.

### M3 — Severity: bug — Status: fixed
- File: kanban task.md acceptance "agent-identity-cli performs register, token, and an authenticated call end to end"
- Description: There was no recorded CLI end-to-end run.
- Source: general (round 1)
- Disposition notes: Re-verified. The run is recorded direct and through the ingress. The source-generated JSON context covers all five wire types.

### M4 — Severity: suggestion — Status: fixed
- File: tests/tools/agent-identity-cli-tests/agent-key-custody-tests.cs
- Description: The fallback branches were untested, and a test mutated the process env.
- Source: general (round 1)
- Disposition notes: Re-verified. All six branches are tested in temp dirs with an injected env reader.

### M5 — Severity: suggestion — Status: fixed
- File: both bearer handlers (`IsAgentTokenScheme`)
- Description: The `Authorization: DPoP` scheme was not accepted.
- Source: general (round 1)
- Disposition notes: Re-verified. Accepted beside Bearer; there is a test, and it is recorded in the Design region and `auth.md`.

### M6 — Severity: nit — Status: fixed
- File: tools/agent-identity-cli/services/agent-key-custody.cs
- Description: The load path printed the wrong fallback warning.
- Source: general (round 1)
- Disposition notes: Re-verified. There are four per-path warnings, carried on `AgentKeyLocation.Warning`.

### M7 — Severity: nit — Status: fixed
- File: source/libraries/timewarp-identity/clients/agent-key/dpop-delegating-handler.cs; tools/agent-identity-cli/services/os-agent-key-store.cs
- Description: The default inner handler leaked, and `CngKey` was not disposed.
- Source: general (round 1)
- Disposition notes: Re-verified. There is no default inner handler, and all callers pass one. `CngKey` is disposed, and the hand-off is exception-safe.

### M8 — Severity: nit — Status: fixed
- File: source/libraries/timewarp-identity/tokens/dpop-proof.cs:133; source/libraries/timewarp-identity/tokens/in-memory-dpop-replay-store.cs
- Description: The `htm` compare was case-insensitive, and the replay store pruned on every request.
- Source: general (round 1)
- Disposition notes: Re-verified. The compare is ordinal, and pruning is lazy (interval or capacity). Tests are present.

## Duplicates / conflicts

- None. Single reviewer, and no new findings. Observations that fall below the finding bar are listed in `general.md`. One is a pre-existing edge: a failed forced keychain overwrite leaves the old keychain key preferred on load.

## Evidence

No screenshots were listed under `evidence/` for this review, so none were viewed. The change has no page UI.
