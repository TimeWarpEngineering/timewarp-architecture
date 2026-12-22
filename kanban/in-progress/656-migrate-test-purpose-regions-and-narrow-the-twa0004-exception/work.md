## Session

- Filed by Codex on 2026-12-22.
- Implementation: task-work implementer (2026-12-23)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a29f71-ed9e-7063-a6db-4e40c704e9b1, max-turns 500, Done — 2026-12-22T21:02:01Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session d5b79096-8f94-47d5-8993-88d99b4366d5, max-turns 120, artifacts verdict.json — 2026-12-22T21:04:15Z

## Review

- Round 1: Blocked — open M1, M2, M3

## Notes

The work is specified in task.md and comes from dogfooding the published Architecture template with the Ganda factory baseline.

## Goal (implementer restatement)

- Tests/Directory.Build.props disables TWA0004 because Purpose regions were not yet adopted in test files.
- Finish the test migration so this broad exception no longer hides omissions.
- Identify maintained tests and runfiles affected by the broad exception and add useful Purpose regions following the shipped guidance.
- Keep generated tests under their existing treatment and preserve justified Jaribu conventions such as underscored test names.
- Remove or tightly narrow the blanket TWA0004 exception. Confirm targeted test lanes, dev build, and audit with the stricter scope.
- Avoid duplicating reusable test rationale across every file, and leave unrelated test exemption cleanup to its owning task.

## Results

The tests tree no longer silences TWA0004. Fifty-five maintained files that had no Purpose region now say what that file proves, in the same shape as the files that already had one. Generated output stays on its existing treatment: EF scaffold migrations keep `generated_code` and the migrations TWA0004 severity, and the checked-in generated domain-model test already had a Purpose region. CA1707 stays, so Jaribu underscore names still build. Co-located runfiles under `source/` already had Purpose regions and were not covered by the tests-tree NoWarn. The suppression baseline no longer counts TWA0004 on `tests/Directory.Build.props`.

### How to validate

Smoke: `./bin/dev build`, then `./bin/dev test --no-build` on the edited test files that declare `RegisterTests`, then `./bin/dev test --no-build --project foundation-domain-tests` for `entity-tests.cs`, then `ganda repo audit --fix`.

Expect: the build reports 0 errors and 0 warnings, every listed class passes, `foundation-domain-tests` passes, and the audit reports 0 failed.

- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s) in 213.3s
- `./bin/dev test --no-build` on the 42 edited test files that declare `RegisterTests` — PASS 116 passed, 0 failed in 970.5s. None of these files is a standalone runfile (no `#if !JARIBU_MULTI` guard); each ran as its test project filtered to the classes that file declares. CI runs the projects.
- `tests/analyzers/timewarp-architecture-analyzers-tests/contract-nullability-validator-analyzer-tests.cs` — passed (`Should_Flag_Contradictions`)
- `tests/analyzers/timewarp-architecture-analyzers-tests/partial-class-declaration-analyzer-tests.cs` — passed (`Should_Trigger_PartialClassDeclaration`)
- `tests/analyzers/timewarp-architecture-sourcegenerator-tests/fast-endpoint-source-generator-more-tests.cs` — passed (route conflicts, OpenAPI, shape and verb)
- `tests/container-apps/web/web-domain-tests/profile-id-tests.cs` — passed (Mint, From, Json)
- `tests/container-apps/web/web-domain-tests/profile-tests.cs` — passed (Create, Rename, SetLanguage, SetRegion, SetTheme, NotificationsLifecycle)
- `tests/container-apps/web/web-infrastructure-tests/feedback-postgres-persistence-tests.cs` — passed (`Round_Trip`)
- `tests/container-apps/web/web-server-integration-tests/features/analytics/track-event/track-event-endpoint-tests.cs` — passed (`Returns_`)
- `tests/container-apps/web/web-server-integration-tests/features/analytics/track-event/track-event-handler-tests.cs` — passed (`Handle_Returns`, `Handle_Emits`)
- `tests/container-apps/web/web-server-integration-tests/features/analytics/track-event/track-event-validator-tests.cs` — passed (`Validate_Should`)
- `tests/container-apps/web/web-server-integration-tests/features/hello/hello-handler-tests.cs` — passed (`Handle_Returns`)
- `tests/container-apps/web/web-server-integration-tests/features/hello/hello-validator-tests.cs` — passed (`Validate_Should`)
- `tests/container-apps/web/web-server-integration-tests/features/test/convention-tests/web-test-server-application-tests.cs` — passed (`Should`)
- `tests/foundation/foundation-application-tests/domain-invariants-guard-tests.cs` — passed (EnsureValid_Single, EnsureValid_Many, Discovery)
- `tests/foundation/foundation-domain-tests/entity-version-tests.cs` — passed (`Next`)
- `tests/foundation/foundation-infrastructure-tests/date-time-service-tests.cs` — passed (`NextUtcNow_Returns`)
- `tests/libraries/timewarp-identity-tests/ceremonies/agent-key-proof-tests.cs` — passed (`Verify`)
- `tests/libraries/timewarp-identity-tests/ceremonies/agent-public-key-tests.cs` — passed (`TryParse`)
- `tests/libraries/timewarp-identity-tests/ceremonies/in-memory-agent-key-challenge-store-tests.cs` — passed (Issue_And_TryConsume, Expiry, CapEviction)
- `tests/libraries/timewarp-identity-tests/ceremonies/in-memory-webauthn-challenge-store-tests.cs` — passed (Issue_And_TryConsume, Expiry, CapEviction, Pending_Principal_Id)
- `tests/libraries/timewarp-identity-tests/ceremonies/passkey-provider-names-tests.cs` — passed (`Resolve`)
- `tests/libraries/timewarp-identity-tests/ceremonies/webauthn-authentication-tests.cs` — passed (Verify, BuildOptionsJson)
- `tests/libraries/timewarp-identity-tests/ceremonies/webauthn-challenge-reader-tests.cs` — passed (`TryReadChallenge`)
- `tests/libraries/timewarp-identity-tests/ceremonies/webauthn-registration-tests.cs` — passed (Verify, BuildOptionsJson)
- `tests/libraries/timewarp-identity-tests/credential-id-tests.cs` — passed (Mint, From, Json, Parse, TypeConversion, Compare)
- `tests/libraries/timewarp-identity-tests/credential-nickname-tests.cs` — passed (Create_And_Rename, RegisteredWith_, Fingerprint_)
- `tests/libraries/timewarp-identity-tests/credential-tests.cs` — passed (Create, ReparentTo, Restore, Revoke)
- `tests/libraries/timewarp-identity-tests/entra-account-handle-tests.cs` — passed (Encode, TryDecode)
- `tests/libraries/timewarp-identity-tests/entra-account-store-tests.cs` — passed (RestoreRoundTrip, UniqueHandle)
- `tests/libraries/timewarp-identity-tests/entra-issuer-material-tests.cs` — passed (`FromTenantId`)
- `tests/libraries/timewarp-identity-tests/principal-id-tests.cs` — passed (Mint, From, Json, Parse, TypeConversion, Compare)
- `tests/libraries/timewarp-identity-tests/principal-tests.cs` — passed (Create, SetDisplayName, Promote, RecordCredentialAttached, QuarantineLifecycle, MergeInto)
- `tests/libraries/timewarp-identity-tests/tokens/in-memory-agent-token-store-tests.cs` — passed (Issue_And_Validate, Expiry, CapEviction)
- `tests/tools/agent-identity-cli-tests/key-store-tests.cs` — passed (`Sidecar_RoundTrip`)
- `tests/tools/agent-identity-cli-tests/signed-data-vectors.cs` — passed (`BuildSignedData_And_Sign`)
- `tests/tools/agent-identity-cli-tests/whoami-wire-tests.cs` — passed (`WhoAmI_Wire_Shape`)
- `tests/tools/dev-cli-tests/aspire-run-tests.cs` — passed (six classes)
- `tests/tools/dev-cli-tests/entra-setup-tests.cs` — passed (twelve classes)
- `tests/tools/dev-cli-tests/entra-tenant-tests.cs` — passed (eleven classes)
- `tests/tools/dev-cli-tests/jaribu-aggregator-summary-gate-tests.cs` — passed (Decide_Given_, TryParseMtpSummary_Given_)
- `tests/tools/dev-cli-tests/template-nupkg-tests.cs` — passed (two classes)
- `tests/tools/dev-cli-tests/template-smoke-content-assets-tests.cs` — passed (`TryResolve_Given_`)
- `tests/tools/dev-cli-tests/template-smoke-package-cache-tests.cs` — passed (four classes)
- `./bin/dev test --no-build --project foundation-domain-tests` — PASS in 4.1s. This covers `tests/foundation/foundation-domain-tests/entity-tests.cs`. That file cannot be a `dev test <file>` argument: class `Equality` is a substring of `Equality_Operators` in the same project, so the file filter is refused before any class runs.
- Helper files edited with a Purpose region declare no `RegisterTests` class, so they are not a test run: the three `global-usings.cs` files, `roslyn-test-verifier.cs`, `generator-test-harness.cs`, `test-analyzer-config-options-provider.cs`, `api-test-server-application.cs`, `web-test-server-application.cs`, `test-server-application.cs`, `i-web-api-test-service.cs`, `web-application-host.cs`, and `serialization/person.cs`. `./bin/dev build` compiles them.
- `ganda repo audit --fix` — pass: 46 passed, 0 failed, 0 warnings. `--fix` changed nothing further.

## Checklist additions

None.

## Refactor proposal

Rename `Equality` in `entity-tests.cs` so its full name is not a prefix of `Equality_Operators`. Until then `./bin/dev test` cannot take that file.

## Spec corrections

None.
