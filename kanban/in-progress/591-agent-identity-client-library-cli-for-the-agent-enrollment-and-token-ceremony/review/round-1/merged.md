# Round 1 — merged findings
**Date:** 2026-12-10
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: .template.config/template.json:183
- Description: `agent-identity-client-round-trip-tests.cs` calls `AgentIdentityClient`, `AgentKeyPair`, `AgentKeyRegistration`, `AgentAccessToken`, and `AgentIdentityRequestException`. Those types are added in this change. The template unconditionally excludes `source/libraries/timewarp-identity/**` (template.json line 62, condition `(true)`), so a generated app sets `UseIdentityPackages` and restores `TimeWarp.Identity` 2.0.0-beta.37 from `Directory.Packages.props`. Targeted command, to check whether that pinned package already contains the client types: `dnx ilspycmd --disable-updatecheck -l class /home/steve/.nuget/packages/timewarp.identity/2.0.0-beta.37/lib/net11.0/timewarp-identity.dll`. The class list has `AgentKeyProof`, `AgentPublicKey`, and `AgentScopes`, and has no `AgentIdentityClient` or `AgentKeyPair`. The new exclude entry is inside the `(!postgres)` modifier (template.json line 133). Postgres defaults to true (template.json line 220), and `web-server-integration-tests` is in `timewarp-architecture.slnx`, so the default generated app still builds this test and fails to resolve the new types. The test Design region and the task Notes say the file is excluded from the template for this reason. `dev template-smoke` rewrites platform pins to a `2.0.0-smoke` package packed from this commit, so that gate would compile the test and would not show this failure. The recorded `## Results` do not include template-smoke.
- Suggestion: Move `tests/container-apps/web/web-server-integration-tests/features/identity/agent-identity-client-round-trip-tests.cs` to the unconditional `(true)` exclude list, beside `tests/libraries/timewarp-identity-tests/**`.
- Source: general
- Disposition notes: fixed. The exclude entry moved from the `(!postgres)` list to the unconditional `(true)` list beside `tests/libraries/timewarp-identity-tests/**`. `./bin/dev template-smoke` passes and the generated apps have no copy of the test.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

The review prompt listed no screenshots under `evidence/`. The task kitchen has no `evidence/` directory. No page screenshots were viewed.

`source/container-apps/web/projects/web-spa/wwwroot/auth.md` was read as the agent-facing page. The page title is "auth.md — TimeWarp.Architecture template host". The section "Agents — public key + scoped token (no human sponsor)" matches the ceremony: `nickname`, the four routes, key id = SHA-256(SPKI), DER signatures, and the CLI table (`key-id`, `register`, `token`, `keygen`, `whoami`, `demo`) plus the .NET `AgentIdentityClient` snippet. Placement stays in that agents section, after the ceremony table. Copy for `--json`, `--raw`, stdin `-`, and the sidecar matches the CLI commands.
