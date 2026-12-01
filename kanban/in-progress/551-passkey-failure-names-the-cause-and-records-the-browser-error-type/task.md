# Passkey failure names the cause and records the browser error type

## Goal (implementer restatement)

Goal: Stop showing raw browser `JSException` text (including WebAuthn spec URLs and trailing `undefined`) when a WebAuthn passkey ceremony fails in the browser, and instead return a typed failure carrying the browser error name (`DOMException.name`), map it to plain-language guidance with the right message-bar intent, and record the error name on the action's trace span and in one structured warning log.

Acceptance criteria:
- `web-authn.ts` catches failures in both `CreateCredential` and `GetCredential` and returns a typed result object (credential JSON on success, or failure with `name` and `message` and no `stack`), without changing server WebAuthn options (`hints`, `allowCredentials`, `userVerification`, or round trips).
- `WebAuthnJsModule` and `PasskeyCeremonyClient` propagate `PasskeyCeremonyFailure` as a typed `OneOf` branch to every caller (`SignInWithPasskey`, `CreateAccountWithPasskey`, `UseExistingAccountForMicrosoft365`, `AddPasskey`, `AddExistingPasskey`).
- All browser-failure callers share one mapping from browser error name + ceremony kind to notification:
  - `NotAllowedError` on sign-in/assertion: Warning intent explaining no passkey was offered or the prompt was dismissed, and telling the user to try the device/password manager or check the phone's passkey provider.
  - `NotAllowedError` on create/add: Warning intent explaining the prompt was dismissed or the device could not save a passkey.
  - `InvalidStateError` on create/add: Warning intent explaining this device already has a passkey for this account.
  - `SecurityError`: Error intent explaining this address is not set up for passkeys (RP ID mismatch).
  - `AbortError`: No notification bar published; ceremony marked failed.
  - Any other error name: Error intent with the generic title and the sanitized error name only — never raw browser message text, spec URLs, or `undefined`.
- Every browser failure tags the active action `Activity` span with the error name (and ceremony kind) and emits one warning log containing only the error name and ceremony kind (no challenge, credential ID, user handle, or raw message).
- Automated tests verify every error name across the ceremonies (notification shape, intent, absence of raw browser text/`undefined`, span attribute, single warning log), and a Playwright test using a Chrome DevTools virtual authenticator with no credentials proves `/Login` displays the plain-language "no passkey on this device" warning bar (with a screenshot saved under `evidence/`).
- `./bin/dev build` succeeds with 0 warnings and 0 errors, targeted tests pass, and `ganda repo audit` passes.

## Description

When the browser refuses a passkey request, the site shows the browser's raw text and keeps no
record of what kind of error it was. On 2026-12-01 a phone sign-in on `/Login` showed:

> The browser could not complete the passkey ceremony  The operation either timed out or was
> not allowed. See: https://www.w3.org/TR/webauthn-2/#sctn-privacy-considerations-client. undefined

The real cause was on the phone: its browser asked the wrong passkey provider, which had no
passkey for the site. Nothing on the page or in telemetry said so. It took a second site to find.

What the code does today, under `source/container-apps/web/projects/web-spa/`:

- `source/features/web-authn.ts` calls `navigator.credentials.get` / `create` with no
  `try`/`catch`. The rejection reaches .NET as a `JSException`.
- `features/identity/sign-in-state/sign-in-state.sign-in-with-passkey.cs` `CeremonyFailure`
  puts `jsException.Message` in the notification body. Blazor builds that message as
  `error.message + "\n" + error.stack`, and a `DOMException` has no stack on that browser, so
  the text ends in `undefined`.
- Only `JSException` is caught and `error.name` is never read. `NotAllowedError`,
  `SecurityError`, `InvalidStateError`, and `AbortError` all show the same bar.
- The sign-in action's trace span ends `Ok` with no attribute for the failure.

## Requirements

- The TypeScript ceremony functions return a typed result to .NET instead of throwing: either
  the credential JSON, or a failure carrying `name` and `message` from the `DOMException`. No
  stack. Sign-in, account creation, and add-passkey (Settings) all go through it, so the three
  cannot differ. Every caller of `WebAuthnJsModule` handles the failure case.
