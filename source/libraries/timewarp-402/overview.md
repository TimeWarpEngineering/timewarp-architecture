# TimeWarp.402 — library layout

**PackageId:** `TimeWarp.402` (NuGet / product name).  
**C# namespace:** `TimeWarp.X402` — `TimeWarp.402` is not a legal C# identifier (leading digit after the dot).

Namespaces do not track folders (everything is `TimeWarp.X402`); folders exist for reader navigation.

| Folder | Contents |
|--------|----------|
| `options/` | `PaymentOptions`, config evaluator (ready / disabled / misconfigured) |
| `protocol/` | Headers, accepts, challenge builder, payTo validation, `BazaarDiscovery` (the x402 Bazaar `extensions.bazaar` declaration) |
| `facilitator/` | `IFacilitatorClient`, HTTP client, verify/settle models |
| `gate/` | `PaymentGate` + `MeteredCapabilityGate` outcomes — host maps to HTTP without ASP.NET |
| `ledger/` | `ICreditLedger` + in-memory impl (PrincipalId-keyed credits, idempotent receipts) |
| `funding/` | `SettlementFundingService` — Identity ↔ 402: settle → credit + TrustTier.Funded |
| `mpp/` | Machine Payment Protocol beside x402: `MppRail` (challenge with HMAC id binding, credential, receipt), JCS, `IMppMethod`, consume-once `IPaymentReferenceStore` |
| `mpp/evm/` | `EvmChargeMethod` (`authorization` credential), `IEvmReceiptReader` + JSON-RPC reader, Base USDC defaults |
| `mpp/lightning/` | `LightningChargeMethod` (BOLT11 per challenge, `preimage` credential), `LightningChargeOptions`, `Bolt11Invoice` reader |
| `lightning/` | x402 `exact` on a `bip122:` network: `LightningExactScheme` (fresh BOLT11 in the accept's `extra`, settled by NWC `lookup_invoice`, replay key shared with MPP lightning), `LightningExactOptions`, `ILightningInvoicePermit` (host invoice cap) |
| `nwc/` | Receive-only Nostr Wallet Connect (NIP-47) client: `NwcConnection`, `NwcClient` (`make_invoice`, `lookup_invoice`), NIP-44 v2 / NIP-04, `NostrEvent` (BIP-340), relay seam `INostrRelayConnector` |

## Hard policy (free never 402)

- **Free / discovery routes never call this library's gate.** Host path isolation only (tip-jar lesson).
- **Disabled or misconfigured** paid surface → host **503** + `PaymentErrorPayload` — **never** `PAYMENT-REQUIRED` / 402.
- **Configured unpaid** → host **402** + `PAYMENT-REQUIRED`.
- **Verify/settle failure** → host **402** + fresh challenge.
- **Settled** → host **200** + `PAYMENT-RESPONSE`.
- **No merchant private keys** in this package; only public `payTo` + facilitator URL/auth-header factory.

## Host mapping (metered demo — 104-011 + 104-013)

`MeteredCapabilityGate`: prepaid credit debit first; else `PaymentGate` settle then
`SettlementFundingService.ApplyAsync` (credit + promote to Funded) then debit.
Hosts (web-server metered demo) map outcomes to 200/402/503 and set `PAYMENT-*` headers.
Free/discovery routes never call the gate.

**Debit never demotes TrustTier.** Funded means "has settled successfully (or was promoted)," not
"has positive balance." Zero balance after metered use leaves the principal Funded; gates that
need money check the ledger (or both ledger and `IsFundedAndActive`).

Register `SettlementFundingService` and `MeteredCapabilityGate` as **scoped** when
`IPrincipalStore` is scoped (EF/postgres); in-memory hosts may use singleton for both store and
services if they stay process-local.

## Tip jar (104-009)

Voluntary tip uses `PaymentGate` only — no principal required, no ledger credit, no tier change.
Funded promotion is for authenticated paid capability paths with a `PrincipalId`.

## MPP beside x402 (575-007)

`PaymentOptions.MppOptions` turns on the Machine Payment Protocol for one resource. `PaymentGate`
(built with an `MppRail`) then adds `WWW-Authenticate: Payment` values to every 402 outcome
(`PaymentAuthenticateHeaders`), verifies an MPP credential before any x402 signature, and returns
`PaymentSettled` with `PaymentReceiptHeader` (and an empty `PaymentResponseHeader`) when it pays.
Null `MppOptions` is the x402 path unchanged; it is never a 503.

- The `evm` method accepts only Base Sepolia USDC EIP-3009 authorizations. The buyer signs
  the challenge in a directly controlled wallet. The x402 facilitator submits it and the
  server checks the transfer sender and receipt over JSON-RPC. Never send a manual transfer.
- One tx hash pays once (`IPaymentReferenceStore`). The package ships the in-memory store and ledger; the template host swaps in its Postgres `EfPaymentReferenceStore` and `EfCreditLedger` when its postgres flag is on, so every replica shares them.
- A transfer mined before the challenge was issued is refused (the challenge `opaque` carries the
  issue time, bound by the HMAC id).
- The challenge binding secret is a server key for proving "we issued this challenge", not a
  wallet key. Multi-replica hosts share one secret.
- A second method (lightning, 575-009) implements `IMppMethod` and adds an `MppMethodOptions`
  subtype. The scheme gained one seam for it: `IssueRequestAsync` turns the offer request into
  one challenge's request (lightning adds a fresh invoice), so `BuildChallengesAsync` is async and
  `PaymentGate` builds challenges only for a 402.

## MPP lightning (575-009)

`LightningChargeOptions` on a resource offers method `lightning` (draft-lightning-charge-00,
intent `charge`). Each 402 asks the server's own wallet for a BOLT11 invoice of `AmountSats`
through `INwcClient`; the challenge request is `{amount, currency: "sat", externalId,
description?, methodDetails: {invoice, paymentHash, network}}`, and the HMAC id binds the payment
hash, so no challenge is stored. The retry's `{"preimage"}` pays when `sha256(preimage)` equals
the payment hash (checked locally, no wallet call); the payment hash is spent once and is the
receipt `reference`. If the wallet fails or times out (`InvoiceTimeout`), that 402 carries the
x402 and `evm` challenges without `lightning`. Discovery offers never call the wallet.

Operator note (receive-only wallet):

- Create the Alby Hub app connection with **only** `make_invoice` and `lookup_invoice`
  permissions (no `pay_invoice`) and a zero budget. The NWC `secret` then only signs requests;
  it cannot spend.
- The connection string (`nostr+walletconnect://…&secret=…`) is a secret: put it in user secrets
  or the deployment's secret store (for the web host,
  `TipOptions:MppSettings:LightningSettings:NwcConnection` and the metered section's
  equivalent), never in a committed file. `NwcConnection.ToString()` redacts it and
  `NwcException` messages name only relays and codes.
- An empty connection string is Lightning off, never a 503. A malformed one fails options
  validation at start.
- Crypto: secp256k1 BIP-340 and ECDH come from `NBitcoin.Secp256k1`; NIP-44's raw ChaCha20 from
  `BouncyCastle.Cryptography` (the BCL has only the Poly1305 AEAD).
