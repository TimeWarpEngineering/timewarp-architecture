# RR-tests-01 by grok-4.7 (reviewer-grok)

I'll judge only RR-tests-01 against the review standards, the finding's evidence, and the cited code. Reading those sources first.

RR-tests-01 Revise

Corrected claim: Violation. `Registration_Should_MatchTheSeedAndTheAgentTokenScheme` and `Registration_Should_Match_The_Identity_Session_Scheme` are `public static void` in registered classes and never run. Jaribu `DiscoverTests` keeps a public static method only when its return type is `Task`. `IsNearMissTest` warns for `async void`, `Task<T>`, `ValueTask`, and an open generic `Task`. A plain `void` method is not a near-miss, so the run stays silent, including under `strictSignatures`. Nothing in this repo calls either method. The Jaribu analyzer assembly only contains `TautologyAnalyzer`.

Trigger holds, and it is produced. Both classes register with `RegisterTests` from a module initializer (`open-api-bearer-security-tests.cs:30`, `open-api-operation-security-tests.cs:34`). `TimeWarp.Jaribu.TestingPlatform` 1.0.0-beta.25 runs them through `TestRunner.RunTestsAsync`, which uses that same `DiscoverTests` filter. Every run of `web-server-integration-tests` omits these two methods. They are the only public static `void` methods whose bodies assert. The other `public static void` methods in test files are helpers or analyzer fixtures.

Impact, narrowed. Neither method reads `/openapi/v1.json`. The published document is already checked by `Task` methods in the same classes: `SeedGrant_Should_DocumentTheGrantingScope`, `Session_Scheme_Should_Be_The_Ceremony_Cookie`, and the route security tests. Probe endpoints call `Policies(...)`, `ScopesFor` reads `PolicyScopes`, and `SeedGrant` compares the document to `AgentScopePermissionSeed`. The document scheme keys are the constants `JWTBearerAuth` and `IdentitySessionCookie`. A change that alters those keys, the published cookie name, the published scopes, or which operations require a scheme fails those `Task` tests.

The session method compares `OpenApiSessionCookieRegistration.Create()` with `AuthenticationSchemeNames.IdentitySession`, `IdentitySessionDefaults`, and `IsDefaultScheme`. `Create()` passes `IdentitySessionDefaults.Scheme`, `IdentitySessionDefaults.CookieName`, and `true`. A mismatch that this method could see also drops or renames session security in the document, which the `Task` tests already reject.

The check no running test repeats is in the bearer method: it reflects `TimeWarp.Architecture.Configuration.AgentTokenDefaults` in the web-server assembly and requires `Scheme` to equal `AuthenticationSchemeNames.AgentToken`. Both are `"agent-token"` today. The handler registers `AgentTokenDefaults.Scheme` (`web-server-authentication.cs:156`). The document matcher uses the registration scheme, which `Create()` sets from `AuthenticationSchemeNames.AgentToken`. If only the handler constant changes, the published document and the `Task` tests stay green, and the live scheme no longer matches the contract scheme.

The remedy holds. Return `Task` from both. Their bodies do not await, so `Task.CompletedTask` is enough. From the current constants and `Create()` bodies, both would pass. Recurrence holds: extend the near-miss check to a public static `void` method in a registered class. The existing strict-signature option does not see plain `void`.

Counterexample to the written impact: renaming the published scheme, the cookie name, or a probe scope fails the `Task` tests. That does not remove the finding. The two methods still never run, and the handler-scheme check stays unguarded.

ORACLE_RESULT: Done

Status: complete
