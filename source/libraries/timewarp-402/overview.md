# TimeWarp.402 — library layout

**PackageId:** `TimeWarp.402` (NuGet / product name).  
**C# namespace:** `TimeWarp.X402` — `TimeWarp.402` is not a legal C# identifier (leading digit after the dot).

Namespaces do not track folders (everything is `TimeWarp.X402`); folders exist for reader navigation.

| Folder | Contents |
|--------|----------|
| `options/` | `PaymentOptions`, config evaluator (ready / disabled / misconfigured) |
| `protocol/` | Headers, accepts, challenge builder, payTo validation |
| `facilitator/` | `IFacilitatorClient`, HTTP client, verify/settle models |
| `gate/` | `PaymentGate` + `MeteredCapabilityGate` outcomes — host maps to HTTP without ASP.NET |
| `ledger/` | `ICreditLedger` + in-memory impl (PrincipalId-keyed credits, idempotent receipts) |
| `funding/` | `SettlementFundingService` — Identity ↔ 402: settle → credit + TrustTier.Funded |
| `mpp/` | Machine Payment Protocol beside x402: `MppRail` (challenge with HMAC id binding, credential, receipt), JCS, `IMppMethod`, consume-once `IPaymentReferenceStore` |
| `mpp/evm/` | `EvmChargeMethod` (`hash` credential), `IEvmReceiptReader` + JSON-RPC reader, Base USDC defaults |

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

- Only the `evm` method with the `hash` credential: the client broadcasts the ERC-20 transfer and
  the server reads the receipt over JSON-RPC. No server-submitted transaction, so no hot wallet.
- One tx hash pays once (`IPaymentReferenceStore`; in-memory today, like the credit ledger).
- A transfer mined before the challenge was issued is refused (the challenge `opaque` carries the
  issue time, bound by the HMAC id).
- The challenge binding secret is a server key for proving "we issued this challenge", not a
  wallet key. Multi-replica hosts share one secret.
- A second method (lightning, 575-009) implements `IMppMethod` and adds an `MppMethodOptions`
  subtype; the scheme code does not change.
