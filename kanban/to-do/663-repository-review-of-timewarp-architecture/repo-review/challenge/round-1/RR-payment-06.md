# RR-payment-06 by grok-4.7 (reviewer-grok)

I'll judge only RR-payment-06 against the review standard, the finding's evidence, and the cited code.

The finding claims closed sessions fill the open-session cap and checkout sits outside the abuse limiter. I'll read those two files and the callers that use them.

RR-payment-06 Revise

Corrected claim: Violation. Checkout keeps one process-wide cap, `MaxOpenSessions` (default 1000), over every session the store still holds. Completed and canceled sessions remain until a day after `ExpiresAt` and occupy that cap. Create, cancel, and complete are anonymous and outside the abuse limiter on the neutral, UCP, and ACP routes. Filling the cap makes every later create return 503 `checkout_busy`. A complete that carries a payment signature or an MPP hash, while checkout payment is Ready, also calls the facilitator or the EVM node with no limit.

Evidence:
- `TryAdd` in `checkout-session-store-application.cs:30-39` purges, then returns false when `Sessions.Count >= maxOpenSessions`. `Purge` (`:58-66`) removes a session when `IsExpired` is true or when `now - ExpiresAt > FinishedRetention` (one day).
- `IsExpired` in `checkout-session-application.cs:58-63` is true only for `ReadyForPayment` at or after `ExpiresAt`. Completed and canceled sessions stay. The store Design (`checkout-session-store-application.cs:6-10`) states that retention and that the refusal is on sessions already held. `CheckoutOptions` (`checkout-options-application.cs:11-12`, `:40-42`) describes the same value as the in-memory bound, default 1000. Create turns a false `TryAdd` into 503 "Too many open checkout sessions" (`checkout-service-application.cs:90-92`). The store is a singleton (`agentic-checkout-module-server.cs:22`).
- Create does not read `Enabled`. The offer id `tip` is always in `DigitalOfferCatalog`. Create, complete, and cancel are `AllowAnonymous` on `api/checkout/sessions`. UCP (`/ucp/v1/checkout-sessions`) and ACP (`/acp/v1/checkout_sessions`) map their own create and complete routes as anonymous and send the same commands.
- `IsPaymentChallengeRoute` (`abuse-rate-limiting-module-server.cs:64-67`) matches only `api/tip` and `api/demo/metered-capability`. Every other path gets `GetNoLimiter` (`:113`). The payment-challenge test calls `/api/tip` only.
- `SessionLifetimeMinutes` defaults to 30. A `ReadyForPayment` session leaves the cap at expiry. `Cancel` or `FinishComplete` leaves `IsExpired` false, so that session keeps its slot until a day after `ExpiresAt`. One thousand held sessions make the next create return 503 for every client.

Outbound calls are narrower than the finding states. `PaymentGate.EvaluateAsync` returns `PaymentUnavailable` before any call when config is not Ready (`payment-gate.cs:102-109`) and builds a local challenge when the signature is empty (`:125-132`). Facilitator `VerifyAsync` and `SettleAsync` run only with a signature (`:175-185`). EVM `GetReceiptAsync` runs only from `EvmChargeMethod.VerifyAsync` (`evm-charge-method.cs:113-131`). `IssueRequestAsync` (`:78-87`) does not call the node. Checkout passes `includeLightning: false`, so a bare complete does not ask a wallet for an invoice. An unknown session returns 404, and a session that is not `ReadyForPayment` returns 409, both before `PaymentGate` (`checkout-service-application.cs:143-151`).

Rationale: The shared-cap denial holds on a produced trigger. An anonymous create of the shipped `tip` offer fills the singleton, and cancel or complete stretches each slot by `FinishedRetention`. That count matches the store Design, which caps sessions held, including finished sessions kept so an agent can read a receipt. The 503 text says "open". The cap that fires is the held-session cap.

The remedy holds if both halves stay. A separate finished-session bound that drops the oldest keeps receipt retention from filling admission, and it keeps memory bounded once finished sessions stop counting toward `MaxOpenSessions`. Create and complete belong on the payment-challenge limit at the route declaration, for the neutral, UCP, and ACP forms. An exact path string cannot name complete, because the live path contains the session id. `CheckoutOptions.Enabled` defaults to false. The store-fill half does not need it. The facilitator and EVM half does.

Status: complete