- The notification is chosen from the error name, in plain words, with no raw browser text, no
  spec URL, and no `undefined`:
  - `NotAllowedError` on sign-in: this device or browser offered no passkey for this site, or
    the prompt was dismissed. Say what to try: use the device or password manager that holds the
    passkey, or check that the phone's passkey provider is the one that holds it.
  - `NotAllowedError` on create or add: the prompt was dismissed or the device could not save a
    passkey.
  - `InvalidStateError` on create or add: this device already has a passkey for this account.
  - `SecurityError`: this address is not set up for passkeys (the RP id does not match).
  - `AbortError`: no error bar; the request was cancelled.
  - Anything else: the generic title, with the error name shown.
- Cancelling the prompt is a normal action. Use a warning or info intent for `NotAllowedError`,
  not the error intent.
- Record the failure where an operator can find it: set the error name as an attribute on the
  action's activity span (`SignInWithPasskey`, `CreateAccountWithPasskey`, add-passkey), and log
  one warning with the name and the ceremony kind. Do not log the challenge, a credential id, or
  a user handle.
- Keep the options the server sends unchanged. This task does not change `hints`,
  `allowCredentials`, `userVerification`, or the round trips before the browser call.
- Out of scope: a sign-in route for a device with no passkey, and the narrow-screen shell.

## Checklist

- [x] `web-authn.ts` returns a typed result for get and create
- [x] `WebAuthnJsModule` and `PasskeyCeremonyClient` carry the failure to the state actions
- [x] Sign-in, create-account, and add-passkey map each error name to its notification
- [x] No notification contains raw browser text or `undefined`
- [x] Error name on the activity span and in one warning log
- [x] Tests: each error name on each ceremony gives the expected notification and span attribute
- [x] A Playwright test with a virtual authenticator that holds no credential shows the
      "no passkey on this device" message on `/Login`, if the existing Playwright setup supports
      a virtual authenticator; otherwise say so in `## Results`
- [x] `dev build` is 0 warnings and 0 errors

## Session

