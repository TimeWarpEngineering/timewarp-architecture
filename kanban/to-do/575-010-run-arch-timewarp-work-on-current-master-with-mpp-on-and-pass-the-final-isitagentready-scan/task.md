# Run arch.timewarp.work on current master with MPP on and pass the final isitagentready scan

## Description

575-007 (PR #811) and 575-009 add MPP payments, but `checks.commerce.mpp` can only pass
on a live site that serves them. On 2026-12-13 `https://arch.timewarp.work` was still
running a build from before 575-007:

- `GET /openapi.json` → `404`
- `GET /api/tip` → `402` with `PAYMENT-REQUIRED` only, no `WWW-Authenticate: Payment`

The site is the Aspire `dev run` on the WSL host behind the timewarp.work ingress chain
(`kanban/done/112-…/runbook-public-path.md`; YARP ingress `localhost:63620`). It runs the
Development environment, whose `appsettings.Development.json` turns tip and metered
payments on with `PayTo` = `0x000000000000000000000000000000000000dEaD` (a burn address)
and MPP on through `https://sepolia.base.org`.

This is operator work on that machine, not a `ganda task work` walk: the walk's claim
worktree is not the checkout that serves the site, and restarting `dev run` takes the
site down for a moment.

## Parent

575

## Depends on

- 575-009

## Blocker

Needs two things from Steven: a Base Sepolia receive address for `PayTo`, and an Alby Hub
NWC connection string created with only `make_invoice` and `lookup_invoice` permissions
(575-009's operator note).

## Requirements

1. Update the checkout that serves the site to current `origin/master`.
2. Set, as user secrets on that machine (never in a committed file):
   - `TipOptions:PayTo` and `MeteredCapabilityOptions:PayTo` → Steven's Base Sepolia address
   - the 575-009 NWC connection key for tip (and metered if offered) → the receive-only string
   - `Mpp:ChallengeSecret` → a fresh 32-byte random value (optional for one instance; set
     it now so 608's startup check does not surprise this host later)
3. Restart `dev run`; confirm the ingress is up per the runbook.
4. Verify by hand:
   - `GET /openapi.json` → `200`, and `x-payment-info` offers on `/api/tip` and
     `/api/demo/metered-capability` only (`evm` and `lightning`)
   - `GET /api/tip` → `402` carrying `PAYMENT-REQUIRED` and `WWW-Authenticate: Payment`
     challenges for `evm` and `lightning`
   - free routes (`/`, `/llms.txt`, `/.well-known/*`) still `200`
5. Run the scan: `POST https://isitagentready.com/api/scan` for `https://arch.timewarp.work`.
   Record the level and every check's status in 575's Notes. Expected: `checks.commerce.mpp`
   passes; OAuth and Auth.md checks stay failing by decision (575-005 declined,
   2026-12-11).
6. If every 575 child is finished and the scan matches, tick 575's last checklist item.

## Checklist

- [ ] Steven supplies the Sepolia `PayTo` and the receive-only NWC string
- [ ] Serving checkout on current master; user secrets set
- [ ] `dev run` restarted; ingress healthy
- [ ] Manual checks: `/openapi.json`, dual challenges, free routes
- [ ] isitagentready scan recorded in 575 Notes
- [ ] 575 final-scan item ticked

## Notes

- Development `PayTo` stays the burn address in the repo; the real address is a per-machine
  secret.

## Session

- Created: from 575-007 follow-ups (2026-12-13)
