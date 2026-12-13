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

## Goal (implementer restatement)

Paid routes that already offer x402 and the MPP `evm` method also offer MPP `lightning`
(`charge` intent). On each 402 the server asks its own Alby Hub, over a receive-only NWC
(NIP-47) client written here, for a fresh BOLT11 invoice and puts it, with its payment hash,
in a `lightning` challenge. The retry carries the preimage; the server pays out the resource
when `sha256(preimage)` equals the challenge's payment hash, once per payment hash, and sends
a `Payment-Receipt` whose reference is the payment hash.

Acceptance:

- NWC client: parses `nostr+walletconnect://` strings (malformed is a configuration error),
  sends `make_invoice` / `lookup_invoice` as signed kind 23194 events and reads kind 23195
  replies, one relay at a time with a timeout, NIP-44 v2 or NIP-04 chosen from the wallet's
  kind 13194 info event with a fallback on `UNSUPPORTED_ENCRYPTION`; Schnorr and ECDH come
  from a maintained library; the secret never reaches a log or a `ToString`.
- `lightning` method on the 575-007 rail: per-challenge invoice bound to the challenge id,
  local preimage check, consume-once, receipt.
- Host: a surface's options turn Lightning on with an NWC connection plus a sats price; no
  connection is "off", not a 503; a failed `make_invoice` still returns the x402 and `evm`
  challenges.
- `x-payment-info` lists a `lightning` offer when it is on.
- Unchanged: free routes never 402, disabled paid routes 503, x402-only and `evm` clients see
  the same behavior.
- Docs (`llms.txt`, `auth.md`, host-discovery skill + digest, operator note) and tests (unit
  vectors for URL parse, NIP-44, NIP-04, BIP-340 signing, preimage cases; integration with a
  fake NWC wallet, no live relay) land with it.

## Checklist

- [x] Re-read `draft-lightning-charge-00`; record any field that differs from this card
- [x] NWC client: URL parse, request/response events, NIP-44 v2 + NIP-04 fallback, relay timeout
- [x] `lightning` method: per-challenge invoice, preimage verify, consume-once, receipt
- [x] Host options: NWC connection + sats price; Lightning off when absent; invoice failure keeps other challenges
- [x] `x-payment-info` `lightning` offer
- [x] Docs: `llms.txt`, `auth.md`, `host-discovery` skill + digest; operator note on the
      receive-only Alby Hub connection (permissions, where the secret lives)
- [x] Tests: unit (URL parse, NIP-44 and NIP-04 round trip against known vectors, event
      signing against a BIP-340 vector, wrong / reused / malformed preimage), integration
      with a fake NWC wallet (challenge carries a BOLT11, correct preimage → 200 +
      `Payment-Receipt`, wallet down → 402 still offers x402 and `evm`); no live relay in CI
- [x] Gates: `./bin/dev build`, targeted `./bin/dev test`, `./bin/dev template-smoke` (`ganda repo audit` is the host audit step on this walk)

## Results

Adds `lightning` as the second MPP payment method beside `evm` on the tip and metered routes.
On each unpaid call the server asks its own Alby Hub for a fresh BOLT11 invoice through a new
receive-only NWC (NIP-47) client in TimeWarp.402 (`nwc/`), and the 402 carries a `lightning`
challenge whose request holds the invoice and its payment hash. A retry with the preimage pays
when `sha256(preimage)` equals that hash (checked locally, no wallet call), once per payment
hash, and the 200 carries a `Payment-Receipt` whose reference is the payment hash. When the
wallet is down or slow, the 402 still offers x402 and `evm`. `x-payment-info` lists the
`lightning` offer (sats, `"sat"`) without calling the wallet. Lightning is configured per surface
in `MppSettings:LightningSettings` (`NwcConnection` secret + `PriceSats`); an empty connection
is Lightning off. Free routes, disabled 503s, x402-only and `evm` clients are unchanged.

Decisions and differences from the card:

- **Package:** the NWC client lives in TimeWarp.402 (`source/libraries/timewarp-402/nwc/`), not a
  sibling package: 309 reuses it from the same package for x402 Lightning, and a new packable
  library would add pack, pin, and template plumbing for one consumer.
- **Crypto libraries:** BIP-340 Schnorr and secp256k1 ECDH from `NBitcoin.Secp256k1` 4.0.4 (new
  pin, MIT, managed port of libsecp256k1). NIP-44 v2 needs raw ChaCha20 (counter 0); the BCL only
  ships the ChaCha20-Poly1305 AEAD, so it comes from `BouncyCastle.Cryptography` (already pinned
  for 575-004). AES-CBC, HKDF, HMAC, SHA-256 are BCL.
