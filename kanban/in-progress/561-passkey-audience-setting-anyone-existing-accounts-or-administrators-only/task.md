# Passkey audience setting: anyone, existing accounts, or administrators only

## Description

A passkey sign-in never touches Microsoft 365. It skips whatever Entra enforces: conditional
access, Entra's own multi-factor rules, and the immediate refusal of a disabled account. For a
staff site that signs in through Microsoft 365, that is acceptable for one administrator, who
needs a way in when Microsoft 365 sign-in is broken (an expired client secret, a bad redirect
URI). It is a hole when every staff member can hold a passkey.

Task 553 added `AllowNewPasskeyAccounts`, which stops a stranger creating an account. It does not
stop a signed-in person adding a passkey to their own account. This task replaces that on/off
setting with one setting of three values, and enforces the third.

## Requirements

### The setting

- `SiteSettings` gets `PasskeyAudience` with three values:
  - `Anyone`: anyone may create an account with a passkey. This is the default.
  - `ExistingAccounts`: nobody creates an account with a passkey. A signed-in person may add one,
    and existing passkeys sign in. This is what `AllowNewPasskeyAccounts` false means today.
  - `AdministratorsOnly`: only an administrator may add a passkey or sign in with one.
- `AllowNewPasskeyAccounts` is removed from the domain, the contracts, the SPA state and the page.
  It is merged and not released, so no released app reads it. A migration replaces the column and
  maps true to `Anyone` and false to `ExistingAccounts`.
- It is not a configuration key.
- "Administrator" is whatever the existing administration pages already require. Use that check;
  do not add a second definition.

### Enforcement, on the server

- New account by passkey (start and complete registration, `ForCurrentAccount` false): allowed
  only under `Anyone`. Otherwise 403 with the problem task 553 added.
- Add a passkey to the signed-in account (`ForCurrentAccount` true, and add-existing-passkey):
  under `AdministratorsOnly`, refused with 403 for a non-administrator.
- Passkey sign-in: under `AdministratorsOnly`, refused for a non-administrator. The problem text
  tells the person to sign in with Microsoft 365. The check runs after the passkey is verified, so
  the answer does not reveal whether an account exists to someone who cannot prove a passkey.
- A stored passkey is never deleted or revoked by this setting. A person who loses the
  Administrator role keeps the passkey and is refused at sign-in. If they regain the role it works
  again.
- Saving `AdministratorsOnly` is refused unless Microsoft 365 sign-in is offered. Without it,
  everyone who is not an administrator has no way to sign in.

### Passkey prompt

- `PasskeyPromptMode` has two values, `Soft` and `Required`, and no "off".
- Under `AdministratorsOnly`, neither the soft banner nor the required gate applies to a
  non-administrator. `Required` would otherwise block them from the app until they add a passkey
  they are not allowed to add.
- Both still apply to an administrator.

### Pages

- `/Admin/Authentication`: the "Allow new passkey accounts" checkbox becomes one choice of three,
  each a plain sentence. `AdministratorsOnly` is disabled, with the reason shown, while Microsoft
  365 sign-in is not offered.
- Login page (`SignInChoices`):
  - `Anyone`: as today.
  - `ExistingAccounts`: passkey sign-in, no account creation. As task 553 left it.
  - `AdministratorsOnly`: no passkey button. A small "Administrator sign-in" link starts passkey
    sign-in.
- Settings page: "Add passkey" is not offered to a non-administrator under `AdministratorsOnly`.
  Their existing passkeys are still listed and can be renamed or removed.
- `GET api/identity/sign-in-methods` returns the audience in place of the on/off flag.
- The setup checklist from task 554: the passkey item is open while the audience is `Anyone`. Its
  sentence and its link are updated for the three-way choice.

### Reference

- `web-spa/wwwroot/auth.md` describes the three values, what a passkey skips compared with
  Microsoft 365, and why `AdministratorsOnly` keeps a way in for the administrator.
- Purpose and Design regions on the files this changes.

## Goal (implementer restatement)

