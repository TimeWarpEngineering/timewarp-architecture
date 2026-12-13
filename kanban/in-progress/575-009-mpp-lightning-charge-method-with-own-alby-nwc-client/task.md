# MPP Lightning charge method with own Alby NWC client

## Description

Add `lightning` as the second MPP payment method, beside the `evm` method from 575-007,
on the same paid routes. The server makes a BOLT11 invoice per request through its own
NWC (Nostr Wallet Connect, NIP-47) client to Alby Hub, puts it in the MPP challenge, and
accepts the retry when the client shows the invoice's preimage. The preimage check is
local (`sha256(preimage) == paymentHash`), so settling does not wait on the wallet.

The NWC client is a .NET port of timewarp-software's receive-only `worker/nwc.js`
(`make_invoice`, `lookup_invoice`). Task 309 reuses it for Lightning over x402 instead of
writing a second one.

## Propagation

likely

## Parent

575

## Depends on

- 575-007

## Decisions (Steven, 2026-12-13)

- **Wallet: Alby Hub over NWC**, the same wallet the timewarp-software tip jar uses.
- **Own NWC client** in this task, not waiting on 309.
- **Intent: `charge` only.** Lightning `session` is out (its MPP SDK is "coming soon").
- **No spending key in the app.** The NWC connection string holds a client secret that
  signs Nostr requests. Create the Alby Hub connection with only `make_invoice` and
  `lookup_invoice` permissions (no `pay_invoice`, zero budget). That secret is
  configuration from user secrets or the deployment's secret store, never committed and
  never logged.

## Spec facts this task relies on

From `https://paymentauth.org/draft-lightning-charge-00.txt` and
`https://mpp.dev/payment-methods/lightning.md` (read 2026-12-13). The implementer
re-reads the draft for exact names before coding.

- **Challenge `request`:** `amount` (satoshis, decimal string), `currency` (`"sat"` in
  the draft; mpp.dev shows `"BTC"`, so follow the draft and note it in Results), optional
  `description`, and `methodDetails` with `invoice` (BOLT11, required) plus optional
  `paymentHash` and `network`.
- **Credential `payload`:** `preimage`, 64 lowercase hex characters, plus the echoed
  `challenge`.
- **Verify:** `sha256(preimage) == paymentHash` of the stored challenge's invoice. No
  external call. Consume-once: the check and the record are atomic.
- **Receipt:** `method`, `challengeId`, `reference` (payment hash), `status`, `timestamp`.

## Requirements

1. **NWC client** (NIP-47, receive-only) in `TimeWarp.402` or a sibling package under
   `source/libraries/`, the implementer's call, recorded in Results:
   - Parse `nostr+walletconnect://<walletPubkey>?relay=…&secret=…`; reject a malformed
     string as misconfigured.
   - `make_invoice` and `lookup_invoice` over request kind 23194 / response kind 23195,
     one relay at a time with a timeout, as `nwc.js` does.
   - NIP-44 v2 encryption, falling back to NIP-04 on `UNSUPPORTED_ENCRYPTION` (Alby Hub
     supports both); read the wallet's info event (kind 13194) to choose.
   - BIP-340 Schnorr signing and secp256k1 ECDH from a maintained, trim-safe .NET
     library (for example `NBitcoin.Secp256k1`); no hand-rolled curve math.
   - Never log the connection string or the secret.
2. **`lightning` MPP method** on 575-007's scheme: challenge build (make an invoice per
   challenge, keep the payment hash bound to the challenge id), preimage verify,
   consume-once, receipt.
3. **Host:** each gated route adds a `lightning` challenge when its options carry an NWC
   connection and a sats price. No NWC connection means "Lightning off", not
   misconfigured. If `make_invoice` fails at challenge time, the route still returns the
   other challenges (x402 and `evm`), as the software tip jar does.
4. **Discovery:** `x-payment-info` gains a `lightning` offer on payable operations when it
   is on, from the same options.
5. **Invariants unchanged:** free never `402`; disabled paid routes `503`; x402-only and
   `evm` clients see no change.

## Checklist

- [ ] Re-read `draft-lightning-charge-00`; record any field that differs from this card
- [ ] NWC client: URL parse, request/response events, NIP-44 v2 + NIP-04 fallback, relay timeout
- [ ] `lightning` method: per-challenge invoice, preimage verify, consume-once, receipt
- [ ] Host options: NWC connection + sats price; Lightning off when absent; invoice failure keeps other challenges
- [ ] `x-payment-info` `lightning` offer
- [ ] Docs: `llms.txt`, `auth.md`, `host-discovery` skill + digest; operator note on the
      receive-only Alby Hub connection (permissions, where the secret lives)
- [ ] Tests: unit (URL parse, NIP-44 and NIP-04 round trip against known vectors, event
      signing against a BIP-340 vector, wrong / reused / malformed preimage), integration
      with a fake NWC wallet (challenge carries a BOLT11, correct preimage → 200 +
      `Payment-Receipt`, wallet down → 402 still offers x402 and `evm`); no live relay in CI
- [ ] Gates: `./bin/dev build`, targeted `./bin/dev test`, `./bin/dev template-smoke`, `ganda repo audit`

## Notes

- Reference implementation: timewarp-software `worker/nwc.js`, `worker/lightning.js`,
  `worker/lightning-constants.js`, and `tests/worker/tip.test.js`. That worker verifies
  x402 Lightning with `lookup_invoice`; MPP verifies by preimage, so `lookup_invoice` is
  here for 309's x402 path and for diagnostics.
- MPP reference SDK for Lightning is `@buildonspark/lightning-mpp-sdk` (TypeScript); no
  .NET SDK exists.

## Session

- Created: Steven decisions on wallet and NWC ownership (2026-12-13)
