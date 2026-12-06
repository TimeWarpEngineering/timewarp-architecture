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

## Checklist

- [ ] `PasskeyAudience` on `SiteSettings`; `AllowNewPasskeyAccounts` removed; migration
- [ ] Server enforcement: new account, add passkey, passkey sign-in
- [ ] Save refused for `AdministratorsOnly` without Microsoft 365
- [ ] Prompt and required gate skip non-administrators under `AdministratorsOnly`
- [ ] Authentication page, login page, Settings page, sign-in-methods contract
- [ ] Setup checklist item updated
- [ ] Tests for each value on each of the three server paths, including role lost and regained
- [ ] `auth.md`
- [ ] `dev build`, `dev template-smoke`, `ganda repo audit`; version and pins

## Notes

- Source: Steven 2026-12-02, "If we only supported passkeys for just the admin to get the site
  going, would there be anything wrong with that?"
- The first-account rule is unchanged: the first person to create an account is Administrator.
- Task 555 builds on this: it makes passkey always available and removes `SignInOptions:Methods`.

## Session

- Created: e88c2717-b6a6-4937-98b3-0bb332150619 (2026-12-02)
