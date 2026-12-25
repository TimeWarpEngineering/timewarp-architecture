# RR-tests-08 by grok-4.7 (reviewer-grok)

I'll judge only RR-tests-08 against the review standard, the finding, and the cited code. Reading those sources first.

The finding claims duplicated sign-in helpers, SPA service setup, and fakes. I'll check those copies against the shared helper and the counts in master.

RR-tests-08 Uphold

The four `MintIdentitySessionCookie` methods are real copies at the cited lines (`principals-authorization-fixture.cs:123`, `roles-authorization-tests.cs:242`, `set-role-permissions-lockout-tests.cs:178`, `admin-feedback-authorization-fixture.cs:152`). Each starts a passkey registration, builds the attestation, posts `CompletePasskeyRegistration`, and reads the identity-session `Set-Cookie`. `roles-authorization-tests.cs:281` adds `RoleIds.ShouldContain(RoleIds.MemberRoleId)`. The shared method is `CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync` at `credential-ceremony-helpers.cs:75`, already used by the credential, settings, profile-avatar, and agent-link suites. It returns the principal from the registration body and does not call `GetCurrentSession`. Callers can keep that session read, and the Member check, beside the shared call. `roles-authorization-tests.cs` Design still cites a ~15-line duplication. Each copy is about 40 lines and includes the attestation layout the helper's Design says must not diverge.

`AddWebSpaGeneratedMediator()` is called from 30 files under `web-spa-integration-tests` (the other two hits are the extension and `web-spa/program.cs`). Class counts match: `AnonymousAuthenticationStateProvider` and `FixedAuthenticationStateProvider` in 9 files each, `SignedInAuthenticationStateProvider` and `NoopJsRuntime` in 7 each, `StubCurrentPrincipalAccessor` in 9 (eight under `source/container-apps/web/features`, one in `web-infrastructure-tests`). The stubs have already drifted: most take `PrincipalId?`, and `feedback-postgres-persistence-tests.cs:348` takes a non-null `PrincipalId`. The seven `NoopJsRuntime` bodies that were read return `default`. The signed-in providers that were read mint a new `sub` claim.

`WebAuthn.addVirtualAuthenticator` appears in 13 files under `web-spa-playwright-tests`, with the same options: `ctap2`, `internal`, resident key, user verification, and `automaticPresenceSimulation`.

Trigger is produced: these copies are in the tree, so a passkey-step or fake-constructor change is edited in each copy. Impact holds for a default generated app. `tests/` and `source/` are template content, and the unconditional excludes in `.template.config/template.json` do not drop these files. The web-off modifier excludes `tests/container-apps/web/**` only. The remedy matches the code: point the four fixtures at the existing helper, and add one SPA service builder plus one Playwright virtual-authenticator helper so the repeated registrations and the identical CDP block have one definition.

ORACLE_RESULT: Done

Status: complete
