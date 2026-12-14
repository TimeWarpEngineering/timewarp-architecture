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

- [x] Steven supplies the Sepolia `PayTo` and the receive-only NWC string
- [x] Serving checkout on current master; user secrets set
- [x] `dev run` restarted; ingress healthy
- [x] Manual checks: `/openapi.json`, dual challenges, free routes (Lightning left out; see Results)
- [x] isitagentready scan recorded in 575 Notes
- [ ] 575 final-scan item ticked (left open: x402 and AP2 are neutral; see Results)

## Notes

- Development `PayTo` stays the burn address in the repo; the real address is a per-machine
  secret.

## Results

Operator run, 2026-12-14, on the Aspire `dev run` from the master checkout (current master
through 612, PR #817).

- User secrets on the web server (never committed): `TipOptions:PayTo` and
  `MeteredCapabilityOptions:PayTo` = Steven's Base Sepolia address; the receive-only NWC string
  (Alby Hub on the QNAP, `make_invoice` + `lookup_invoice` only) at
  `TipOptions:MppSettings:LightningSettings:NwcConnection`;
  `TipOptions:MppSettings:LightningSettings:PriceSats` = 100; `Mpp:ChallengeSecret` = 48 random
  bytes, base64.
- The first start failed: `PriceSats must be at least 1 when NwcConnection is set` (default 0).
  The card did not list a sats price; it does now.
- `GET /openapi.json` → 200. After 612: `x-service-info.categories` = `["developer-tools"]`,
  payable paths first, `/api/demo/metered-capability` in the single-offer shorthand (`evm`),
  `/api/tip` GET and POST as `offers` [`evm`, `lightning`].
- `GET /api/tip` → 402 with `PAYMENT-REQUIRED` (x402, `payTo` = the Sepolia address) and
  `WWW-Authenticate: Payment` for `evm` only. Lightning is left out: the Hub answers
  `make_invoice` with `LiquidityRequestFailed: Failed to request inbound liquidity`, because it
  has no inbound channel. Steven declined to buy one (an LSP channel quoted 18,507 sats for
  1,000,000 sats of receiving capacity). Nothing in code changes when a channel exists.
- Free routes `/`, `/llms.txt`, `/.well-known/api-catalog`, `/.well-known/mcp.json` → 200.
- Scan (`POST https://isitagentready.com/api/scan`): level 5 Agent-Native,
  `checks.commerce.mpp` = pass, "MPP payment discovery detected (1 payable operation(s))". It
  counts only the shorthand operation; it does not read `offers` (612). Full results in 575's
  Notes.

## Session

- Created: from 575-007 follow-ups (2026-12-13)
