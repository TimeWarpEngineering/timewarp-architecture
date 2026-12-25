# RR-payment-04 by grok-4.7 (reviewer-grok)

I'll judge only RR-payment-04 against the review standard, the finding's evidence, and the cited code.

The finding says a parallel debit throws instead of returning 402. I'll trace the ledger debit and every caller that could catch it.

RR-payment-04 Revise

The race is real. `MeteredCapabilityGate.EvaluateAsync` reads the balance and, when `balance >= price`, debits with a new `credit:{guid}` (`metered-capability-gate.cs:76-89`). `GetBalanceAsync` and `DebitAsync` are separate steps on both ledgers. `InMemoryCreditLedger` locks only inside `DebitAsync`. `EfCreditLedger` uses one conditional `UPDATE` per debit and no transaction around the read (`ef-credit-ledger-infrastructure.cs:17-30`, `:99-165`; `i-credit-ledger.cs:8-15`). Two calls that both observe credit for one price send two different operation ids, so the replay rule does not collapse them. The row lock keeps the balance at or above zero and the loser throws `InsufficientCreditException`.

Nothing in the product path catches that exception. The only catches are tests. `InvokeMeteredCapability.Handler` switches on gate outcomes (`invoke-metered-capability-handler-application.cs:63-89`). `FluentValidationBehavior` does not catch handler exceptions. `BaseFastEndpoint.HandleAsync` does not either. FastEndpoints 9.0 captures the exception in `ExecAsync` and rethrows it when no post-processor marks it handled. This host registers no such post-processor and no mapper for this exception. Development uses `UseDeveloperExceptionPage`; production has no exception handler (`program.cs:304-308`). The client receives HTTP 500.

The post-settle window is also real. `ApplySettlementThenDebitAsync` credits in `SettlementFundingService.ApplyAsync`, promotes the principal, then debits (`metered-capability-gate.cs:135-141`, `settlement-funding-service.cs:66-72`). Each ledger write commits on its own. A parallel debit can spend the new credit before the payer’s debit, and the payer then throws. The balance does not go negative.

Counterexample to the written impact: the trigger does not require a ready payment surface. `appsettings.json` ships `MeteredCapabilityOptions.Enabled: false`, and prepaid credit still debits (`metered-capability-options-application.cs:7-9`). For that input the payment gate’s designed result is unavailable, HTTP 503 (`payment-gate.cs:10-11`, `:102-108`). HTTP 402 is the designed result only when the surface is ready, as in `appsettings.Development.json` where `Enabled` is true and `PayTo` is set. Two calls also both succeed when the balance covers both prices, so the failure is the one-price overlap, which the finding’s trigger already states.

The remedy holds. Debit first, and send an insufficient result down the existing payment path so the status stays 402 or 503 with the surface. Credit and debit a just-settled call in one transaction so the intermediate balance is not visible.

Corrected claim: Violation. Two overlapping metered debits can end in HTTP 500 instead of the payment-gate outcome. Trigger (produced): one principal has credit for a single price and two calls pass the balance check together; the second `DebitAsync` throws `InsufficientCreditException`. The same throw hits the payer when a parallel debit spends the credit committed by `ApplyAsync` before `DebitAsync`. Impact: the loser gets HTTP 500. The designed result is 402 when the surface is ready and 503 when it is disabled or misconfigured. The ledger does not go negative. Fix: debit instead of check-then-debit, treat insufficient credit as the payment path, and commit the post-settle credit and debit in one transaction. Recurrence: a result type forces both outcomes, plus a test with credit for one call and two parallel calls.

Status: complete
