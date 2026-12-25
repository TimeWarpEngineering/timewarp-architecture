# RR-dev-cli-10 by grok-4.7 (reviewer-grok)

I'll judge only RR-dev-cli-10 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

RR-dev-cli-10 Uphold

The claim holds on master. A generated app keeps the literal `TimeWarp Architecture Dev`, and `dev entra setup` with no `--name` in one tenant reuses that registration.

Trigger (produced). `EntraSetup.DefaultDisplayName` is `TimeWarp Architecture Dev` (`tools/dev-cli/services/entra/entra-setup.cs:20`). `DefaultAppDisplayName` appends ` ({tenantDomain})` when the domain is known (`entra-app-lookup.cs:14-21`). With no `--name`, `AppLookupNames` returns that suffixed name and then the bare constant (`entra-app-lookup.cs:24-37`). `FindOrCreateAppAsync` lists with `--display-name` set to the bare constant (`entra-setup-app-step.cs:17-29`), then exact-matches the preferred name and the bare name (`entra-setup-app-step.cs:59-77`, `entra-az-json.cs:78`). Current Azure CLI `list_applications` filters with `startswith(displayName,…)`, so the suffixed registration is in that list. `ResolveExistingApp` reuses one match (`entra-app-lookup.cs:40-65`, `entra-setup-app-step.cs:86-94`). `.template.config/template.json:16` sets `sourceName` to `TimeWarp.Architecture`. `appNameKebab` replaces `timewarp-architecture` only after the six `onlyIf` prefixes (`template.json:234-247`). The spaced constant matches neither token. Private `Crunchitfs/crunchit` and `timewarp-dev-tools-app` both still have `DefaultDisplayName = "TimeWarp Architecture Dev"` at `tools/dev-cli/services/entra/entra-setup.cs:20`.

Impact. The second app's first setup has no local client secret, so `TryDecideMintClientSecret` mints (`entra-client-secrets.cs:40-43`) and `credential reset --append` adds that secret on the shared app (`entra-setup-secrets-step.cs:77-88`). `MergeRedirectUrisAsync` unions redirect URIs onto that app (`entra-setup-app-step.cs:126-171`). Deleting the registration, or editing its display name or credentials, changes the object both apps stored as `Authentication:Entra:ClientId`. The name shown for sign-in is `TimeWarp Architecture Dev` plus the tenant domain. Task 223 requirement 5 keeps the bare name so this product's older registration is reused. `entra-setup-app-step.cs:6` says idempotent by display name, which covers a second run of one app. The finding's evidence gap matches that Design text.

Checked and left standing. `--name` replaces the lookup with that one string (`entra-app-lookup.cs:26-28`). Another tenant is another directory, and the suffix differs. The two default redirect URIs are the same localhost values (`entra-redirect-uris.cs:18`), so the union writes when `--public-origin` or an extra redirect URI differs. A customer's public origin is that case.

Remedy. A default built from `TimeWarp.Architecture` follows the name `sourceName` already substitutes. The generated app's lookup has to drop `TimeWarp Architecture Dev`, or the second app still binds the first registration through the legacy name. This repository keeps that legacy name so its existing registration still matches. A smoke check that fails when a generated `tools/` tree contains `TimeWarp Architecture` with a space matches the `onlyIf` limit.

ORACLE_RESULT: Done

Status: complete
