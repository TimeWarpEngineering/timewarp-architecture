# Round 1 — general
**Date:** 2026-12-03
**Scope reviewed:** branch vs `master`: `.editorconfig`, `.timewarp/suppression-baseline.json`, `web-server.csproj`, 27 `*-server.cs` / web-server project files flipped to `internal`, and the task record.

## Summary

The change removes web-server's project-wide `NoWarn CA1515`, makes 29 types internal, and keeps
25 public with one `.editorconfig` path section each, every section naming its caller. The diff
matches the goal restatement and the task. Risk is low. Nothing was raised.

## What was checked

- **Goal vs task.** The restatement matches the task's What and Rules. No misread.
- **Public set is complete.** A search for public type declarations in web-server's compile set
  (`features/**/*-server.cs`, `platform/**/*-server.cs`, and the project directory) finds exactly
  the 25 files with an `.editorconfig` section: 23 `*-server.cs` files, `program.cs`, and
  `configuration/site-metadata.cs`. No public type is left without a section.
- **Kept-public callers are real code.** Spot-checked 14 of 25 in test sources (not comments):
  `SiteMetadata` (`brand-documents-tests.cs:146`), `IdentitySessionCookieChallenge`
  (`protected-page-deep-link-fixture.cs:221`), `TipDiscoveryAlias` (`submit-tip-tests.cs:277`),
  `AbuseRateLimitingModule` (`abuse-rate-limiting-tests.cs:87`), `EntraLinkDefaults`,
  `HttpRequestHostAccessor`, `ChallengeEntraEndpoint`, `SignOutAntiforgeryTokenEndpoint`
  (`nameof`), `EntraSchemeRegistrationLogHostedService` (`typeof`), `DevelopmentEmailSender`,
  `MailOptions`, `LocalReturnUrl`. Each claim holds.
- **Internal types have no outside code caller.** Searched tests and other projects for all 29
  names. Every hit is a comment, a JSON key, a same-named type in another host or an analyzer
  test fixture, or the case below.
  - `open-api-bearer-security-tests.cs:127` reads `AgentTokenDefaults` by reflection:
    `Assembly.GetType("TimeWarp.Architecture.Configuration.AgentTokenDefaults")` then
    `GetField("Scheme")`. `Assembly.GetType(string)` returns non-public types, and `Scheme` is a
    `public const` field, so the lookup still works on the internal type. That is not a defect.
    The notes' "Neither" paragraph lists comments and JSON keys as non-uses but not this string
    lookup.
- **InternalsVisibleTo.** `web-server.csproj` already has `InternalsVisibleTo
  web-server-integration-tests`. The branch adds none. Types that assembly uses stayed public,
  as the task rule requires, so the friend assembly is not what keeps them compiling.
- **Framework mechanisms on internal types.** `MapHub<ChatHub>`, `UseMiddleware<T>`,
  `AddScheme<…, THandler>`, DI registrations, and the direct `MailModule.ConfigureServices` /
  `SiteSettingsSeedRegistration.ConfigureServices` calls in `program.cs` all accept internal
  types. The record says FastEndpoints discovered internal endpoints (77 registered on the tip
  runfile host).
- **Baseline.** `.editorconfig` CA1515 4 → 29 (4 existing + 25 new). The `web-server.csproj`
  entry is dropped with the `NoWarn`. Consistent.
- **Section form.** Matches the sibling api/yarp sections: a one-line reason naming the caller,
  one file per section. The task asked for a group path section where several types share one
  mechanism. Here each type has its own caller, so per-file sections are the narrowest form.
- **Template.** Sections for flag-gated files (`postgres-db-module-server.cs`, Entra files) match
  nothing in a variant that drops the file, so they are harmless. `dev template-smoke` (default
  variant) passed with warnings as errors, which also shows the path sections match in the
  generated app.
- **Recorded gates.** `## Results` / `### How to validate` record `dev build` exit 0 (0
  warnings), both co-located runfiles passing, `template-smoke` SUCCEEDED, and `ganda repo audit`
  exit 0. The web-server integration tests were compiled, not run locally. CI runs them. The only
  runtime path in them that touches a now-internal type is the reflection lookup above, which
  still resolves.

## Issues

None.
