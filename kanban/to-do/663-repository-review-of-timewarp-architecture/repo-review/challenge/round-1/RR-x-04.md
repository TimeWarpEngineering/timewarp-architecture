# RR-x-04 by grok-4.7 (reviewer-grok)

I'll judge only RR-x-04 against the review standards, the finding's evidence, and the cited code.

The finding claims parsers of untrusted input can throw and that nothing enforces the Design rule. I'll check the cited sites and the related findings against the code.

The cross-finding rests on four parser bugs and a missing check. I'll read those sites and look for an existing enforcement.

RR-x-04 Revise

The missing check is real. Nothing in the analyzers, the audit, or the library tests fails a build when a `Try*` parser throws. The Design regions that state the rule are local: `agent-public-key.cs:44-45`, `cose-key.cs:16-17`, `webauthn-registration.cs:43-44`, `mpp-credential.cs:8-10`, and `nostr-event.cs:10-11`. DPoP’s own Design does not say this. Its handler does (`agent-token-authentication-scheme-server.cs:58-63`): a bad proof `Fail`s with `invalid_dpop_proof`. MCP says a bad body is HTTP 400 (`mcp-endpoint-server.cs:18-19`). The four cited lines are throw sites, and the throws are constructed. They are not one case, and one JSON reader in `timewarp-identity` does not cover them.

`agent-public-key.cs:107` reads `ecParameters.Curve.Oid.Value` after a successful import and catches only `CryptographicException`. That path is SPKI, not JSON. An explicit-curve key throws before `ecdsa = candidateECDsa` (`:108`), so the `finally` in `TryParse` does not dispose the imported key. The route is anonymous agent-key registration.

`cose-key.cs:92`, `:96`, `:99`, and `:104` call `CborReader.ReadInt32`. The filter at `:146` is only `CborContentException` or `InvalidOperationException`. An integer outside `Int32` throws `OverflowException` on anonymous passkey registration. That is CBOR.

`dpop-proof.cs:263` is `JsonNode.Parse` with the default options, and the `catch` is only `JsonException` (`:266`). The dictionary is built on the first index, `TryString` at `:289`, so a second `typ` throws `ArgumentException` after `TryParseJsonObject` has returned true. Both hosts call `Validate` with no catch, and only after the access token and the credential have already passed (`agent-token-authentication-scheme-server.cs:265`, `agent-token-authentication-handler-server.cs:174`). This is not an anonymous route.

`mcp-endpoint-server.cs:118` is the same parse. `IsJsonRpc` (`:280-281`) reads `jsonrpc` and throws on a second `id`. `POST /mcp` is anonymous. Outside Development, web-server’s only exception page is `UseDeveloperExceptionPage` (`program.cs:304-308`). The API host has no exception page (`api-server/program.cs:134-151`), which is the DPoP host as well.

`mpp-credential.cs:47-76` catches only `JsonException`. `MppChallenge.ReadString` (`mpp-challenge.cs:109-112`) calls `GetString` after a string check. A string token of `\ud800` throws `InvalidOperationException`. `PaymentGate` calls this only when MPP is offered (`payment-gate.cs:113-122`). A null return is a 402. The same `GetString` exists on the x402 Lightning payload, and only when that rail is offerable. `NostrEvent.TryRead` (`nostr-event.cs:151-154`) calls `TryGetInt64` and `TryGetInt32` with no `ValueKind` check, so a string `created_at` or `kind` throws `InvalidOperationException`. Those bytes are the relay’s, during the anonymous request that is waiting. BOLT11 expiry overflow is a further non-JSON throw on the x402 Lightning path.

Impact of each is a server error and an error log where a 400, 401, or 402 was promised. No stored data and no payment are exposed. The DPoP case hits only the caller who already presented a live token. “Three reviewers” is not independent confirmation: the synthesis says one model wrote every boundary file, and the MCP duplicate was merged from RR-authz-05 into RR-identity-06.

`timewarp-402.csproj:15-18` references identity for `PrincipalId` only. A public JSON reader there does not run for the SPKI, CBOR, or BOLT11 sites. MCP is `web-server` (`*-server.cs` in `feature-filename-grammar.g.props:71-75`), and web-server does not reference identity directly. A test per library of every `Try*` parser stays green while `McpEndpoint.HandleAsync` still throws.

Corrected claim: Opportunity. No analyzer, audit check, or test enforces the local Design rule that these `Try*` parsers return a failure on adversarial input. The holes are constructed and are not one JSON bug. Fix each in place: treat an unnamed curve as not P-256 before reading `Oid`; add `OverflowException` to the COSE filter; set `AllowDuplicateProperties = false` on the DPoP and MCP `JsonNode.Parse` calls so the existing `JsonException` catch applies; make the 402 string and number reads return null for an unreadable string or a wrong type, and reject a BOLT11 expiry that does not fit `TimeSpan` and `DateTimeOffset`. Recurrence: one test per library that feeds mutated bytes to every public `Try*` parser and fails on an exception past the null-argument guards, plus one anonymous MCP case with a repeated member. An exception handler (RR-hosts-06) only changes the empty 500. It does not restore the 400, 401, or 402.

ORACLE_RESULT: Done

Status: complete
