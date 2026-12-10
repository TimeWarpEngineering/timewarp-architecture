# Round 1 — general
**Date:** 2026-12-10
**Scope reviewed:** branch `task/591-agent-identity-client-library-cli-for-the-agent` vs merge-base `594964615`

## Summary

The client matches the server ceremony: ECDSA P-256, key id = SHA-256(SPKI), RFC 3279 DER signatures over `AgentKeyProof.BuildSignedData`, `nickname` on the wire, and relative routes for the four ceremony posts. The CLI calls that client for register, token, demo, and money-path, and adds `key-id`, `--json`, `--raw`, and stdin keys. The recorded build and the four named test runs cover that behavior. The template exclude for the new round-trip test sits on the `(!postgres)` modifier, so the default generated app still compiles that test against pinned TimeWarp.Identity 2.0.0-beta.37, which does not contain the new types.

The implementer restatement matches the original goal, acceptance criteria, and the custody decision the task left open. No misread.

## Issues

### Issue 1 — Severity: bug
- File: .template.config/template.json:183
- Description: `agent-identity-client-round-trip-tests.cs` calls `AgentIdentityClient`, `AgentKeyPair`, `AgentKeyRegistration`, `AgentAccessToken`, and `AgentIdentityRequestException`. Those types are added in this change. The template unconditionally excludes `source/libraries/timewarp-identity/**` (template.json line 62, condition `(true)`), so a generated app sets `UseIdentityPackages` and restores `TimeWarp.Identity` 2.0.0-beta.37 from `Directory.Packages.props`. Targeted command, to check whether that pinned package already contains the client types: `dnx ilspycmd --disable-updatecheck -l class /home/steve/.nuget/packages/timewarp.identity/2.0.0-beta.37/lib/net11.0/timewarp-identity.dll`. The class list has `AgentKeyProof`, `AgentPublicKey`, and `AgentScopes`, and has no `AgentIdentityClient` or `AgentKeyPair`. The new exclude entry is inside the `(!postgres)` modifier (template.json line 133). Postgres defaults to true (template.json line 220), and `web-server-integration-tests` is in `timewarp-architecture.slnx`, so the default generated app still builds this test and fails to resolve the new types. The test Design region and the task Notes say the file is excluded from the template for this reason. `dev template-smoke` rewrites platform pins to a `2.0.0-smoke` package packed from this commit, so that gate would compile the test and would not show this failure. The recorded `## Results` do not include template-smoke.
- Suggestion: Move `tests/container-apps/web/web-server-integration-tests/features/identity/agent-identity-client-round-trip-tests.cs` to the unconditional `(true)` exclude list, beside `tests/libraries/timewarp-identity-tests/**`.
- Status: open
