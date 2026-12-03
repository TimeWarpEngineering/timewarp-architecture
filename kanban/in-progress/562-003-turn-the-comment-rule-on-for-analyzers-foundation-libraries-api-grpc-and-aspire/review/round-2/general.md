# Round 2 — general
**Date:** 2026-12-03
**Scope reviewed:** fix commit `8ec4dcae2` (implement-fix-2) against `8973c5270`: 69 `.cs` files
plus the kitchen. Re-verified round-1 M1–M6, then swept the six areas' comment lines for the
round-1 garble patterns (`// .`, ` 's `, `( `, `(,`, ` in )`, word-space-period, `.:`, trailing
`(`, `F-0nn`, `round-N`, `finding M`, ISO dates) with one read-only `rg` over
`source/analyzers source/foundation source/libraries source/container-apps/{api,grpc,aspire}`.

## Summary

The fix pass is comment-only and repaired most of round 1. The nullability rationale (TWA0002 /
TWA0003 and the skipped shapes), the `/api/` single-route reason (500 `AmbiguousMatchException`),
the `publishValueAsDefault` reason, foundation bases being skipped, the `FromSymbol` caller filter,
and the sole server-auth marker are now written under their members (M2). The grpc Design states
the opt-in registration directly (M3). `Conditional:` / `Main:` / `This file:` labels and
duplicate restatements are gone, and the api test `Run:` lines moved to Purpose (M4). Finding ids,
round labels, bare task ids, and decision dates are gone except one site (M5). The Prometheus,
Azure Monitor, gRPC client, and macOS opt-ins are each one Design line (M6). Deletions I checked
against the surviving Design text are real duplicates (GetPairedContractAssemblies "vouch",
http-api-service 204 and GET/DELETE query string, aggregate-db-context deleted roots and
child-only mutation, MapDefaultEndpoints live/Development split). A handful of garbled sites the
round-1 sweep named, or that match its patterns, are still broken (M1), and the fix introduced a
tautological parenthetical (M7). No product behavior changed; the recorded gates (`dev build`, two
api runfile tests, `ganda repo audit`) cover a comment-only delta, and skipping template-smoke is
justified because no `#if` neighbour changed.

## Issues

### Issue 1 (carries M1) — Severity: bug
- File: `source/container-apps/aspire/projects/aspire-app-host/web-server-resource.cs:40`;
  `…/web-server-resource.cs:38`; `…/aspire-app-host/publish-target.cs:157`;
  `…/aspire-app-host/ingress-resource.cs:162`, `:170-172`, `:196-197`;
  `source/libraries/timewarp-identity/ceremonies/agent-key/agent-public-key.cs:23`
- Description: Folded text is still garbled at these sites:
  - `web-server-resource.cs:40` "run mode only ( web-server gets …" — dangling `(` from a stripped
    id. This site was named in round 1 (`general.md` line 80) and was not touched.
  - `web-server-resource.cs:38` "(PublishAsContainerAppsEdge). Null in publish mode;" — the fix
    capitalized the fragment but did not name what is null.
  - `publish-target.cs:157` "appsettings.json Parameters ( No dashboard: …" — dangling `(` and a
    fused sentence.
  - `ingress-resource.cs:162` "// the browser loads the SPA from the ingress, so …" — dropping the
    `Conditional:` label left a lowercase fragment with no member or subject (this is the CORS
    origin reason for the run-mode ingress block).
  - `ingress-resource.cs:170-172` "This dates from the original-Host forwarding (…); sends the
    destination host instead but keeps …" — "sends" still has no subject (round-1 site
    "This dates 's original-Host", `general.md` line 63; half fixed).
  - `ingress-resource.cs:196-197` "(generated: WebServerApiRoutePrefixes.All from the
    web-contracts ApiRoute templates Each literal segment …" — unclosed `(` and a missing period.
  - `agent-public-key.cs:23` "catch-CryptographicException-only guard)." — the fix removed the
    opening "(round-1/round-2 lessons …" but kept the closing `)`.
- Suggestion: name the subject at each site (the ForwardPublicHost transform, the external URL /
  public host that is null, the Parameters it refers to), close or drop the parentheses, and give
  the line 162 fragment its member name.
- Status: open

### Issue 2 (carries M5) — Severity: suggestion
- File: `source/libraries/timewarp-identity/ceremonies/webauthn/internal/cose-key.cs:18`
- Description: "a round-1 security review noted RSA.ImportParameters happily imports …" — a
  review-round label survived the M5 sweep.
- Suggestion: keep the fact ("RSA.ImportParameters imports a structurally valid but weak modulus
  with no minimum-strength check") and drop "a round-1 security review noted".
- Status: open

### Issue 3 (new M7) — Severity: nit
- File: `source/analyzers/timewarp-architecture-analyzers/generators/page-collector.cs:19`;
  `…/generators/page-source-generator.cs:65`;
  `source/analyzers/timewarp-architecture-convention-analyzers/contract-agreement-types.cs:41`;
  `source/container-apps/aspire/projects/aspire-service-defaults/extensions.cs:15`
- Description: replacing "(the pre-096 workaround)" with "(a hand-written alias)" makes the
  parenthetical repeat the words just before it ("distinct hand-written aliases stay legal (a
  hand-written alias)"). The fix also left a stray blank line inside the Design region in
  `contract-agreement-types.cs` (before `#endregion`) and in `extensions.cs` (between the
  opt-in packages and the AddMeter line).
- Suggestion: drop both parentheticals (or say why the aliases stay legal), and remove the two
  blank lines.
- Status: open

## Re-verified as fixed

- M2: `contract-nullability-validator-analyzer.cs:7-14`, `ingress-resource.cs:119-121`, `:196-209`,
  `postgres-resources.cs:27-43`, `contract-agreement-types.cs:37-39`, `endpoint-metadata.cs:43-45`,
  `endpoint-authorize-attribute.cs:22-23`.
- M3: `protobuf-generation-hosted-service-server.cs:8-9`; grpc-server `program.cs` Design now lists
  the proto-first calls and the opt-in registration.
- M4: `Conditional:` / `Main:` / `This file:` labels removed in aspire, api, and analyzers; the api
  test files moved `Run:` to Purpose.
- M6: `extensions.cs:10-14` and grpc-server `program.cs:13-14`.
