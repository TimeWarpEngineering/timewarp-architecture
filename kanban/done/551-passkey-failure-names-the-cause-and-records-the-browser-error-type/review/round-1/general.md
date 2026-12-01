# Round 1 — general
**Date:** 2026-12-01
**Scope reviewed:** branch vs master merge-base (all 19 files), task.md Goal / Requirements / Results, evidence/login.png

## Summary

The change replaces the throwing `navigator.credentials.create/get` calls in `web-authn.ts` with a
typed `{ ok, credentialJson, name, message }` result (no stack), carries a `PasskeyCeremonyFailure`
OneOf branch through `WebAuthnJsModule` and `PasskeyCeremonyClient` to all five passkey actions,
and funnels every browser failure through one `PasskeyCeremonyFailureReporting.ReportAsync` that
picks the notification from the error name, tags `Activity.Current`, and logs one warning with only
the ceremony kind and error name. Server options and round trips are unchanged. Risk is low; the
mapping, tagging, and logging live in one place and every caller uses it.

## Checks against the task

- **TS typed result, no stack, options unchanged:** `toCeremonyFailure` reads only `name` and
  `message`; `applyHybridPreference`, `challenge` / `user.id` decoding, and the Start/Complete
  round trips are unchanged. A null credential maps to `NotAllowedError`; a missing
  `PublicKeyCredential` maps to `NotSupportedError` (shown as the generic bar with the name).
- **Every caller handles the failure:** `SignInWithPasskey`, `CreateAccountWithPasskey`,
  `UseExistingAccountForMicrosoft365` (via `PasskeyCeremonyClient`), `AddPasskey`, and
  `AddExistingPasskey` (direct `WebAuthnJsModule`) all branch on the failure and call
  `ReportAsync`. The removed `SignInState.CeremonyFailure(JSException)` helper has no remaining
  references. `CreateAccountFromMicrosoft365` is not a WebAuthn ceremony (browser fetch only); its
  `JSException` branch now shows fixed copy instead of `jsException.Message`, which removes the
  last raw-text path in identity.
- **Mapping:** matches the requirements: `NotAllowedError` → Warning on assertion ceremonies
  ("No passkey on this device" with the device / password manager / phone provider guidance) and
  on create ceremonies ("Passkey was not saved"); `InvalidStateError` on create → Warning
  "already has a passkey"; `SecurityError` → Error; `AbortError` → no bar, `CeremonyFailed` still
  set; anything else → Error with the generic title and `Browser error: <name>.` only. Names are
  normalized (blank or literal `undefined` → `UnknownError`), so `undefined` cannot reach the bar.
  `AddExistingPasskey` is an assertion (`get`), so it correctly takes the sign-in copy.
- **Telemetry:** `webauthn.error.name` and `webauthn.ceremony` set on `Activity.Current` (the
  TimeWarp.State `TelemetryBehavior` span); one `LogWarning` with structured `CeremonyKind` and
  `BrowserErrorName`; the browser `Message` is never logged or rendered.
- **Tests:** `passkey-ceremony-failure-tests.cs` drives the real handlers with TimeWarp.State +
  `TelemetryBehavior` for six error names × five actions and asserts intent, title, body, no raw
  text / spec URL / `undefined`, the span tags, exactly one warning, and that sentinel challenge /
  credential id / user handle strings do not appear in the log. `passkey-web-authn-js-module-tests.cs`
  covers typed failure, `undefined` normalization, and the `JSException` path. The Playwright test
  uses the existing CDP virtual authenticator with no credential and asserts the bar text and
  `intent="warning"` on `/Login`.
- **Recorded gates:** `## Results` records `dev build` 0/0, the four targeted test files passing
  (7/7, 5/5, 16/16, 3/3), and `ganda repo audit` passing. `### How to validate` covers the change.
  The Playwright file runs nightly in CI, so the recorded local pass is the per-PR proof; it is
  present.

## Evidence

- `evidence/login.png` (viewed): `/Login`, anonymous. Brand logo, then a yellow warning bar titled
  **No passkey on this device** with the plain-language body (device or password manager, or the
  phone's passkey provider), copy and Dismiss buttons, above the unchanged Sign in card. No spec
  URL, no raw browser text, no `undefined`. Title and copy match the page and the failure; the
  bar sits in the shell message region above the card, where other outcomes appear.

## Issues

None.

Observations that are not findings:

- `SecurityErrorBody` says "the relying party ID does not match". That follows the task's own
  wording ("the RP id does not match"), so it is not a defect.
- `PasskeyCeremonyFailure.Create("JSException", …)` shows "Browser error: JSException." when the
  module import itself fails. That is the generic-name branch the task asks for.
- No `glossary.md` term was in question.