- Created: 1b3df116-dfdf-4057-8b87-e407247d6cd9 (2026-12-01)
- Implemented: f2ebcc8c-15df-4aad-a435-4ed2b1674aa4 (2026-12-01) — typed WebAuthn ceremony results, plain-language failure mapping, span attribute + single warning log, unit/integration/Playwright tests, and `/Login` evidence screenshot via in-proc host (did not run Aspire AppHost).
- Implement oracle: implemented by implementer-antigravity (antigravity, vendor google, model gemini-4-neon-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-01T13:53:15Z
- Review oracle: reviewer-claude (claude, model claude-opus-5-5), session id not exposed in print mode, turn cap 200, round 1, effort 3, roster general — disposition clean (0 findings) — 2026-12-01
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 518083a3-54e1-45a4-bc7c-6d6bc87e3967, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-01T13:55:33Z

## Results

### Summary

- `source/container-apps/web/projects/web-spa/source/features/web-authn.ts`: `CreateCredential` and `GetCredential` now catch rejections and return a typed `WebAuthnCeremonyResult` (`{ ok, credentialJson, name, message }`, no `stack`) instead of throwing into Blazor's `JSException` wrapper. Server options (`hints`, `allowCredentials`, `userVerification`) and round trips are unchanged.
- `source/container-apps/web/projects/web-spa/services/passkey-ceremony-failure.cs`, `web-authn-js-module.cs`, and `passkey-ceremony-client.cs`: propagate `PasskeyCeremonyFailure` as a `OneOf` branch from JS interop to every caller, normalizing missing/blank/literal `"undefined"` error names to `UnknownError`.
- `source/container-apps/web/projects/web-spa/features/identity/passkey-ceremony-failure-reporting.cs`: centralizes plain-language notification mapping (`NotAllowedError` -> `Warning` with device/provider guidance on sign-in or save-dismissed copy on create/add; `InvalidStateError` on create/add -> `Warning`; `SecurityError` -> `Error`; `AbortError` -> no bar; other names -> `Error` with generic title + sanitized error name only), tags `Activity.Current` with `webauthn.error.name` and `webauthn.ceremony`, and logs one warning with ceremony kind and error name (no challenge, credential id, user handle, or raw browser message).
- Updated all passkey ceremony state handlers (`SignInWithPasskey`, `CreateAccountWithPasskey`, `UseExistingAccountForMicrosoft365`, `AddPasskey`, `AddExistingPasskey`) to use `PasskeyCeremonyFailureReporting.ReportAsync`, and updated `CreateAccountFromMicrosoft365` to avoid leaking raw `JSException` text.
- Evidence: [evidence/login.png](evidence/login.png) and [evidence/readme.md](evidence/readme.md) captured via the Playwright virtual-authenticator test against the in-proc `HostGraphFactory` web host (without starting Aspire AppHost).

### Gates

- `./bin/dev build` — passed (0 warnings, 0 errors, client-name scan passed, 69.5s)
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/identity/passkey-web-authn-js-module-tests.cs` — passed (7/7 succeeded, 0 failed)
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/identity/passkey-ceremony-failure-tests.cs` — passed (5/5 succeeded, 0 failed; covers all error names across all 5 passkey actions, span attributes, and single warning logs)
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/identity/sign-in-state-tests.cs` — passed (16/16 succeeded, 0 failed)
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/passkey-session-interactive-server-playwright-tests.cs` — passed (3/3 succeeded, 0 failed; includes virtual authenticator with no credential on `/Login`)
- `ganda repo audit` — pass (43 passed, 0 failed, 1 warning: pre-existing `vscode-window-icon`)

### Review disposition

- Rounds: 1. Roster: general (effort 3, by-diff budget; reviewer-claude, claude-opus-5-5).
- Final counts: bug 0, suggestion 0, nit 0. All statuses: 0 open, 0 fixed, 0 wontfix.
- Disposition: **clean**. No issues raised. The implementer restatement matches the task (no misread).
- Evidence viewed: `evidence/login.png`.
- Paths: [review/review-framework.md](review/review-framework.md),
  [review/round-1/general.md](review/round-1/general.md),
  [review/round-1/merged.md](review/round-1/merged.md),
  [review/disposition.md](review/disposition.md).

### How to validate

- **Smoke:** Run `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/identity/passkey-ceremony-failure-tests.cs` and `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/passkey-session-interactive-server-playwright-tests.cs`, or click "Sign in with a passkey" on `/Login` in a browser with no passkey for this site and dismiss/fail the browser prompt.
- **Expect:** All automated tests pass (5/5 failure-mapping + span/log tests and 3/3 Playwright tests). On `/Login`, a yellow `Warning` message bar appears titled "No passkey on this device" with plain-language guidance to use the device/password manager holding the passkey or check the phone's passkey provider, with no WebAuthn spec URL and no trailing `undefined`. The `SignInWithPasskey` action `Activity` span carries `webauthn.error.name = NotAllowedError` and `webauthn.ceremony = sign-in`, and one warning log records `Passkey sign-in ceremony failed in browser with NotAllowedError.` without logging challenge, credential ID, or user handle.

## Review

- Round 1: Done

## Notes

Asked for by Steven 2026-12-01: "file this and launch in sep herdr tab", quoting "the site still
prints the raw browser text ending in undefined and never records the error type".

Done task 112 recorded the same phone failure on 2026-07-21 as an unresolved client-side issue.
The phone cause is fixed on the phone; this task is only about what the site shows and records.

Do not run this worktree's Aspire AppHost: worktree AppHosts share user secrets with the main
checkout. Use the page-test host or a Playwright test file. If the evidence gate needs a running
app, stop and say so in `## Session`.

## Resume note

2026-12-01

```text
Launch with: ganda task work 551 --profile implementer-antigravity --model gemini-4-neon-high --review-profile reviewer-claude. Steven asked for agy Neon high and Opus 5.5 on 2026-12-01. The default pick is implementer-cursor, and cursor-agent is not logged in (task 550 first walk failed on it).
```
