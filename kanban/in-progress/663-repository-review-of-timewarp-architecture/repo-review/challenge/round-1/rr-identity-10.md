# RR-identity-10 by grok-4.7 (reviewer-grok)

I'll judge RR-identity-10 against the review standards, the finding's evidence, and the cited code. Reading those sources first.

The two handlers are in front of me. Next I’ll check the claim types, project edges, and whether tests already keep the shared steps in step.

RR-identity-10 Revise

Corrected claim: Opportunity. Web and api each keep a bearer handler. `HandleChallengeAsync`, `HandleForbiddenAsync`, `TryValidateDpop`, and `IsAgentTokenScheme` match. Web alone inserts `RecordDelegatedRequest` and `LogDelegatedRequest` between the forbidden handler and `TryValidateDpop`. `HandleAuthenticate` is a second policy: a missing credential, and where a delegated grant is refused.

The copied methods are web `agent-token-authentication-scheme-server.cs:194-230` and `:250-277`, and api `agent-token-authentication-handler-server.cs:121-157` and `:159-186`. The logging methods are web `:232-248`. The header, scheme, `Validate`, and principal-liveness prefix also matches (web `:117-143`, api `:64-90`). Both principal-id constants are the string `timewarp:principal_id` (`identity-session-defaults-server.cs:23`, api `agent-token-defaults-server.cs:27`).

Web fails when the issuing credential is missing or revoked (`credential?.IsRevoked != false`, `:145-148`). Api fails only when this host's store holds it as revoked (`== true`, `:92-96`). Api's Design at `:22-25` gives the reason: the key row usually lives on web. That path is produced. `get-agent-bearer-identity-tests.cs:24-25` and `:133-140` issue a token with `CredentialId.New()` and no credential row, and `:74-80` expects 200.

Web revalidates a delegation only after DPoP succeeds (`:151-184`): live link, same actor and subject, active subject, extra claims, use stamp, activity tags, and the log line. Api refuses any delegated grant before DPoP (`:98-101`, Design `:30-32`). A valid proof is accepted into the replay store at `dpop-proof.cs:178`. One shared sequence changes a produced result. Web's predicate rejects api's credential-less grant. Api's early refuse leaves a bad proof on a delegated grant as `Bearer error="invalid_token"` and does not consume its `jti`. Web's later check consumes a valid `jti` and returns the DPoP challenge when the proof itself fails.

Parity is not comments alone. Both suites assert a bare `Bearer`, `invalid_token`, and `insufficient_scope` (web `agent-protected-endpoint-tests.cs:82`, `:91`, `:102`; api tests `:100`, `:110`, `:120`). Web also asserts the DPoP failure challenge at `:147`, `:159`, `:181`, and `:233`. Api's success test sends a real DPoP proof. No test diffs the two files, and api has no delegated-grant test. The api handler Design at `:7` calls the split intentional parity. The defaults Design at `:14-17`, and task 104-030, say api-server does not reference web assemblies.

`TryValidateDpop` needs `PublicRequestOrigin` (`foundation-server/public-request-origin.cs:23`) and `DPoPProof` (timewarp-identity). `timewarp-identity.csproj` is `Microsoft.NET.Sdk`, has no ASP.NET reference, and stays on foundation-domain (`:77-80`). `foundation-server.csproj:20` references only foundation-infrastructure. `yarp.csproj:39` and `grpc-server.csproj:27` reference foundation-server, so that package cannot take TimeWarp.Identity to host this handler.

Fix: share those four methods, and the common authenticate prefix, from a project that only web-server and api-server reference. Web still fail-closes a missing credential and revalidates delegation after a valid proof. Api still accepts a credential it does not hold and refuses a delegated grant before the proof. Recurrence: one copy of the four methods, the existing api test with no credential row, and an api test that a delegated grant is 401 `Bearer error="invalid_token"` when the DPoP proof is valid.

ORACLE_RESULT: Done

Status: complete