- **Draft re-read (draft-lightning-charge-00, 2026-12-08):** `currency` is `"sat"` (the draft's
  MUST; mpp.dev shows `"BTC"`). The request also carries the draft's optional `externalId` (the
  resource path, as `evm` does). `network` is mainnet / regtest / signet. Draft section 9 looks
  the payment hash up in a stored challenge; here the rail's HMAC challenge id binds the request
  (and so the payment hash), which gives the same guarantee with no per-challenge state. Draft
  10.1 (challenge must not outlive the invoice): the invoice is requested for the challenge
  lifetime + 60 s and the challenge is dropped if the decoded invoice expires first. Draft 7.2
  (amount and paymentHash must match the invoice): the server decodes the BOLT11 it got back
  (`Bolt11Invoice`) and drops the challenge on any mismatch. Problem types: a wrong preimage is
  `problems/lightning/invalid-preimage`, a malformed one `problems/lightning/malformed-credential`;
  a reused payment hash stays the scheme's `verification-failed` and an expired challenge
  `payment-expired`, because the rail checks those before any method runs.
- **Scheme change:** 575-007's overview said a second method would not change the scheme. It
  needed one seam: `IMppMethod.IssueRequestAsync` (per-challenge request; `evm` returns its
  request unchanged) and `IsIssuedRequest` (verify-side match; `evm` is equality, `lightning`
  equality apart from `methodDetails`). `MppRail.BuildChallenges` became `BuildChallengesAsync`,
  and `PaymentGate` now builds MPP challenges only for a 402 outcome, so a paying request never
  makes an invoice. Which credentials go to the MPP rail is decided by `GetOffers` (no I/O).
- **Checkout:** no Lightning. Its total is per session and Lightning has a fixed sats price, so
  `CheckoutOptions` passes `includeLightning: false` and its validator refuses a Lightning block.
- **Config key:** `<Section>:MppSettings:LightningSettings:*` (the analyzer's type-stem rule names
  the property after `LightningSettings`).
- **Secret handling:** `NwcConnection` is a class with a redacting `ToString`; validator and
  `NwcException` messages never include the string. Operator note (receive-only Alby Hub
  connection: `make_invoice` + `lookup_invoice` only, zero budget; secret in user secrets or the
  deployment secret store) is in `source/libraries/timewarp-402/overview.md` and the
  `LightningSettings` Design region.
- **NWC client behavior:** relays tried in order, each with a 15 s request timeout; transport
  failures move to the next relay, a wallet error reply is final. The wallet's kind 13194 info
  event picks NIP-44 v2 or NIP-04 (cached per wallet), with a retry in the other scheme on
  `UNSUPPORTED_ENCRYPTION`. Every reply must carry a valid BIP-340 signature from the wallet
  (NIP-04 has no MAC). The 402 path bounds `make_invoice` with `InvoiceTimeoutSeconds` (default 8).

Risks and follow-ups (no new task filed):

- Each unpaid call to a Lightning-enabled route makes one wallet invoice; the existing abuse rate
  limit is the only bound.
- The consume-once store is in-memory (as for `evm`): after a restart, a paid preimage could be
  replayed against the same challenge until that challenge expires (5 min default) if
  `Mpp:ChallengeSecret` is shared across the restart.
- No live relay or Alby Hub was exercised; the relay, wallet, and invoices are fakes.

### Gate record

- `./bin/dev build` — PASS, 0 errors, 0 warnings (final tree).
- `./bin/dev test` on tests/libraries/timewarp-402-tests (csproj files, run filtered to their classes):
  - `bolt11-invoice-tests.cs` — PASS (5)
  - `nwc-connection-tests.cs` — PASS (3)
  - `nwc-crypto-vector-tests.cs` — PASS (8; NIP-44 v2, NIP-04, BIP-340 vectors 0–14, event id)
  - `nwc-client-tests.cs` — PASS
  - `lightning-charge-tests.cs` — PASS (Rail and Gate classes)
  - `mpp-rail-tests.cs` — PASS (fixture edited)
  - `payment-gate-mpp-tests.cs` — PASS (gate edited)
  - `payment-gate-tests.cs` — PASS (gate edited)
  - `metered-capability-gate-tests.cs` — PASS (gate edited)
  - `mpp-challenge-tests.cs` — PASS (rail edited)
