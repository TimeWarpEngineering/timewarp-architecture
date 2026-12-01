# Round 1 — merged findings
**Date:** 2026-12-01
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

None. The general reviewer found the change meets every requirement and the goal restatement
(see `general.md`).

## Evidence

Viewed both screenshots as product pages:

- `evidence/authentication-page.png` (1280px, signed in as Member). The page title is
  "Authentication", with the Home / Authentication breadcrumb and the "Microsoft 365 sign-in
  policy" section, which matches the Admin → Authentication nav item. Under "Accepted tenant
  list", the contoso.com input sits beside "Look up" and the Tenant id input sits beside "Add
  tenant id". Each input fills the row and each button is its natural width. Below them is the
  tenant row (`a16bcaef-…` with "Remove" right-aligned on the same line, no bullet, aligned with
  the inputs), then the help paragraph. Each block has an even gap, and the field sits in the
  form's normal rhythm above "Passkey prompt". The copy is unchanged.
- `evidence/authentication-page-narrow.png` (390px). The entry rows stack (the input above its
  button) and the tenant id wraps above Remove. The help text wraps and nothing overflows
  sideways. Remove's subtle-button padding makes it look slightly indented from the left edge.
  That is the button's own padding, so it is not a finding. The app bar clips "Ask Akili" at
  this width. That is outside this diff and was already there.

## Process observations (not findings against this diff)

- The task Notes say "Do not run the Aspire AppHost in the worker." The evidence recapture
  started this worktree's AppHost (`aspire run --isolated`, ingress 18443/18080) because the
  host evidence gate needs a live `playwright-cli` shot. `--isolated` avoids the shared
  user-secrets hazard. Still, the task Note and the evidence gate conflict. The operator should
  check that the isolated AppHost was stopped.

## Duplicates / conflicts

- None (single reviewer).
