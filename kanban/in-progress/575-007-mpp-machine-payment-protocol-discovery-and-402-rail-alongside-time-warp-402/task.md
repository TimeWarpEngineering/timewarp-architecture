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

## Goal (implementer restatement)

Agents that speak MPP (the `Payment` HTTP auth scheme) must be able to pay the same routes that
x402 agents pay today, without the server ever holding a key and without changing anything an
x402-only client sees.

Acceptance, in my words:

- `TimeWarp.402` gains a method-neutral MPP scheme: a `WWW-Authenticate: Payment` challenge whose
  `request` is base64url (no padding) of RFC 8785 JCS JSON and whose `id` is the HMAC-SHA256
  binding from draft-httpauth-payment-01; a parser for the `Authorization: Payment` (or
  `Payment-Authorization`) credential; a base64url `Payment-Receipt`; and the paymentauth.org
  problem types. A second method (575-009 lightning) plugs in through an interface without edits
  to the scheme.
- The `evm` method on Base accepts only the `hash` credential: read the receipt over JSON-RPC,
  require the challenge chain, status 1, enough confirmations, a block not older than the
  challenge, and an ERC-20 `Transfer` log from `currency` to `recipient` for the amount. Each tx
  hash buys one call (consume-once store, in-memory behind an interface). Tests use a fake reader.
- `/api/tip` (and the `/api` alias), `/api/demo/metered-capability`, and checkout complete send
  both `PAYMENT-REQUIRED` and `WWW-Authenticate: Payment` on one 402 and accept either credential
  on retry. A settled MPP call answers 200 with `Payment-Receipt`.
- Each options section (`TipOptions`, `MeteredCapabilityOptions`, `CheckoutOptions`) gets an `Mpp`
  block (RPC URL, token address, confirmations). No RPC URL = MPP off, x402 unchanged. Free routes
  never 402; disabled or misconfigured paid routes still 503.
- `GET /openapi.json` serves the same document as `/openapi/v1.json`, and a transformer writes
  `x-payment-info` offers (from options, never hand JSON) plus the `402` response on payable
  operations only. Discovery docs and the host-discovery skill digest are updated.
- Unit, integration, and agent-readiness tests cover the above; `./bin/dev build` and the touched
  test files pass.

## Checklist

- [x] Re-read the four drafts; note any field that differs from this card in Results
- [x] MPP scheme in `TimeWarp.402`: challenge (JCS, id binding), credential parse, receipt, problem details
- [x] `evm` method, `hash` credential: receipt reader, Transfer-log check, confirmations, consume-once
- [x] Host: both challenges on every gated route; either credential accepted on retry
- [x] Options: MPP off without an RPC URL; 503 and free-never-402 unchanged
- [x] `GET /openapi.json`; `x-payment-info` offers and `402` responses from options
- [x] Discovery docs: `llms.txt`, `auth.md`, api-catalog, `host-discovery` skill + digest
- [x] Tests: unit (scheme round trip, JCS, id tamper, wrong chain / token / recipient /
      amount, unconfirmed, replayed hash), integration (one 402 carries both challenges;
      MPP pay with fake reader → 200 + `Payment-Receipt`; x402 path unchanged; disabled →
      503; `/openapi.json` 200 with offers on payable ops only), agent-readiness suite
- [x] Gates: `./bin/dev build`, targeted `./bin/dev test`, `./bin/dev template-smoke` (`ganda repo audit` is the host audit step)

## Review

- Round 1: Done

## Notes

- The old `draft-payment-discovery-00` link is dead (404); `-01` changes only the output
  schema section.
- Task 309 (x402 tip-jar parity with timewarp-software) is the other payment-rails card.
  Lightning over x402 there should reuse 575-009's NWC client.
- Scanner check: `checks.commerce.mpp.status == "pass"`.

## Session