Replace the on/off `AllowNewPasskeyAccounts` site setting with one three-value setting,
`PasskeyAudience` (`Anyone` default, `ExistingAccounts`, `AdministratorsOnly`), and enforce it on
the server. The old flag disappears from the domain, contracts, SPA state and pages; a migration
swaps the column, mapping true to `Anyone` and false to `ExistingAccounts`.

"Administrator" means the principal holds `admin.access` (the Admin nav audience lock that every
admin page sits behind), checked through `IPermissionEvaluator` on the identity-session scheme, so
bootstrap administrators and role changes are honoured without a second definition.

Acceptance:

- New-account passkey registration (start with `ForCurrentAccount` false, and complete) works only
  under `Anyone`; otherwise 403 Registration closed.
- Adding a passkey to the signed-in account (start with `ForCurrentAccount` true, `AddPasskey`,
  start and complete add-existing) is 403 for a non-administrator under `AdministratorsOnly`.
- Passkey sign-in under `AdministratorsOnly` is 403 for a non-administrator, after the assertion
  is verified, with a problem that says to sign in with Microsoft 365. Stored passkeys are never
  touched; losing the role refuses sign-in, regaining it restores it.
- Saving `AdministratorsOnly` is refused unless Microsoft 365 is listed and offered in that save.
- The soft prompt and the Required gate do not apply to a non-administrator under
  `AdministratorsOnly` (server flag `CanAddPasskey` on GetCredentials drives prompt, gate and the
  Settings add buttons). They still apply to administrators.
- `/Admin/Authentication` shows a three-way choice with plain sentences; `AdministratorsOnly` is
  disabled with a reason while Microsoft 365 is not offered. Login shows: `Anyone` as today,
  `ExistingAccounts` with no create-account, `AdministratorsOnly` with no passkey button and a
  small "Administrator sign-in" link. Settings hides add-passkey for non-admins under
  `AdministratorsOnly`, still listing, renaming and removing existing passkeys.
- `GET api/identity/sign-in-methods` returns `PasskeyAudience`.
- The setup checklist passkey row is open while the audience is `Anyone`, with updated sentence
  and link.
- Tests cover each value on each of the three server paths, including role lost and regained.
- `auth.md`, Purpose/Design regions updated. `dev build` passes; version and pins bumped.

## Checklist

- [x] `PasskeyAudience` on `SiteSettings`; `AllowNewPasskeyAccounts` removed; migration
- [x] Server enforcement: new account, add passkey, passkey sign-in
- [x] Save refused for `AdministratorsOnly` without Microsoft 365
- [x] Prompt and required gate skip non-administrators under `AdministratorsOnly`
- [x] Authentication page, login page, Settings page, sign-in-methods contract
- [x] Setup checklist item updated
- [x] Tests for each value on each of the three server paths, including role lost and regained
- [x] `auth.md`
- [x] `dev build`, `dev template-smoke`; version and pins (`ganda repo audit` is the host audit step)

## Results

`AllowNewPasskeyAccounts` is replaced by one site setting, `PasskeyAudience` (`Anyone` default, `ExistingAccounts`, `AdministratorsOnly`), enforced on the server. New-account passkey registration (start and complete) is allowed only under `Anyone` and otherwise returns task 553's 403 Registration closed. Under `AdministratorsOnly`, a non-administrator gets 403 on every add-passkey path (`ForCurrentAccount` start, `AddPasskey`, both add-existing endpoints) and on passkey sign-in, where the 403 says to sign in with Microsoft 365 and is returned only after the assertion verifies. Administrator means the principal holds `admin.access` (the Admin nav audience lock), checked through `IPermissionEvaluator`, so bootstrap administrators and role changes count and a stored passkey is never touched: losing the role refuses sign-in, regaining it restores it. Saving `AdministratorsOnly` is a 400 unless Microsoft 365 is listed and offered by the same save (`PasskeyAudienceRules.CanSave`, which the page also uses to disable that choice with a reason). `GetCredentials` gains a server-owned `CanAddPasskey` flag that drives the Settings add buttons, the soft prompt and the Required gate, so neither prompt applies to a non-administrator under `AdministratorsOnly`. `GET api/identity/sign-in-methods` returns `passkeyAudience`; the login card shows Create account only under `Anyone` and, under `AdministratorsOnly`, swaps the passkey button for a small "Administrator sign-in" link. `/Admin/Authentication` has a three-way choice in plain sentences, the setup checklist row stays open while the audience is `Anyone` and points at the new choice, and `auth.md` explains the three values, what a passkey skips, and why `AdministratorsOnly` keeps the administrator's way in. The migration `ReplaceAllowNewPasskeyAccountsWithPasskeyAudience` maps true to `Anyone` and false to `ExistingAccounts`.

