# Passkey failure names the cause and records the browser error type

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

- [ ] `web-authn.ts` returns a typed result for get and create
- [ ] `WebAuthnJsModule` and `PasskeyCeremonyClient` carry the failure to the state actions
- [ ] Sign-in, create-account, and add-passkey map each error name to its notification
- [ ] No notification contains raw browser text or `undefined`
- [ ] Error name on the activity span and in one warning log
- [ ] Tests: each error name on each ceremony gives the expected notification and span attribute
- [ ] A Playwright test with a virtual authenticator that holds no credential shows the
      "no passkey on this device" message on `/Login`, if the existing Playwright setup supports
      a virtual authenticator; otherwise say so in `## Results`
- [ ] `dev build` is 0 warnings and 0 errors

## Session

- Created: 1b3df116-dfdf-4057-8b87-e407247d6cd9 (2026-12-01)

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
