# Round 2 — general
**Date:** 2026-12-03
**Scope reviewed:** fix commit `a03e65c8c` (the delta since round 1). The whole branch against base `4758a6f0c` was re-checked only to confirm that no type went from internal to public.

## Summary

The fix pass reverses the round 1 widening. Against base `4758a6f0c`, every visibility edit under `source/` and `tests/` is now `public` → `internal`. There are 133 of them, which matches the "Neither" count in Notes, and no edit goes the other way. The StateAccess generator, its test, `base-handler.cs`, `design-system/`, `FilterBar.razor`, and `LoginPage.razor` all match the base again. The CA1055 `[SuppressMessage]` is gone. The CA1515 sections in `.editorconfig` dropped from 176 to 96, and the suppression baseline matches. Each section now names a consumer or the member that exposes the type, and files with the same reason share a brace-glob section. No new blank runs were added; the only two-line blank run in `.editorconfig` is at line 293, which predates this task. I spot-checked ten of the named consumers against the source, and all were accurate except one.

That exception is the `IWebServerApiService` section. Its comment names a consumer that is an InternalsVisibleTo friend, and then says a non-friend assembly would report CS0122. That contradicts itself. The real non-friend consumer is not named.

## Prior findings

- **M1 (bug): fixed.** `git diff 4758a6f0c HEAD -- source tests` has no removed `internal` line and no added `public` line. The generator emits `internal abstract partial class BaseHandler<TAction>` again.
- **M2 (suggestion): fixed**, except for the one section below, which is filed as new finding M4.
- **M3 (nit): fixed.** The CA1515 block has single blank lines between sections.

## Issues

### Issue 1 — Severity: nit
- File: .editorconfig:609-613
- Description: The `IWebServerApiService` opt-out gives the wrong reason. It says the interface stays public because `web-spa-integration-tests` `ScriptedProfileApi` implements it, "An assembly that is not a friend reports CS0122". But `web-spa-integration-tests` is a friend (`web-spa.csproj:120`), so that consumer would compile with an internal interface. The non-friend consumer that actually needs it public is web-server: `HostedIdentitySessionAuthenticationStateProvider` in `source/container-apps/web/platform/identity-host/hosted-identity-session-authentication-state-provider-server.cs:47` takes an `IWebServerApiService` constructor parameter. The task's rule asks each opt-out to name its consumer and mechanism, and this one names the wrong consumer.
- Suggestion: Name web-server's `HostedIdentitySessionAuthenticationStateProvider` constructor as the consumer that needs the type public. Keep the test as a second consumer if wanted, without the CS0122 claim.
- Status: open
