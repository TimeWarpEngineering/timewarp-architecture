# RR-payment-02 by grok-4.7 (reviewer-grok)

I'll judge only RR-payment-02 against the review standard, the finding's evidence, and the cited code.

The finding says a settled payment can be lost before credit is written. I'll read the cited gate, rail, and checkout paths and look for a counterexample.

RR-payment-02 Uphold

The loss window is real on the metered route and on a checkout that grants credit. Settling and crediting are separate steps, both observe the request token, and a spent payment that never reached the ledger cannot be finished by a retry.

Trigger. The handler token is the one passed into `PaymentGate.EvaluateAsync`, `MppRail.VerifyAsync`, `LightningExactScheme.SettleAsync`, `MeteredCapabilityGate.ApplySettlementThenDebitAsync`, and `CheckoutService.SettleAsync`.

- Facilitator. `SettleAsync` posts with that token (`http-facilitator-client.cs:120-124`). `PaymentGate` does not catch a cancel (`payment-gate.cs:184-194`). A disconnect while the post is in flight drops the result. If the facilitator already submitted the transfer, the server still has not credited anyone.
- After a successful settle. `MeteredCapabilityGate` credits only once `PaymentSettled` is back (`metered-capability-gate.cs:135-137`). `CheckoutService` does the same (`checkout-service-application.cs:238-240`). `CreditAsync` throws if the token is already cancelled, before it writes (`ef-credit-ledger-infrastructure.cs:59`, `in-memory-credit-ledger.cs:30`).
- MPP and Lightning. The spend is committed inside the rail, before the host credits: `TryConsumeAsync` at `mpp-rail.cs:202` and `lightning-exact-scheme.cs:268`. Each store checks the token and then inserts on its own (`ef-payment-reference-store-infrastructure.cs:56-84`, `in-memory-payment-reference-store.cs:23-27`). The credit is a later statement. Nothing wraps the two in one transaction. A cancel, a failed credit statement, or a process stop after the insert leaves the reference spent and the balance unchanged.

Impact. The buyer has paid and holds no credit. A second presentation of the same proof is refused: MPP and Lightning return `payment_reference_already_used` (`mpp-rail.cs:202-204`, `lightning-exact-scheme.cs:268-270`). An EIP-3009 authorization's nonce is consumed on chain, so a second facilitator settle comes back unsuccessful, and `PaymentGate` turns that into `PaymentRejected` without crediting (`payment-gate.cs:188-190`). Checkout's `finally` calls `AbortComplete` (`checkout-service-application.cs:174-177`), which moves `CompleteInProgress` back to `ReadyForPayment` (`checkout-session-application.cs:117-124`). `FinishComplete` never ran, so the session asks for payment again. No logger exists on `PaymentGate`, `SettlementFundingService`, or `CheckoutService`. The spent-reference row stores the replay key, method, consume id, and time (`consumed-payment-reference-domain.cs:7-13`), not the principal or the amount, so it cannot be applied later. A facilitator settle writes no local row at all.

Intent matches the gap. `ICreditLedger` leaves "settle then credit" atomicity to the host until a unit-of-work seam exists (`i-credit-ledger.cs:13-15`). The metered handler and the checkout service both pass the request token and start no transaction. Task 611 is only the in-request Postgres replay: a client that sends the same credential again is a new `ConsumeId` and is refused (`kanban/done/611-treat-a-retried-consume-insert-that-finds-its-own-row-as-spent-by-this-call/task.md:16-19`). The domain line "a row exists exactly when the reference has bought one call" (`consumed-payment-reference-domain.cs:13`) is already false in this window.

Counterexamples that do not close it. Receipt idempotency never runs if `CreditAsync` is not reached. A token that is already cancelled at the start of `TryConsumeAsync` fails before the insert, so that earlier moment is not the loss. A credit that does commit is kept. The tip path does not grant ledger credit: once `EvaluateAsync` returns `PaymentSettled`, `MapSettled` is synchronous (`submit-tip-handler-application.cs:143-166`). A checkout whose lines grant no credit skips `ApplyAsync` and completes synchronously. The cited loss is the credit path, and the in-flight settle path, on metered calls and credit-pack checkout.

The api metering sentence is a separate seam. `MeteringPipelineBehavior` does pass the request token (`metering-pipeline-behavior-server.cs:49-51`). The only meter ships as `NoOpUsageMeter.RecordAsync`, which ignores that token and records nothing (`no-op-usage-meter-server.cs:15`). That does not remove the payment loss.

Remedy. Detaching the request token after the point of no return matches the feedback handler (`submit-feedback-handler-application.cs:19-20`), and for this bug that point includes the facilitator settle once verify has succeeded, not only the later credit. For MPP and Lightning, inserting the spent reference and the credit in one transaction removes the crash window. A replay of a reference that was spent without a credit has to finish that credit. Those are the same two repairs the finding names. Deleting a step would not keep the payment.

Status: complete
ORACLE_RESULT: Done

Status: complete
