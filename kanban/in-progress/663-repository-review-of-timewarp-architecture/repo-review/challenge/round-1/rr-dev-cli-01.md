# RR-dev-cli-01 by grok-4.7 (reviewer-grok)

I'll judge only RR-dev-cli-01 against the review standard, the finding text, and the cited code. Reading those sources first.

The finding claims a partial `dev entra setup` can pair a new client id with the old secret and never repair it. I'll read the write order and the next-run decision in the master tree.

RR-dev-cli-01 Uphold

The write order and the next-run decision match the claim on master. `WriteUserSecretsAsync` writes `Authentication:Entra:TenantId`, then `ClientId`, then the optional tenant name and domain, and only then `ClientSecret` when a secret was minted (`tools/dev-cli/services/entra-setup-secrets-step.cs:138-157`). Each key is its own `dotnet user-secrets set` (`entra-cli.cs:74-77`), and the loop returns on the first failed set (`entra-setup-secrets-step.cs:164-171`). The mint runs earlier, in `MaybeMintSecretAsync`: `az ad app credential reset --append --query password` keeps the password only in `MintedSecret` and does not print it (`entra-setup-secrets-step.cs:77-118`, runner at `entra-setup-runner.cs:56-64`).

`TryDecideMintClientSecret` mints when no secret is stored or when the stored client id or tenant id differs from the target, and otherwise leaves `mint` false (`entra-client-secrets.cs:40-56`). After a stop once the new client id is stored and before the secret is, both ids match and the old secret is still present, so a later plain run does not mint. That run still finishes the remaining non-secret writes, prints `(unchanged)` (`entra-client-secrets.cs:103-108`), and then the green "sign-in is offered" lines (`entra-setup-runner.cs:61-66`, `88-90`, `122-123`). Nothing in that output mentions `--new-secret`. Passing `--new-secret` forces a mint even when the ids match (`entra-client-secrets.cs:28-31`).

The trigger is produced. A changed app registration is the path the Design region and `ChangedApp_Should_Mint` describe, and a cancel or a failed `user-secrets set` between those awaits is a crash partway through the writes. `CaptureAsync` passes the run's cancellation token (`entra-cli.cs:129-133`). Web.Server treats a set `ClientId` as wired and sends `ClientSecret` on the authorization-code exchange (`entra-authentication-registration-server.cs:58-61`). The validator does not check the secret, so the server boots and offers Microsoft 365 with the wrong secret.

A tenant-id-only change does not fail sign-in: `reset --append` leaves the previous password valid on the same app. That is not this claim. The claim is a new client id. Finding or creating the app in another tenant, or recreating it, yields a different app id (`entra-setup-app-step.cs:86-113`), and the old secret is not a credential of that app. No later read repairs a matching id paired with a stale secret.

Writing the secret first and the client id last matches the decision. Until the new client id is stored, the next run still sees a changed app and mints again. The secret is already in user secrets before that id changes, so a crash in between is retried instead of frozen.

ORACLE_RESULT: Done

Status: complete