### How to validate

Smoke: start the app, create the first passkey account (administrator), open `/Admin/Authentication`, choose "Nobody can create an account with a passkey…" and save, then open `/Login` in a private window. With Microsoft 365 configured and offered, choose "Only administrators…" and save, sign in as a second (Member) account through Microsoft 365, and open `/Settings`.

Expect: the Administrators-only choice is disabled with its reason until Microsoft 365 sign-in is offered; `/Login` under ExistingAccounts shows passkey sign-in with no Create account; under AdministratorsOnly it shows no passkey button and a small "Administrator sign-in" link; the Member's Settings lists their passkeys with Rename and Revoke but no Create or Add existing buttons and no add-passkey banner; the Member's passkey sign-in returns 403 "Sign in with Microsoft 365"; the administrator still signs in with a passkey.

Gates:

- `./bin/dev build`: PASS, 0 warnings, 0 errors.
- `./bin/dev test` on the changed files (one call; the Settings render test failed on the first run because the anonymous render skipped the credentials fetch, fixed by rendering signed in and rerun alone):
  - `source/container-apps/web/features/identity/credential-last-used-tests.cs`: passed
  - `source/container-apps/web/features/identity/get-sign-in-methods/get-sign-in-methods-tests.cs`: passed
  - `source/container-apps/web/features/identity/site-settings-seeder-tests.cs`: passed
  - `source/container-apps/web/features/settings/get-site-settings/get-site-settings-tests.cs`: passed
  - `source/container-apps/web/features/settings/mark-authentication-setup-intended/mark-authentication-setup-intended-tests.cs`: passed
  - `source/container-apps/web/features/settings/update-site-settings/update-site-settings-tests.cs`: passed
  - `tests/container-apps/web/web-infrastructure-tests/ef-site-settings-store-tests.cs`: passed
  - `tests/container-apps/web/web-infrastructure-tests/identity-model-mapping-tests.cs`: passed
  - `tests/container-apps/web/web-infrastructure-tests/passkey-audience-migration-tests.cs`: passed (real Postgres via Testcontainers)
  - `tests/container-apps/web/web-server-integration-tests/features/identity/passkey-audience-tests.cs`: passed (8 methods)
  - `tests/container-apps/web/web-spa-integration-tests/features/application/catalog-agent-relay-tests.cs`: passed
  - `tests/container-apps/web/web-spa-integration-tests/features/application/settings-page-passkey-buttons-render-tests.cs`: passed on rerun
  - `tests/container-apps/web/web-spa-integration-tests/features/identity/passkey-soft-prompt-tests.cs`: passed
  - `tests/container-apps/web/web-spa-integration-tests/features/identity/sign-in-choices-render-tests.cs`: passed
  - `tests/container-apps/web/web-spa-integration-tests/features/identity/sign-in-state-tests.cs`: passed
  - `tests/container-apps/web/web-contracts-tests/features/identity/get-credentials-response-should.cs`: passed
  - `tests/libraries/timewarp-identity-tests/in-memory-site-settings-store-tests.cs`: passed
  - `tests/libraries/timewarp-identity-tests/passkey-audience-rules-tests.cs`: passed
