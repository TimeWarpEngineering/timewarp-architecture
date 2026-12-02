# Round 2 — merged findings
**Date:** 2026-12-02
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 2 | 0 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/features/settings/site-settings-entity-type-configuration-infrastructure.cs:61
- Description: (round 1) `AllowNewPasskeyAccounts` with `.HasDefaultValue(true)` and no sentinel stored an inserted `false` as `true`.
- Source: general
- Disposition notes: Fixed in 34850e4d9: `.HasSentinel(true)` added, Design region records why, model test asserts default and sentinel, Postgres store test inserts `false` and reads back `false`. No migration change (`has-pending-model-changes` clean, recorded in `## Results`).

### M2 — Severity: nit — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/identity/components/SignInChoices.razor:6
- Description: (round 1) Stray run of spaces in the Design comment.
- Source: general
- Disposition notes: Fixed in 34850e4d9.

### M3 — Severity: nit — Status: fixed
- File: kanban/in-progress/553-site-setting-to-allow-or-refuse-new-passkey-accounts/evidence/readme.md:4
- Description: (round 1) Duplicate screenshots and duplicate evidence list in `## Results`.
- Source: general
- Disposition notes: Fixed in 34850e4d9: `login.png` and `admin-authentication.png` and their readme lines removed; `## Results` lists each remaining shot once.

No new findings on the fix delta.

## Duplicates / conflicts

- None. Single reviewer.

## Evidence

Each screenshot was opened and judged as a product page. None of them changed in the fix pass
(the only razor edit is a comment).

- `evidence/authentication-page.png` (`/Admin/Authentication`, administrator): scrolled past the
  page heading, with Admin → Authentication highlighted in the navigation, so the page is
  identified by its navigation title. Content is the Microsoft 365 tenant policy and Passkey
  prompt, then a divider and the new "Passkey accounts" section with its own heading, a plain
  description ("Visitors can create an account with a passkey only while this is on. Signing in
  with an existing passkey, and adding a passkey to an account that is already signed in, stay
  available.") and the checked "Allow new passkey accounts" checkbox. Save and Cancel are the
  shared form actions below. Placement meets the "own section, not inside Microsoft 365"
  requirement. The "Member" header chip for an administrator predates this task.
- `evidence/sign-in-choices.png` (`/Login`, anonymous): crop of the sign-in choices: primary
  "Sign in with a passkey", then "Don't have an account? Create account". Correct open state.
- `evidence/login-page.png` (`/Login`, anonymous): full card titled "Sign in" under the brand
  logo, same two actions, centred and uncluttered. Title matches content. Open state only; the
  closed state is covered by the render test.

## Verification notes

- No gate and no targeted command was run. Re-verification read the fix commit, the test-factory
  isolation (`CreateStore` mints a fresh database per test), and the recorded `## Results` /
  `### How to validate` entries for the fix pass (build, two targeted test files,
  `has-pending-model-changes`).
- Goal restatement vs task: the fix pass extended the Acceptance paragraph with the M1–M3
  outcomes. That reflects the review, not a misread of the task. No misread recorded.