- Created: 635345 (2026-12-06)
- Rewritten from Steven's method, intent and coexistence decisions (2026-12-13)
- Implemented MPP beside x402 (implement oracle, 2026-12-13)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 0dfd74f6-073f-427e-84b6-6583480a3d90, max-turns 500, Done — 2026-12-13T09:33:42Z
- Review round 1: general (grok review oracle, effort 3, turn cap 200), 2026-12-13. Disposition clean. No findings.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a26ec0-4bf8-7800-b53f-ac0f78dbe395, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-13T09:49:12Z
- Installed ganda changed during this walk: was 12288 bytes 14273921ddab604d37b018a7cb8db44c4ca5d664c23d2ead5fc9de7eb7448a87; now 12288 bytes d7a64ba8f9a9dd186d7211a68f7e574ad7091eab98b97ae3cddc4572ac052c88

## Results

`TimeWarp.402` now speaks the Machine Payment Protocol beside x402. Every paid route
(`/api/tip` and its `/api` alias, `/api/demo/metered-capability`, and checkout complete, including
the UCP and ACP adapters that call it) answers an unpaid call with one 402 that carries both the
x402 `PAYMENT-REQUIRED` challenge and an MPP `WWW-Authenticate: Payment` challenge (method `evm`,
intent `charge`, `hash` credential only), and accepts either credential on retry. The MPP scheme
is method-neutral (`MppRail` + `IMppMethod`): JCS request, HMAC-SHA256 challenge id per
draft-httpauth-payment-01 (the draft's three test vectors pass), credential parse, base64url
`Payment-Receipt`, and paymentauth.org problem types. The `evm` method reads the receipt over
JSON-RPC and requires the challenge chain, status 1, the configured confirmations, a block not
older than the challenge, and an ERC-20 `Transfer` from the token to `PayTo` for the exact amount;
each tx hash pays once (`IPaymentReferenceStore`, in-memory). The server holds no wallet key.
Each options section gets `MppSettings` (`RpcUri`, `TokenAddress`, decimals, confirmations,
challenge lifetime); no `RpcUri` means x402 only, never 503. `GET /openapi.json` serves the same
document as `/openapi/v1.json`, and a transformer writes `x-payment-info` offers (from the same
options the 402 uses) on paid operations that offer MPP. Development config turns MPP on for tip
and metered with the public Base Sepolia RPC; production `appsettings.json` leaves it off.

Spec re-read (2026-12-13) — where the drafts differ from this card or fill a gap:

- Transfer value must **equal** `amount` (draft-evm-charge-00 6.4 step 4), not "at least". Implemented as equal.
- The drafts set no rule about a tx mined before the challenge. Implemented per the card: the
  challenge `opaque` carries `{"iat": …}` (bound by the HMAC id) and a block older than `iat`
  minus 30 s is refused.
- The draft does not require a chain check for `hash`; the reader calls `eth_chainId` and the
  method refuses a node on another chain.
- The base scheme has a `header` auth-param (`Payment-Authorization`). The metered and checkout
  challenges use it, because those routes need the agent bearer in `Authorization`. The tip uses
  `Authorization: Payment`.
- `expires` is RFC 3339; 402 responses with an MPP challenge send `Cache-Control: no-store`, and
  a `Payment-Receipt` response sends `Cache-Control: private` (draft 11.11).
- `methodDetails` also carries `decimals` (optional in the draft). The receipt does not echo
  `externalId` (optional); the request's `externalId` is the resource path.
- Discovery offers use only the members the discovery schema allows (`additionalProperties: false`).
- No route has a paid-but-denied case today (policy checks run before payment), so no 403 is emitted.
- Optional `x-service-info` is not added.
- `/.well-known/api-catalog` is unchanged: its `service-desc` already names this document at
  `/openapi/v1.json`. `web-server-open-api-excluded-routes.cs` is unchanged: `/openapi.json` is a
  rewrite before routing, not an endpoint (the discovery-coverage test passes).

Risks and follow-ups:

- The consume-once store is in-memory (same posture as the credit ledger), and without
  `Mpp:ChallengeSecret` the HMAC key is per process. A multi-replica deployment needs the shared
  secret and a durable store, or a replica can accept a hash another replica already spent.
- `checks.commerce.mpp` passes on a deployment only after it sets `TipOptions__MppSettings__RpcUri`
  (and payment is enabled); production defaults keep MPP off.
- Checkout and metered MPP are proven at library level (`payment-gate-mpp-tests.cs`); the
  real-host MPP pay test covers the tip route.

### How to validate

Gates run on this tree:

- `./bin/dev build` — PASS, 0 errors, 0 warnings.
- `./bin/dev template-smoke` — SUCCEEDED (default variant).
- `./bin/dev test tests/libraries/timewarp-402-tests/json-canonicalizer-tests.cs` — PASS (5).
- `./bin/dev test tests/libraries/timewarp-402-tests/mpp-challenge-tests.cs` — PASS (8).
- `./bin/dev test tests/libraries/timewarp-402-tests/mpp-rail-tests.cs` — PASS (18).
- `./bin/dev test tests/libraries/timewarp-402-tests/payment-gate-mpp-tests.cs` — PASS (8).
- `./bin/dev test source/container-apps/web/features/tip/submit-tip/submit-tip-mpp-tests.cs` — PASS (5).
- `./bin/dev test source/container-apps/web/features/tip/submit-tip/submit-tip-tests.cs` — PASS.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/agent-readiness-commerce-tests.cs` — PASS (runs with agent-readiness-tests.cs, one partial class).
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs` — PASS (skill digest recomputed from served bytes).
- Covering suites for changed production code, all PASS: `payment-gate-tests.cs`,
  `metered-capability-gate-tests.cs`, `tip-payment-path-tests.cs`,
  `invoke-metered-capability-tests.cs`, `agentic-checkout-tests.cs`,
  `credit-pack-checkout-tests.cs`, `mcp-endpoint-tests.cs`, `agent-site-search-tests.cs`,
  `open-api-payment-responses-tests.cs`, `open-api-unread-request-members-tests.cs`,
  `open-api-discovery-coverage-tests.cs`, `open-api-served-route-coverage-tests.cs`,
  `open-api-problem-details-tests.cs`, `open-api-operation-names-tests.cs`,
  `program-104-sunny-paths-tests.cs`.
- No package reference changed, so `./bin/dev deps check` does not apply.

Audit fix pass (analyzer-suppressions): `submit-tip-mpp-tests.cs` dropped its copied
`#:property NoWarn=…CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211` line. Only CA2000 fired
without it: `GetTip` now disposes its `HttpClient` (`using`; the response body is buffered, so it
stays readable).

- `./bin/dev build` — PASS, 0 errors, 0 warnings.
- `./bin/dev test source/container-apps/web/features/tip/submit-tip/submit-tip-mpp-tests.cs` — PASS.

Smoke (local `dev run`, Development config has tip MPP on):

```bash
curl -si https://localhost:7000/api/tip | grep -iE '^(HTTP|payment-required|www-authenticate|cache-control)'
curl -s https://localhost:7000/openapi.json | jq '.paths["/api/tip"].get["x-payment-info"]'
```

Expect: `HTTP/1.1 402`, a `PAYMENT-REQUIRED` line, a `WWW-Authenticate: Payment id="…", realm="…",
method="evm", intent="charge", request="…", expires="…"` line, and `Cache-Control: no-store`; the
`jq` output is `{"offers":[{"intent":"charge","method":"evm","amount":"100000","currency":"0x036CbD53842c5426634e7929541eC2318f3dCF7e","description":"…"}]}`.
`curl -si https://localhost:7000/openapi.json` answers 200 `application/json`, never 402.

### Review

Round 1, roster general, effort 3. Counts: bug 0, suggestion 0, nit 0 (open 0, fixed 0, wontfix 0). Disposition: **clean**. No misread between the implementer restatement and the task. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