- `./bin/dev check-version`: PASS, source 2.0.0-beta.36 is ahead of NuGet 2.0.0-beta.34, no bump needed.
- `./bin/dev template-smoke` (default variant): SUCCEEDED.
- `./bin/dev deps check`: not run, no package reference changed.
- CI fix pass (PR #767 `ci (integration)` red): `AuthenticationDraft_Should.Renders_The_Setup_Checklist_When_Items_Are_Present` still expected the old `setup-allow-new-passkey-accounts` anchor and sentence. The test now uses `setup-passkey-audience` and the checklist's current sentence.
  - `./bin/dev build`: PASS, 0 warnings, 0 errors.
  - `./bin/dev test --project web-spa-integration-tests --filter-class AuthenticationDraft` (`tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs` is not a standalone runfile): passed, 9 of 9.

Evidence (isolated AppHost, CDP virtual authenticator; see [evidence/readme.md](evidence/readme.md)):

- [evidence/authentication-page.png](evidence/authentication-page.png)
- [evidence/settings-page.png](evidence/settings-page.png)
- [evidence/settings-page-non-administrator.png](evidence/settings-page-non-administrator.png)
- [evidence/login-page.png](evidence/login-page.png)
- [evidence/sign-in-choices.png](evidence/sign-in-choices.png)
- [evidence/login-page-administrators-only.png](evidence/login-page-administrators-only.png)
- [evidence/time-warp-page.png](evidence/time-warp-page.png)
- [evidence/add-passkey-prompt.png](evidence/add-passkey-prompt.png): the banner needs a Microsoft 365-linked account, which this environment cannot create; this shot shows the Member page under AdministratorsOnly with no banner, and the hide rule is covered by `PasskeySoftPrompt` tests.

### Review

Round 1, effort 3, roster general. Counts: bug 0, suggestion 0, nit 0 (open 0, fixed 0, wontfix 0).

Round 2, effort 3, roster general. The CI fix retargets the authentication draft checklist test at `setup-passkey-audience` and the three-way sentence. Counts: bug 0, suggestion 0, nit 0 (open 0, fixed 0, wontfix 0). Disposition: clean. No wontfix and no escalation.

- `review/review-framework.md`
- `review/round-1/general.md`
- `review/round-1/merged.md`
- `review/round-2/general.md`
- `review/round-2/merged.md`
- `review/disposition.md`

## Review

- Round 1: Done
- Round 2: Done
## Notes

- Source: Steven 2026-12-02, "If we only supported passkeys for just the admin to get the site
  going, would there be anything wrong with that?"
- The first-account rule is unchanged: the first person to create an account is Administrator.
- Task 555 builds on this: it makes passkey always available and removes `SignInOptions:Methods`.

## Session

- Created: e88c2717-b6a6-4937-98b3-0bb332150619 (2026-12-02)
- Implement oracle (2026-12-06): implemented in the claim worktree. Screenshots from an isolated AppHost (`aspire start --isolated`), stopped afterwards; the shared master AppHost and its secrets were not touched.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 802a65cf-17a4-4991-90a5-b43194e40c02, max-turns 500, Done — 2026-12-06T02:57:42Z
- Review oracle: grok, ganda task-work, effort 3, roster general, round 1, clean (2026-12-06)
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session bacac8d2-0ef7-45ba-8596-dc3faeea3ee9, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-06T03:04:37Z
- Installed ganda changed during this walk: was 12288 bytes c2bf2d96582eaf5cb088f88a6d2d8a899b7348ffaa3daab7bacc561869041c75; now 12288 bytes 8f82d8a5d11b399f0b1c07c04806b27b8867f8463f468b1b75844fb711ebc507
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 7857d087-0318-44b7-8134-d970dbee089f, max-turns 500, Done — 2026-12-06T08:35:01Z
- Review oracle: grok, ganda task-work, effort 3, roster general, round 2, clean (2026-12-06)
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 641c7cba-8fa6-4661-96c1-bd46183242b2, max-turns 200, artifacts review/round-2/general.md, review/round-2/merged.md, review/disposition.md — 2026-12-06
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 641c7cba-8fa6-4661-96c1-bd46183242b2, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-06T08:37:59Z

## Learnings

The restatement's acceptance line says "version and pins bumped." The task does not ask for a version bump. Results record `./bin/dev check-version`: source `2.0.0-beta.36` is already ahead of the published package, so no bump. The setting, the migration, and the enforcement follow the task.

## Parked

2026-12-06 at merge: PR #767 CI is red; refusing merge. check 'ci (integration)' (run 47601561421) concluded failure.

No failing command output.