- `./bin/dev test` on web host files:
  - `source/container-apps/web/features/tip/submit-tip/submit-tip-lightning-tests.cs` — PASS (5, runfile)
  - `source/container-apps/web/features/tip/submit-tip/submit-tip-mpp-tests.cs` — PASS (runfile)
  - `source/container-apps/web/features/tip/submit-tip/submit-tip-tests.cs` — PASS (runfile)
  - `tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs` — PASS (csproj file, not a standalone runfile; covers the host-discovery digest)
  - `tests/container-apps/web/web-server-integration-tests/features/identity/agent-protected-endpoint-tests.cs` — PASS (csproj file; metered route)
- `./bin/dev deps check` — not run: this dev CLI has no `deps` command (`./bin/dev --capabilities`).
- `./bin/dev template-smoke` — PASS (default variant).
- No UI change (no `.razor`, `.css`, or `.ts`), so no screenshot evidence.

### How to validate

Smoke:

1. `./bin/dev build`
2. `./bin/dev test tests/libraries/timewarp-402-tests/nwc-crypto-vector-tests.cs tests/libraries/timewarp-402-tests/nwc-client-tests.cs tests/libraries/timewarp-402-tests/lightning-charge-tests.cs tests/libraries/timewarp-402-tests/bolt11-invoice-tests.cs tests/libraries/timewarp-402-tests/nwc-connection-tests.cs`
3. `./bin/dev test source/container-apps/web/features/tip/submit-tip/submit-tip-lightning-tests.cs source/container-apps/web/features/tip/submit-tip/submit-tip-mpp-tests.cs`
4. Optional live check: in user secrets set `TipOptions:Enabled=true`, `TipOptions:PayTo`,
   `TipOptions:MppSettings:LightningSettings:NwcConnection` to a receive-only Alby Hub
   connection and `PriceSats=10`, run `./bin/dev run`, then `curl -i <web>/api/tip`.

Expect:

- Step 2 and 3 pass. The 402 for `/api/tip` carries `PAYMENT-REQUIRED`, a `Payment … method="evm"`
  challenge, and a `Payment … method="lightning"` challenge whose base64url `request` decodes to
  `{"amount":"100","currency":"sat",…,"methodDetails":{"invoice":"lnbc…","paymentHash":"…","network":"mainnet"}}`.
- A retry with `{"preimage": …}` for that hash answers 200 with `Payment-Receipt` (`method`
  `lightning`, `reference` = payment hash); the same credential again is 402
  `verification-failed` `payment_reference_already_used`; a wrong preimage is 402
  `problems/lightning/invalid-preimage`.
- With the wallet down the 402 still carries `PAYMENT-REQUIRED` and the `evm` challenge only.
- `/openapi.json` lists offers `evm` and `lightning` (`amount` `"100"`, `currency` `"sat"`) on `/api/tip`.
- In the live check, the 402 carries a lightning challenge with a real invoice for 10 sats, and the
  web-server log never prints the NWC connection string.

### Review

- Round 1, roster general, effort 3 (budget named general only; no specialist axes).
- Counts: bug 0, suggestion 0, nit 0. Final open count 0.
- Disposition: **clean**. The goal restatement matches the task; no misread under Learnings.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Review

- Round 1: Done

## Notes

- Reference implementation: timewarp-software `worker/nwc.js`, `worker/lightning.js`,
  `worker/lightning-constants.js`, and `tests/worker/tip.test.js`. That worker verifies
  x402 Lightning with `lookup_invoice`; MPP verifies by preimage, so `lookup_invoice` is
  here for 309's x402 path and for diagnostics.
- MPP reference SDK for Lightning is `@buildonspark/lightning-mpp-sdk` (TypeScript); no
  .NET SDK exists.

## Session

- Created: Steven decisions on wallet and NWC ownership (2026-12-13)
- Implemented (implement oracle, 2026-12-13): NWC client + lightning method + host wiring + docs +
  tests; gates in Results. Draft re-read recorded under Results decisions.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 400dab89-d005-4ab9-98fb-d52233974ef4, max-turns 500, Done — 2026-12-13T10:58:03Z
- Review oracle (round 1, 2026-12-13): general reviewer, effort 3, roster general. Disposition clean (0 open). No separate vendor session id was supplied to this oracle.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a26f0d-8504-71f3-bab1-f8e946373fbe, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-13T11:07:42Z
