# Make isitagentready detect MPP payment discovery on arch.timewarp.work

## Description

575-007 added MPP discovery: `GET /openapi.json` carries `x-payment-info` on the payable
operations (`source/container-apps/web/platform/payment/open-api-mpp-payment-info-server.cs`).
On 2026-12-14 the live site ran current master (608, 609 and 611 included) with a real
Base Sepolia `PayTo` and MPP on. The isitagentready scan
(`POST https://isitagentready.com/api/scan`, `{"url":"https://arch.timewarp.work"}`) reported:

- level 5, Agent-Native
- `checks.commerce.mpp`: `neutral`, "MPP payment discovery not detected (not a commerce site)".
  Its only evidence line: `GET /openapi.json` → 200, "/openapi.json found but no operations
  with x-payment-info".

The document does carry it. `/api/tip` GET and POST and `/api/demo/metered-capability` GET
each have `x-payment-info` in the multi-offer form, and each declares a `402` response:

```json
{"offers": [{"intent": "charge", "method": "evm", "amount": "100000",
  "currency": "0x036CbD53842c5426634e7929541eC2318f3dCF7e", "description": "…"},
  {"intent": "charge", "method": "lightning", "amount": "100", …}]}
```

The scanner's own guide, https://isitagentready.com/.well-known/agent-skills/mpp/SKILL.md,
says: "Each `x-payment-info` must declare `intent` (charge or session), `method` (tempo,
stripe, lightning, card), and `amount`". It also suggests an optional top-level
`x-service-info` with categories, and cites `draft-payment-discovery-00`. Our shape follows
`draft-payment-discovery-01` (https://paymentauth.org/draft-payment-discovery-01.txt), which
added the `offers` array and says clients MUST accept both the multi-offer form and the
single-offer flat form.

Likely causes, most likely first:

1. The scanner reads only the flat draft-00 form (`intent`, `method` and `amount` directly on
   `x-payment-info`) and does not look inside `offers`.
2. Its `method` list (`tempo`, `stripe`, `lightning`, `card`) has no `evm`, so an
   `evm`-only operation (`/api/demo/metered-capability`) never counts.
3. Size: the document is 445 KB (74 paths) and the first `x-payment-info` starts about 125 KB
   in. A capped read would miss it.

## Requirements

- A walk cannot re-scan: the scanner needs a public URL, and the live host serves the master
  checkout, not the claim worktree. So fix causes 1 and 2 together in code (3 only if cheap,
  for example ordering the payable operations first), and leave the live re-scan to the
  operator step below.
- Fix it in the template so every generated app with payments on passes, not only this host.
  Any shape we emit must stay valid under draft-01 (the flat single-offer form is allowed by
  both drafts). Keep `x-payment-info` generated from the payment options (575-007), never
  hand-written.
- An operation that offers more than one method must not lose methods for spec-following
  clients. If the flat form is needed, decide how a multi-method operation is described, and
  record the decision and the reason in the generator's Design region.
- Add top-level `x-service-info` if the scanner or the draft uses it, generated from options.
- A test pins the emitted shape.
- Results ends with an operator step: after merge, rebuild the live `web-server` resource,
  run the scan, and expect `checks.commerce.mpp.status` = `pass`. The launcher session runs
  that step and records the full scan (level and every check's status) in 575's Notes.

## Checklist

- [ ] Template fix, generated from options, valid under draft-01
- [ ] Multi-method decision recorded in the Design region
- [ ] Test pins the emitted shape
- [ ] Operator re-scan step written in Results

## Depends on

- 611

## Notes

- 2026-12-14 scan, other checks: 18 pass. Fail by decision (2026-12-11): `oauthDiscovery`,
  `oauthProtectedResource`, `authMd`. Neutral as "not a commerce site": `x402`, `mpp`, `ap2`.
  The x402 check probes only `/`, `/api/v1`, `/api` and the Bazaar API, never `/api/tip`.
- Lightning is configured on the live host (receive-only NWC, 100 sats), but the Alby Hub has
  no inbound channel, so `make_invoice` fails with `LiquidityRequestFailed` and the 402
  leaves `lightning` out. Steven declined to buy a channel (2026-12-14). Discovery still lists
  the `lightning` offer.
- Live host: Aspire `dev run` from the master checkout on the WSL host. After a code change
  lands, the `web-server` resource needs a rebuild there before a re-scan reflects it.

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-14)
