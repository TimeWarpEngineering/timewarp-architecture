# MPP Machine Payment Protocol discovery and 402 rail alongside TimeWarp 402

## Description

An agent-first app has to take payments from agents. Today `TimeWarp.402` speaks x402 v2
only (USDC on Base through a facilitator). Agents that speak the Machine Payment Protocol
(MPP, `https://mpp.dev`, `https://paymentauth.org`) get a challenge they cannot read.

This task adds MPP beside x402 on the same paid routes, with **EVM on Base** as the first
MPP payment method, using the **`hash` credential** (the client broadcasts the transfer,
the server verifies it on chain). The server never holds a key. It also publishes MPP
payment discovery at `GET /openapi.json`, so `checks.commerce.mpp` on `isitagentready.com`
passes honestly.

Lightning over MPP is the sibling child **575-009**. It reuses the MPP header scheme this
task adds.

## Propagation

likely

## Parent

575

## Decisions (Steven, 2026-12-13)

- **First method: `evm` on Base with the `hash` credential only.** The client sends the
  ERC-20 transfer itself and presents the tx hash. The server checks it over a JSON-RPC
  endpoint. `permit2`, `authorization`, and `transaction` make the server submit and pay
  gas, which needs a hot wallet. They stay out: the `TimeWarp.402` rule "no merchant
  private keys" holds.
- **Intent: `charge` only.** `session` (prepaid balance, maps to the 104-010 credit ledger)
  is later work, not this task.
- **MPP beside x402, not instead of it.** One `402` carries both `PAYMENT-REQUIRED` (x402)
  and `WWW-Authenticate: Payment` (MPP). The retry may carry either credential. This
  matches the reference server `mppx`.
- **No .NET MPP SDK exists** (official SDKs: TypeScript `mppx`, Python, Rust, Go, Ruby).
  The scheme is implemented in `TimeWarp.402`.

## Spec facts this task relies on

Read from `https://paymentauth.org/draft-httpauth-payment-01.txt`,
`draft-evm-charge-00.txt`, `draft-payment-discovery-01.txt`, and
`https://mpp.dev/intents/charge.md` (2026-12-13). The implementer re-reads the drafts for
exact field names before coding.

- **Challenge:** `WWW-Authenticate: Payment id="…", realm="…", method="evm",
  intent="charge", request="<base64url JCS JSON>"` plus optional `expires`,
  `description`. The server binds `id` to the challenge fields (HMAC over them, or a
  stored lookup).
- **EVM charge request:** `amount` (base units, integer string), `currency` (the token
  contract address), `recipient` (EIP-55), optional `description` / `externalId`;
  `methodDetails.chainId` (8453 or 84532) and `credentialTypes` (advertise `["hash"]`
  only).
- **Credential:** retry with `Authorization: Payment <base64url JSON>` holding the echoed
  `challenge`, optional `source`, and `payload` (type `hash`, the tx hash).
- **Verify (`hash`):** fetch the receipt over JSON-RPC; require a successful, confirmed
  tx on the challenge `chainId` whose ERC-20 `Transfer` log is from the token `currency`
  to `recipient` for at least `amount`. The tx hash is consume-once (atomic check and
  record) so one payment cannot buy two calls. Reject a tx mined before the challenge was
  issued.
- **Receipt:** on 2xx only, `Payment-Receipt: <base64url JSON>` with `method`,
  `challengeId`, `reference` (tx hash), `status`, `timestamp`, `chainId`.
- **Failure:** `402` with a fresh challenge and a problem-details body; paid-but-denied is
  `403`.
- **Discovery:** when published, `GET /openapi.json` is required (HTTPS,
  `application/json`). Payable operations carry `x-payment-info` in the `offers: [...]`
  form (`intent`, `method`, `amount` or `null` for dynamic, `currency`, `description`)
  and a declared `"402"` response. Optional top-level `x-service-info` (`categories`,
  `docs`).

## Requirements

1. **MPP header scheme in `TimeWarp.402`** (`source/libraries/timewarp-402/`):
   challenge build (JCS + base64url `request`, challenge-id binding), credential parse,
   receipt encode, and problem details on failure. Method-neutral, so 575-009 plugs in a
   `lightning` method without touching the scheme.
2. **`evm` method with the `hash` credential:** an EVM receipt reader (JSON-RPC
   `eth_getTransactionReceipt` plus confirmation depth) and the verify rules above. The
   RPC URL is configuration. Tests use a fake reader; no live chain in CI.
3. **Consume-once store** for tx hashes, with the same idempotency posture as the
   104-010 credit ledger (in-memory impl behind an interface a durable store can replace).
4. **Host wiring:** every route `PaymentGate` / `MeteredCapabilityGate` guards today
   offers both challenges: `/api/tip`, `/api/demo/metered-capability`, and any
   agentic-checkout route that settles through the gate. The options sections
   (`TipOptions`, `MeteredCapabilityOptions`, and checkout's) gain the MPP settings (RPC
   URL, token address per network, confirmations). A missing RPC URL means "MPP off,
   x402 still on", not misconfigured.
5. **Keep the invariants:** free and discovery routes never return `402`; disabled or
   misconfigured paid routes return `503`; an x402-only client sees no change in
   `PAYMENT-REQUIRED` / `PAYMENT-RESPONSE` or `/platform/v2/x402/discovery/resources`.
6. **Discovery:** anonymous `GET /openapi.json` returning the same document as
   `/openapi/v1.json` (keep `/openapi/v1.json` for Scalar and existing clients). An
   OpenAPI transformer adds `x-payment-info` offers and the `402` response on payable
   operations from the payment options, never hand-written JSON. Update `llms.txt`,
   `auth.md`, `/.well-known/api-catalog`, `host-discovery/SKILL.md` and its `index.json`
   digest, and `web-server-open-api-excluded-routes.cs` as needed.

## Checklist

- [ ] Re-read the four drafts; note any field that differs from this card in Results
- [ ] MPP scheme in `TimeWarp.402`: challenge (JCS, id binding), credential parse, receipt, problem details
- [ ] `evm` method, `hash` credential: receipt reader, Transfer-log check, confirmations, consume-once
- [ ] Host: both challenges on every gated route; either credential accepted on retry
- [ ] Options: MPP off without an RPC URL; 503 and free-never-402 unchanged
- [ ] `GET /openapi.json`; `x-payment-info` offers and `402` responses from options
- [ ] Discovery docs: `llms.txt`, `auth.md`, api-catalog, `host-discovery` skill + digest
- [ ] Tests: unit (scheme round trip, JCS, id tamper, wrong chain / token / recipient /
      amount, unconfirmed, replayed hash), integration (one 402 carries both challenges;
      MPP pay with fake reader → 200 + `Payment-Receipt`; x402 path unchanged; disabled →
      503; `/openapi.json` 200 with offers on payable ops only), agent-readiness suite
- [ ] Gates: `./bin/dev build`, targeted `./bin/dev test`, `./bin/dev template-smoke`, `ganda repo audit`

## Notes

- The old `draft-payment-discovery-00` link is dead (404); `-01` changes only the output
  schema section.
- Task 309 (x402 tip-jar parity with timewarp-software) is the other payment-rails card.
  Lightning over x402 there should reuse 575-009's NWC client.
- Scanner check: `checks.commerce.mpp.status == "pass"`.

## Session

- Created: 635345 (2026-12-06)
- Rewritten from Steven's method, intent and coexistence decisions (2026-12-13)
