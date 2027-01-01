# RFC: Fiat / Stripe SaaS billing alongside TimeWarp.402

**Status:** decisions resolved 2027-01-01 and folded into Design regions plus child kitchens on this task. This file stays the debate record. The resolution section is the outcome. The option text above it is what the reviewers voted on.

**Host:** task 727. Locate this file with `find kanban -type f -path '*/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/rfc.md'` (exactly one match). The column is not part of the reference.
**Date:** 2027-01-01
**Routine:** `tw-rfc-ballot`

## Why this exists

Generated apps already let an agent pay per call, or buy a prepaid credit pack, over HTTP 402 (x402 and MPP). They have no way for a person or an organization to pay in fiat: no recurring plan, no hosted card checkout, no billing portal, no verified webhook, no refund hook.

Those two rails serve different buyers. An agent spends down a principal's credit balance. A human subscribes a company to a seat plan and sometimes buys the same credit pack with a card. The ledger that records the credit should be the one that already exists. The protocol library that speaks 402 should not grow a second payment company inside it.

Task 729 (opt-in multi-tenancy) is still an open RFC. This RFC names a subject slot that 729 can fill. It does not invent the organization aggregate.

## Out of scope

- Card numbers, CVC, or any raw PAN on an application server. Card entry stays on a Stripe-hosted page.
- A second fiat processor (Adyen, Braintree, Paddle).
- Double-entry general ledger, revenue recognition, or an ERP. Stripe Tax is a Checkout flag, not a tax engine we build.
- Replacing x402 or MPP. Agent payments stay on `TimeWarp.402`.
- Implementing the Stripe calls, the tables, or the pages in this task. Children do that.

## Evidence matrix

Verified in this worktree on 2027-01-01. Reviewers re-check any row they rely on.

| Claim | Path | What is there |
| --- | --- | --- |
| Protocol library, not a fiat product | `source/libraries/timewarp-402/timewarp-402.csproj` | `PackageId` `TimeWarp.402`. Description is x402 and MPP (challenge, verify, settle, credits). References identity plus `NBitcoin.Secp256k1` and `BouncyCastle.Cryptography`. No HTTP SDK for a card network. |
| Namespace is not the package id | `source/libraries/timewarp-402/overview.md` | Package `TimeWarp.402`, C# namespace `TimeWarp.X402`. Folders are navigation only. |
| Credit port is principal-keyed | `source/libraries/timewarp-402/ledger/i-credit-ledger.cs` | `CreditAsync(PrincipalId, decimal amount, string receiptId)`, `DebitAsync(..., string? operationId)`, `GetBalanceAsync`. Amounts are decimal major units. Receipt credits once. Debit fails closed, never goes negative, and a failed debit does not consume its operation id. Debit does not change `TrustTier`. |
| In-memory ledger is the package default | `source/libraries/timewarp-402/ledger/in-memory-credit-ledger.cs` | Process-local. The interface's Design says the template's `EfCreditLedger` is the durable one. |
| Settle credits and may promote | `source/libraries/timewarp-402/funding/settlement-funding-service.cs` | `ApplyAsync` resolves account-merge successors, then `CreditAsync`, then promotes Provisional or Keyed to `TrustTier.Funded`. Already Funded or Established is left. Quarantine and a missing principal still credit. Empty balance does not demote. |
| Free routes never call the gate | `source/libraries/timewarp-402/overview.md` | Disabled or misconfigured paid surface is HTTP 503, never 402. No merchant private keys in the package. |
| Host wires the demos | `source/container-apps/web/projects/web-server/web-server-payment-services.cs` | `TryAddSingleton<ICreditLedger, InMemoryCreditLedger>`. Postgres, when it ran first and has a connection, has already registered `EfCreditLedger`. Gates, facilitator, MPP, and NWC register here. No Stripe types. |
| Durable ledger is one SQL statement | `source/container-apps/web/platform/postgres/ef-credit-ledger-infrastructure.cs` | Receipt id is a global primary key. A replayed receipt does not add balance. Debit is conditional on balance and on the operation id. `PrincipalWriteGuard` follows a merged successor. |
| Balance row is one principal | `source/container-apps/web/platform/postgres/credit-balance-domain.cs` | `LedgerModel` generates the row. Balance is the same major unit as `ICreditLedger`. |
| Postgres replaces both stores | `source/container-apps/web/platform/postgres/postgres-db-module-server.cs` | Removes `ICreditLedger` and registers scoped `EfCreditLedger`. Same for `IPaymentReferenceStore`. |
| Merge moves credit only | `source/container-apps/web/platform/payment/credit-merge-step-application.cs` | `IAccountMergeStep`. Debits the source and credits the target with `mergeRequest.Key` as both operation id and receipt id. No plan, no customer, no organization. |
| Agentic checkout is not card checkout | `source/container-apps/web/features/agentic-checkout/digital-offer-catalog-application.cs` | Fixed catalog: a tip (credit 0) and `metered-api-credit-pack` ($1.00 major, 100 minor). Completion credits through `SettlementFundingService`. |
| Agentic receipt prefix | `source/container-apps/web/features/agentic-checkout/checkout-service-application.cs` | `SettleAsync` uses receipt id `checkout:` plus the facilitator transaction, or the session id when the transaction is blank. Payment is `PaymentGate`, which is x402/MPP. |
| Pack is proved against the ledger | `source/container-apps/web/features/agentic-checkout/credit-pack-checkout-tests.cs` | Bearer agent buys the pack on `/api/checkout/sessions`, UCP, and ACP. Asserts `ICreditLedger` balance. |
| No Stripe anywhere in the build | `Directory.Packages.props`, `source/`, `*.csproj` | No `Stripe.net`, no `Stripe-Signature`, no Newtonsoft.Json package reference. `TimeWarp.402` is platform pin 11 of 11 (`PackageVersion` through that id, `PlatformPinCount` in `tools/dev-cli/services/template-smoke/platform-pin-rules.cs`). |
| Libraries are not packed into the template | `.template.config/template.json` | The `(true)` exclude lists `source/libraries/timewarp-402/**` and `tests/libraries/timewarp-402-tests/**` beside identity and the analyzers. Generated apps take the NuGet. |
| Dual package switch | `Directory.Build.props`, `source/container-apps/web/projects/web-application/web-application.csproj` | `UseX402Packages` is true when `timewarp-402.csproj` is absent. The web app ProjectReferences the csproj otherwise and PackageReferences `TimeWarp.402` in package mode. |
| Bool template parameters | `.template.config/template.json` `symbols` | `api`, `grpc`, `web`, `yarp`, `postgres`. `templateRepository` is computed. No billing symbol. |
| Smoke list is not the power set | `tools/dev-cli/services/template-smoke/template-smoke-matrix.cs` | PR variants are SmokeDefault and SmokeNoPostgres (`--postgres false`). Nightly adds one flag off at a time plus SmokeNoApiNoGrpc and SmokeWebOnly. |
| Web host is not Native AOT | `source/libraries/timewarp-identity/timewarp-identity.csproj`, `tools/dev-cli/Directory.Build.props` | Identity sets trim and AOT analyzers and leaves `IsAotCompatible` off. `PublishAot` is the dev CLI, not web-server. |
| Multi-tenancy is not built | `kanban/to-do/729-rfc-opt-in-multi-tenancy-organizations-per-tenant-white-labeling/task.md` | Open RFC. Entra multi-org sign-in shares one data space. This RFC must not depend on an organization type that 729 has not accepted. |
| Stripe.net still pulls Newtonsoft | stripe-dotnet `src/Stripe.net/Stripe.net.csproj` on master, read 2027-01-01 | Version `53.3.0`. `PackageReference` `Newtonsoft.Json` `13.0.3`. `System.Configuration.ConfigurationManager` on net8.0, net9.0, and net10.0. Target frameworks `net8.0;net9.0;net10.0;netstandard2.0;net462`. No `IsAotCompatible`, no `net11.0`. |
| SDK release pins the API version | stripe-dotnet `CHANGELOG.md` | `53.0.0` (2026-09-30) pins API version `2026-09-30.endive`. Later patch versions can move that pin. This RFC does not claim the pin string inside `53.3.0`. |
| AOT spike is unfinished | stripe-dotnet issue 2967, maintainer note 2026-09-21 | Dropping Newtonsoft and generating a trim-safe serializer are still required before Native AOT. The csproj above still references Newtonsoft. |
| Webhook signature shape | Stripe docs, `Stripe-Signature` | Header `t=<unix seconds>,v1=<hex>` (extra `v1` during secret rotation). HMAC-SHA256 over the bytes of `timestamp + "." + raw body`, key is the endpoint secret. Stripe.net `EventUtility.DefaultTimeTolerance` is 300 seconds. |
| Missed events | Stripe docs, events API and webhook retries | Stripe retries a non-2xx delivery for up to 3 days. Retrieve Event and List Events return 30 days. A subscription retrieve by id is not capped at 30 days. |

## Objective invariants

These are not balloted. A resolution that breaks one is out of order.

1. **Hosted card entry.** Checkout and payment-method updates are Stripe-hosted Checkout and the Customer Billing Portal. The Blazor app redirects. It does not embed a card field, Payment Element, or PAN.
2. **Webhook authenticity.** The endpoint reads the raw body bytes and does not JSON-parse them first. It verifies `Stripe-Signature` with HMAC-SHA256 over the exact `t` substring, a dot, and those bytes. `t` is when that delivery was signed, not `event.created`. Comparison is `CryptographicOperations.FixedTimeEquals` on equal-length decoded bytes. Any one `v1` match succeeds. Every other comma-separated entry is ignored, so a sandbox `v0` or a later debug entry cannot fail a good `v1`. Each configured `whsec_` value is tried (current and previous). A missing, empty, or non-`whsec_` secret fails closed and is never the HMAC key. A timestamp outside 300 seconds of the host clock is a reject. A failed check is 400 and is not stored. The body size is capped before the hash. Logs say that the signature was rejected and do not include the body, the header, or `Authorization`. The secret key and the signing secret are configuration or `IProtectedSecretStore`, never a committed file and never a browser response. `pk_` is the only Stripe value that may reach the browser, and hosted Checkout does not require it.
3. **2xx means committed.** The handler returns 200 only after the inbox row and the projection are committed. A transient failure returns 5xx so Stripe retries. A bad signature is not stored as processed.
4. **`TimeWarp.402` stays the agent rail.** No Stripe type, package, or webhook enters `source/libraries/timewarp-402/`. Free and discovery routes still never call `PaymentGate`. Disabled payment config is still 503, not 402. Debit still does not demote `TrustTier`. Receipt ids stay globally unique. The agentic receipt prefix `checkout:` stays reserved for `CheckoutService.SettleAsync`.
5. **One grant per economic payment.** The ledger amount is the code catalog's major-unit credit times quantity, and only when the fetched snapshot is paid, `amount_paid` is positive, and the charged minor units match that catalog price for its currency. A one-time pack grants once, receipt id `stripe:cs:` plus the Checkout Session id, and only from that paid payment-mode session. A subscription credit price grants once, receipt id `stripe:in:` plus the Invoice id, and only from that paid invoice. The other event does not grant for that price, so a payment-mode invoice cannot double-credit the session. `charge.succeeded` and `payment_intent.succeeded` do not grant. A zero or unpaid snapshot does not call `CreditAsync`. The principal is the one the server stored when it created the session, not whoever opens the success URL.
6. **Major units on the ledger.** `ICreditLedger` amounts are the catalog's decimal major units. Stripe minor units are the price check, not the dividend of the grant. The agentic catalog already splits them: `metered-api-credit-pack` is `UnitAmountMinor` 100 and `CreditAmount` 1.00m. A universal divide-by-100 is not the rule.
7. **SmokeNoPostgres still builds.** Billing tables, the webhook route, and the Stripe client are absent when postgres is off. The in-memory credit ledger and the 402 demos stay.
8. **No new always-on platform pin for an opt-in product.** `PlatformPinCount` is 11 and stops at `TimeWarp.402`. A billing package is not added to that list unless a child makes the template reference it, and that child updates the count in the same change. This RFC does not.

## Decision 1 — Module and package boundary

### What was evaluated

`TimeWarp.402` is a packable protocol library: x402, MPP, NWC, a principal-keyed ledger port, and the settle-to-fund hook. The web host registers it and, behind postgres, replaces the ledger and the payment-reference store. Entitlements, plans, seats, and invoices do not exist.

Shared credit already has a home. `ICreditLedger.CreditAsync` is idempotent by receipt id. `SettlementFundingService.ApplyAsync` is the one path that both credits and promotes `TrustTier`. Agentic checkout already calls it. A fiat pack is another caller of that method, not a second ledger.

### Options

- **A. Put Stripe types inside `TimeWarp.402`.** One package to learn. The protocol library then references a card SDK or a card HTTP stack, and every 402 consumer compiles it. Breaks invariant 4.
- **B. A sibling packable library for billing ports, and a Stripe adapter project the template host does not reference.** `TimeWarp.402` stays x402/MPP. Credit grants stay `CreditAsync` / `ApplyAsync`. Plan entitlements are a new port beside the ledger, not a new method on it.
- **C. Keep billing inside `platform/payment` and `web-server` with no library.** Fastest local path. The host project that already references NWC and the facilitator also takes Stripe, and a second host cannot reuse the ports. `SmokeNoPostgres` compiles whatever is not behind `#if postgres`.

### Author lean

**B.**

`source/libraries/timewarp-billing/` holds the subject, the entitlement snapshot, the subscription statuses, the access policy, and the grant-key rules. It does not reference Stripe, EF, ASP.NET, or `TimeWarp.402`. The web host already references `TimeWarp.402` and calls the ledger. The billing library does not need to.

`source/libraries/timewarp-billing-stripe/` is the only project that speaks Stripe. The template host does not reference it until Decision 6 turns it on. `TimeWarp.402` does not reference either project.

The shared abstraction is the existing ledger, not a new wallet interface. Entitlement reads are `IEntitlementReader` in the billing library. `MeteredCapabilityGate` keeps debiting credits and does not learn plans.

## Decision 2 — Stripe.net versus a typed HTTP client

### What was evaluated

The calls we need are small: create a Checkout Session, create a Billing Portal session, retrieve a Checkout Session, retrieve a Subscription, retrieve a Customer, retrieve an Invoice, create a Refund only if a child actually issues one (the portal and Dashboard can refund without us), parse a signed event, and list events or invoices for reconcile.

Stripe's v1 API for those resources is `application/x-www-form-urlencoded` with bracket keys (`line_items[0][price]`), not a single JSON document. Webhook bodies are JSON. The `Stripe-Version` header pins the account's API version per request. Events come back in the API version they were created with.

`Stripe.net` 53.3.0 (master csproj, 2027-01-01) still package-references `Newtonsoft.Json` 13.0.3 and `System.Configuration.ConfigurationManager`. Its targets stop at `net10.0`. Issue 2967 records that Native AOT is not done. This repo has no Newtonsoft reference. Web-server is not `PublishAot`. Identity turns AOT analyzers on and leaves `IsAotCompatible` off, so a trim-hostile dependency is a real constraint for a library that follows identity's analyzer bar, and it is not a current web publish mode.

`EventUtility` already verifies the HMAC, the 300 second tolerance, and secret rotation, and it can mint a signature header for tests. A hand-rolled verifier is on the order of one type. The form encoder and the resource parsers are the large part.

### Options

- **A. `Stripe.net`, referenced only from `timewarp-billing-stripe`.** The default host and `TimeWarp.402` stay free of it. Opted-in apps take Newtonsoft and ConfigurationManager. API version moves when the package moves.
- **B. A typed `HttpClient` in that same adapter.** Form-encode the v1 writes we send. Source-generate `System.Text.Json` for the webhook and the snapshot fields we project. HMAC verifier is ours. `Stripe-Version` is one constant. No `Stripe.net`.
- **C. `Stripe.net` inside `TimeWarp.402` or `web-server` directly.** Every generated app, including SmokeNoPostgres, restores Newtonsoft. Breaks invariants 4 and 7.

### Author lean

**B.**

The adapter surface is an interface the host calls (`create checkout`, `create portal`, `fetch session`, `fetch subscription`, `fetch invoice`, `list events since`, `list invoices for customer`). Tests pass a stub `HttpMessageHandler`. Signature tests use fixed vectors: tampered body, stale timestamp, second `v1`, empty secret.

The form encoder writes only the keys each method sets. A field the method cannot represent fails the call. It does not drop the field and send the rest. Unknown JSON fields on a snapshot are ignored. A missing field we require fails the projection and returns 5xx so Stripe retries.

`Stripe.net` stays available as a later replacement of that interface if the form surface outgrows the adapter. It is not the first dependency. Option A is the dissent this ballot should pressure-test: the SDK's form encoder is mature, and Newtonsoft would sit only in apps that opt in.

## Decision 3 — Entitlement, subscription, and the credit ledger

### What was evaluated

Features today learn "can this principal spend" from `ICreditLedger` and, separately, from `TrustTier`. There is no plan. Account merge (`CreditMergeStep`) moves the balance and uses the merge key as the idempotency key. `EfCreditLedger` follows the successor principal on a late credit. Task 729 has not defined an organization type. RFC 724's ownership example is not a billing subject.

A subscription and a credit balance answer different questions. The plan says which product features are on. The balance says how much metered spend is left. Stuffing both into `ICreditLedger` forces every 402 caller to know about seats.

### Options

- **A. Extend `ICreditLedger` with plan methods and change its key to a billing subject now.** One store. Breaks the principal key the merge step, the SQL, and the metered gate already use. Blocks on 729 for the organization half of the key.
- **B. Leave the ledger principal-keyed. Add an entitlement snapshot keyed by a subject that is a `PrincipalId` plus a nullable organization id.** Fiat packs call `SettlementFundingService.ApplyAsync`. Metered 402 is unchanged. Organization id stays null until 729 lands a real aggregate. Features call `IEntitlementReader` for plans and the ledger for credits.
- **C. One wallet that spends subscription allowance before credits, inside `MeteredCapabilityGate`.** The agent gate learns fiat plans. Every 402 app takes a billing policy even when billing is off.

### Author lean

**B.**

`BillingSubject` is `(PrincipalId PrincipalId, Guid? OrganizationId)`. The billing library defines it. `OrganizationId` null means "this principal, no tenant." Credit grants always use `PrincipalId` and the existing ledger. An organization-pooled credit balance is deferred, not implemented by overloading the ledger key.

Entitlement is a snapshot the projection writes: Stripe customer id, subscription id, price id, quantity, status, current period end, cancel-at-period-end. `IEntitlementReader.ReadAsync(BillingSubject)` returns that snapshot plus the feature set from a **code catalog** (`price id` → plan → feature keys). Stripe metadata is not the feature store. A missing row is "no plan," not an exception.

`IBillingAccessPolicy.Allows(status, featureKey)` is the hook. Default policy: `trialing` and `active` allow, `past_due` allows, `incomplete`, `incomplete_expired`, `unpaid`, `canceled`, and `paused` deny. A product replaces the policy. It does not fork the projection.

Seat assignment (which member occupies a quantity) waits for 729. Until then quantity is stored and the checkout principal is the only subject.

Merge, as a sibling of `CreditMergeStep`, not a change to it:

- Credits move as they do today.
- If only the source has a non-canceled subscription, the local row's principal id becomes the target and the Stripe customer metadata is updated to the target principal.
- If both have a non-canceled subscription, write a conflict row, move neither subscription, and still move credits. Do not merge Stripe customers automatically.

Refund of a credit pack debits `min(balance, unclawed grant)` with operation id `stripe:refund:` plus the Refund id. A shortfall is a row, not a negative balance and not a thrown webhook. `TrustTier` is unchanged. `DebitAsync` still throws when the amount is larger than the balance, and a failed debit does not consume its operation id, so the host reads the balance, debits what remains, and retries on the race.

## Decision 4 — Webhook idempotency, order, and drift

### What was evaluated

Stripe does not promise delivery order. `checkout.session.completed`, `customer.subscription.updated`, and `invoice.paid` race each other and race the browser return. A state machine that rejects an "illegal" transition sticks. The browser return is a hint the signed-in user came back. It is not authenticity: anyone can open the success URL.

Stripe retries failed deliveries for 3 days. The events API keeps payloads for 30 days. `GET /v1/subscriptions/{id}` and `GET /v1/invoices/{id}` are not in that window. List Events can filter `delivery_success=false`.

The ledger already treats a repeated receipt as a no-op. The projection needs the same posture for a repeated event, and a stronger posture for an old event that arrives after a new one.

### Options

- **A. An ordered state machine.** Apply an event only when its type is a legal successor of the stored status. Buffer anything else. Deadlocks when an event is skipped or when the snapshot has already moved on.
- **B. Dedupe the event id, then project from a fresh resource snapshot, with a per-resource watermark.** The event is a wake-up. The snapshot is the state. Side effects key off receipt ids, not off event ids alone.
- **C. Trust the success redirect and treat the webhook as best-effort.** The redirect can be spoofed, refreshed, or never hit. Missed `invoice.paid` never grants.

### Author lean

**B.**

Pipeline, one transaction at the end:

1. Verify the signature (invariant 2). Reject before the inbox.
2. Insert the event id. A unique conflict commits nothing else and returns 200. The row stores `created`, type, and the resource id.
3. Take a row lock (or a Postgres advisory lock) on the resource id.
4. If `event.created` is older than the stored watermark for that resource, mark the event ignored, commit, return 200. Do not run side effects from the skipped payload.
5. Fetch the snapshot with the adapter (Checkout Session, Subscription, or Invoice, chosen by event type).
6. Upsert the projection from the snapshot. Set the watermark to `event.created`.
7. Apply grant or clawback rules from the snapshot (invariant 5, Decision 3), inside the same transaction. Receipt and refund operation ids make a retry a no-op.

The success URL may call the same steps 5–7 for that session id, without inserting a fake event. The later webhook sees the receipt already used and the watermark already set when its `created` is older. When its `created` is newer it refetches. Either way the grant happens once.

Two workers cannot write an older snapshot over a newer one: the lock is held across the fetch and the upsert, and the watermark check is repeated after the lock.

Reconcile, only when billing is on and postgres is on:

- A periodic pass lists events with `delivery_success=false` for the types we handle and runs the same pipeline. That covers Stripe's 3-day retry gap inside the 30-day API window.
- The same pass retrieves every locally stored subscription id and every customer invoice the catalog marks as a credit pack. Those retrieves are how a host that was down longer than 30 days heals. Event replay alone cannot.
- An operator command runs that pass for one subject or for all local rows. It is not a loop on the web request.

`ASPNETCORE_ENVIRONMENT` is not a reason to skip verification. A development endpoint uses a different secret, still verified. `stripe listen` is not the pipeline.

## Decision 5 — Trials, dunning, refunds, parent-child, Connect

### What was evaluated

Stripe already has the subscription statuses (`incomplete`, `incomplete_expired`, `trialing`, `active`, `past_due`, `canceled`, `unpaid`, `paused`) and a hosted portal that changes plan, payment method, invoices, and cancellation. Rebuilding those screens duplicates the portal and pulls card updates back toward our origin.

Parent-pays-for-children needs an organization and members. Task 729 is the organization RFC and it is not accepted. Stripe Connect (connected accounts, `Stripe-Account`, application fees, destination charges) is a platform marketplace, not a single-account SaaS app. The task asks for a seam that does not complicate the single-account case.

### Options

- **A. Model trials, grace, and refunds as our own state machine, and implement Connect and parent accounts in the first wave.** Full product. Invents states Stripe already reports, and builds marketplace payouts no current app has.
- **B. Store Stripe's status on the snapshot. Policy is a replaceable hook. Portal does the self-service mutations. Connect and parent-child are seams with no behavior.**
- **C. Treat `past_due` as immediately canceled, and skip the portal (build our own plan-change forms).** Faster dunning, more PCI-adjacent UI, and a second writer racing webhooks.

### Author lean

**B.**

Lifecycle rows store the Stripe status string mapped onto the enum above. Unknown future statuses fail closed (deny) and log. They do not get silently treated as `active`.

Trials are Stripe `trial_end` on the Checkout subscription. `trialing` follows the default access policy (allowed). A trial does not grant credit unless the price is in the credit catalog and an invoice is `paid`. A trial invoice at amount 0 does not grant.

`past_due` stays entitled under the default policy while Stripe retries the invoice. The product that wants a harder cutoff replaces `IBillingAccessPolicy`. We do not run a second dunning clock.

Refunds and guarantee windows:

- The portal or Dashboard issues the refund. We do not require a local "refund" button in the first wave.
- `charge.refunded` wakes the pipeline. Clawback follows Decision 3. Subscription access follows the subscription snapshot after the refund, not a local "revoked" bit.
- A guarantee window is policy on top of that: `IRefundEffect` can deny features for a named price id after a refund event even when the snapshot is still `active` (a partial refund). The default effect only clawbacks unspent credit. It does not demote `TrustTier`.

Parent-child: `BillingSubject.OrganizationId` is the seam. No parent customer, no invoice item roll-up, no "parent pays" Checkout until 729 has an organization aggregate and a membership list. The first wave must not add a `tenants` table to satisfy billing.

Connect: the adapter's request type has an optional account id that is empty in the first wave. Empty means the platform secret only, no `Stripe-Account` header. No onboarding, no application fee, no destination charge. Domain types do not mention Connect.

## Decision 6 — Template symbol, SmokeNoPostgres, and tests

### What was evaluated

Bool parameters today are `api`, `grpc`, `web`, `yarp`, and `postgres`. The smoke matrix is a hand-written list, not the power set (`template-smoke-matrix.cs`). Adding a parameter does nothing to CI until that list grows. `#if` flags are compile constants written into csproj `DefineConstants`, and `<!--#if (postgres) -->` guards package references. Libraries under `source/libraries/` are excluded from the template pack and restored as NuGet via `UseX402Packages`-style switches.

Billing without postgres cannot keep a webhook inbox or a subscription row across a restart. Invariant 7 already keeps that code out of SmokeNoPostgres.

`stripe listen` needs a Stripe account, a secret, and a network. CI does not have those. A signature vector and a stub HTTP handler do not need them.

### Options

- **A. A `billing` parameter, default false.** Sources and the Stripe package reference are excluded when `!billing || !postgres`. Add one nightly variant, SmokeBilling (defaults plus `--billing true`, postgres left on). Do not add `billing` to the other matrix rows. PR smoke stays SmokeDefault and SmokeNoPostgres. Tests are offline Jaribu vectors. `stripe listen` is a developer note.
- **B. No new symbol. Compile the billing module into every postgres app, configuration-off until secrets exist.** Every postgres app restores the Stripe client. SmokeDefault compiles it. SmokeNoPostgres stays clean only if every billing file is behind `#if postgres`.
- **C. No symbol and no template source.** A hand-added project reference. Easy to wire without the postgres exclusion and without a smoke variant.

### Author lean

**A.**

Default false means today's generated apps and both PR smoke apps gain no routes, no secrets, and no Stripe package. `billing` true with `postgres` false excludes the billing sources (the symbol description says the flag is a no-op without postgres). The host feature folder is template-excluded, not sprinkled `#if billing` through `program.cs`. The csproj reference is a `<!--#if (billing) -->` block, and that block is also inside the postgres-on tree.

SmokeBilling is the one build that proves the flag on. It is nightly, with the other extra variants, not on the PR gate. The child that adds the symbol adds that one row and no others.

Jaribu, no network:

- HMAC vectors for the verifier.
- Checkout create: assert the form body, the `Stripe-Version` header, and the `Idempotency-Key`.
- Signed fixture event plus a stub snapshot: one projection write, one credit grant, a second delivery that does not grant again, an older event that does not roll the watermark back.
- Refund fixture: clawback capped at the balance, shortfall row, `TrustTier` unchanged.

`stripe listen` may be mentioned in the developer guide the child writes. It is not a test dependency and not an Aspire AppHost resource.

## Reviewer opinions

Independent ballots. The author did not rewrite them. The same text is in the sidecar next to this file.

### grok-architecture — 2027-01-01
**Overall:** The six leans are the right letters. Three mechanisms inside them are not: grant amount as a minor-unit conversion, `event.created` as an order key, and a signature parser that only knows `t` and `v1`.
**Decision 1 (module boundary):** B — `TimeWarp.402` is a protocol library (`PackageId` `TimeWarp.402`, namespace `TimeWarp.X402`, no card SDK in `timewarp-402.csproj`). Putting Stripe there is option A and breaks invariant 4. Option C leaves the host that already registers NWC, the facilitator, and `PaymentGate` (`web-server-payment-services.cs`) holding Stripe, and `SmokeNoPostgres` compiles every file not under `#if postgres`. A policy assembly that references neither Stripe, EF, ASP.NET, nor `TimeWarp.402`, plus one adapter project the host references only when Decision 6 turns it on, is the same exclusion already used for 402. It is not justified by a hypothetical second product. The host, not the policy library, calls `SettlementFundingService.ApplyAsync`. Package ids must not contain a `PlatformPinIncludeFragments` fragment (`TimeWarp.402`, `TimeWarp.Identity`, `TimeWarp.Foundation.`, `TimeWarp.Modules`, or the analyzer id properties), or invariant 8 is broken by accident.
**Decision 2 (stripe client):** B — Option A’s “the pin moves when the package moves” is already true inside 53.x. `CHANGELOG.md` on master: `53.0.0` (2026-09-30) pins `2026-09-30.endive`; `53.1.0` pins `2026-10-28.endive`; `53.2.0` pins `2026-11-18.endive`; `53.3.0` (2026-12-17) pins `2026-12-16.endive`. The RFC’s refusal to claim the pin inside `53.3.0` is correct, and it is the reason not to take the SDK first. `Stripe.net.csproj` at `53.3.0` still references `Newtonsoft.Json` 13.0.3, targets `net8.0;net9.0;net10.0;netstandard2.0;net462` (no `net11.0`, no `IsAotCompatible`), and references `System.Configuration.ConfigurationManager` on net8.0, net9.0, net10.0, and also netstandard2.0. This repo has no `Newtonsoft` or `Stripe.net` reference. Issue 2967, jar-stripe on 2026-09-21, still requires dropping Newtonsoft and a trim-safe serializer. Web-server is not `PublishAot` (`PublishAot` is `tools/dev-cli/Directory.Build.props`); identity turns `EnableTrimAnalyzer` and `EnableAotAnalyzer` on and leaves `IsAotCompatible` off. That is a real bar if the adapter copies it, and it is not today’s web publish mode. Own the HMAC and one `Stripe-Version` constant. Keep the form writer a closed set of methods that fails rather than dropping a field. `Stripe.net` stays the replacement if that set outgrows the adapter. Option C breaks invariants 4 and 7.
**Decision 3 (entitlement model):** B, with the grant taken from a code catalog — Do not extend `ICreditLedger` and do not teach `MeteredCapabilityGate` about plans. The gate debits a principal and otherwise calls `PaymentGate` (`metered-capability-gate.cs`). `BillingSubject` as `(PrincipalId, Guid? OrganizationId)` with null meaning “no tenant” matches task 729, which is still an open RFC and has not accepted an organization type. Fiat grants go through `SettlementFundingService.ApplyAsync`, which already resolves merge successors and then credits. The amount is not “Stripe minor units converted at the boundary.” `DigitalOfferCatalog` sells `metered-api-credit-pack` at `UnitAmountMinor` 100 and `CreditAmount` 1.00m; the design comment says that $1.00 pays for ten $0.10 calls. Dividing by 100 matches this one SKU and no other (a $29 seat that grants 1000 credits, a quantity above 1, a 100% coupon, JPY). `CreditAsync` must receive the catalog’s major-unit `CreditAmount` times quantity, and only when the fetched session or invoice is actually paid and `amount_total` matches the catalog price. A zero amount does not grant. That is the same rule the RFC already states for a $0 trial invoice, applied to every grant. Invariant 6 should say the boundary converts only to compare money, never to choose the ledger amount. Refunds call `DebitAsync`, which does not follow a merged successor: `EfCreditLedger.DebitAsync` uses `PrincipalWriteGuard` without a redirect, and a merged principal throws `MergedAccountException` (`principal-write-guard-infrastructure.cs`). `GetBalanceAsync` reads the id it is given. The host must resolve the survivor the way `ApplyAsync` does before the read-and-debit. Re-key a subscription row only when the target has no entitlement row at all; a canceled row is still a primary key. “Non-canceled” has to be an explicit set (`trialing`, `active`, `past_due`, `paused`), not `status != canceled`. The Stripe customer-metadata write is outside the ledger transaction and needs the webhook’s retry, not a best-effort call. A shortfall row is an audit record, not a silent debit against a later pack. A card pack credits the checkout principal only. It does not fund a different agent principal. The agentic pack credits the bearer agent, and only after `PaymentGate` (`checkout-service-application.cs`).
**Decision 4 (webhook convergence):** B — An ordered state machine deadlocks, and the success URL is not authenticity. Dedupe on the event id, then project from a resource fetched with the pinned `Stripe-Version`. List Events renders each event in the API version it was created with (`docs.stripe.com/api/events/list`), so parsing `data.object` with today’s shapes is the trap the refetch avoids. Side effects are a function of that snapshot (paid, void, amount refunded), not of the event name. Stripe’s webhook guide says snapshot `created` is in seconds, distinct events can share it, and `created` must not be used to decide order or whether the event was processed. A per-resource watermark may skip writing an older snapshot over a newer one. It must not be the only record of a grant: skipping `invoice.paid` because a later `invoice.updated` or `invoice.voided` on the same invoice moved the watermark drops the grant unless the later snapshot still implies it. Compare with older-than, not less-or-equal, so a same-second event still refetches. The success return runs the fetch and the receipt-keyed grant and does not write a watermark. It has no `event.created`; `UtcNow` would make the real event look stale. Do not hold the row lock across the Stripe HTTP call. Fetch outside, lock, re-check, and refetch if the watermark moved. Stripe treats a slow handler as a failed delivery and tells you to return 2xx before the slow work. Invariant 3 still wins for the commit: 200 only after the inbox row and the projection commit, one transaction, so a unique conflict means the side effects committed. A fetch failure rolls the event id back and returns 5xx. Signature `t` is not `event.created`. Docs: `t` is when this delivery was signed, a retry mints a new `t` and a new `v1`, and `t` is only for the 300-second check. The header also carries sandbox `v0` and unsigned `secret`, `destination`, and `payload` debug entries. Only a `v1` HMAC authenticates. The parser keeps `t` and every `v1`, ignores every other entry, and must not require a fixed count or order. Invariant 2 as written (“`t` and `v1`, extra `v1` during rotation”) rejects current sandbox and debug headers. `EventUtility.DefaultTimeTolerance` is 300, matching the five-minute doc. Live retries last up to three days; sandbox retries are three attempts over a few hours, which the evidence row does not say. `delivery_success=false` means pending or failed for at least one endpoint on the account, not “our endpoint missed it.” The pass is still right because it is idempotent. Retrieve Event and List Events are both limited to 30 days. `GET /v1/subscriptions/{id}` has no such window.
**Decision 5 (lifecycle and connect seam):** B — Store the Stripe status string, fail closed on an unknown value, and let `IBillingAccessPolicy` decide. Default `past_due` remains entitled so this app does not run a second dunning clock. The portal does plan, card, invoice, and cancel changes. No card field. Connect is an empty optional account id that sends no `Stripe-Account` header and does not appear on domain types. `BillingSubject.OrganizationId` is the parent-child seam, and the first wave adds no `tenants` table and no parent customer. `charge.refunded` is not in Decision 2’s method list (session, subscription, invoice). Clawback needs a charge or refund fetch, or `refund.created`, whose object is the Refund. A voided or uncollectible invoice has to claw back from the invoice snapshot, or the watermark skip in Decision 4 loses it. `IRefundEffect` defaulting to credit clawback only, with no `TrustTier` change, matches `SettlementFundingService`: debit does not demote.
**Decision 6 (template flag and tests):** A, plus the feed and the off-diagonal exclusion — Bool symbols today are `api`, `grpc`, `web`, `yarp`, `postgres`. `templateRepository` is computed. `PullRequestVariants` are SmokeDefault and SmokeNoPostgres (`--postgres false`). The nightly matrix adds one flag off at a time plus SmokeNoApiNoGrpc and SmokeWebOnly. It is not the power set. A default-false `billing` symbol, sources excluded when `!billing || !postgres`, one nightly SmokeBilling row, and PR smoke left alone, is the right shape. Offline Jaribu vectors, no `stripe listen` in CI. Two holes: `TemplateSmokeMatrix.PlatformPackageProjects` packs `timewarp-402.csproj` because generated apps restore the NuGet and the template excludes `source/libraries/timewarp-402/**`. The same list has to pack the billing projects, or SmokeBilling cannot restore. Central package management needs `PackageVersion` lines that `PlatformPinRules` does not count (`PlatformPinCount` is 11, and the eleventh include is `TimeWarp.402`). `IsPackable` projects under `source/` are already what `release-packages.cs` ships, so a new library is packed without joining the platform pin list. SmokeBilling leaves postgres on, and SmokeNoPostgres leaves billing at its default, so nothing builds `--billing true --postgres false`. That combination is the one that breaks invariant 7 if the exclude condition is wrong. Add a generate or build check for it. Do not add `billing` to the other matrix rows.
**Anything the author missed:** The grant rule, the signature grammar, and the watermark are specified tightly and still wrong in the ways above. Also: a card checkout does not land on the agent principal the agentic pack uses, and the RFC’s “same credit pack” sentence will be read that way unless v1 says so. `CreditMergeStep` already spends `mergeRequest.Key` as both the debit operation id and the credit receipt id; the `stripe:` prefixes stay out of that key space only if merge keys are not caller-chosen strings. `PrincipalWriteGuard` follows a successor on credit only. The in-memory ledger’s Design still wishes receipts were keyed by `(principal, receiptId)`; both stores are global, and the EF `ON CONFLICT ("ReceiptId")` claim is the one that matches the code. Postgres registers nothing when the flag is on and no connection string is present (`postgres-db-module-server.cs`), so “replaces both stores” is the connection-present path. `TrustTier` is `None`, `Provisional`, `Keyed`, `Funded`, `Established`; `ApplyAsync` promotes every non-quarantined tier strictly below `Funded`, including `None`, not only Provisional and Keyed. `IProtectedSecretStore` is a real port (`protected-secret-store-application.cs`), and the webhook secret can name it.
**Claims checked:**
- `source/libraries/timewarp-402/timewarp-402.csproj` — held. `PackageId` `TimeWarp.402`, description is x402 and MPP, references identity plus `NBitcoin.Secp256k1` and `BouncyCastle.Cryptography`. No card SDK.
- `source/libraries/timewarp-402/overview.md` — held. Namespace `TimeWarp.X402`, folders are navigation, free routes never call the gate, disabled or misconfigured is 503 never 402, no merchant private keys.
- `source/libraries/timewarp-402/ledger/i-credit-ledger.cs` — held. Principal-keyed `CreditAsync` / `DebitAsync` / `GetBalanceAsync`, decimal major units, receipt once, debit fails closed and does not burn a failed operation id, debit does not demote `TrustTier`.
- `source/libraries/timewarp-402/ledger/in-memory-credit-ledger.cs` — held that it is process-local. Its Design’s “(principal, receiptId)” wish is not what the code does: `AppliedReceipts` is global. The durable-ledger sentence lives on the interface, which is what the RFC says.
- `source/libraries/timewarp-402/funding/settlement-funding-service.cs` — held. Successor resolve, then credit, then promote below Funded. Quarantine and a missing principal still credit. Funded and Established are left. Empty balance is not a demotion. The code also promotes `TrustTier.None`.
- `source/libraries/timewarp-402/gate/metered-capability-gate.cs` — held. Credit debit or `PaymentGate`, then `ApplyAsync`. No plan type. Free routes never call it.
- `source/container-apps/web/projects/web-server/web-server-payment-services.cs` — held. `TryAddSingleton<ICreditLedger, InMemoryCreditLedger>`. Postgres, if it ran first with a connection, has already registered `EfCreditLedger`. No Stripe type.
- `source/container-apps/web/platform/postgres/ef-credit-ledger-infrastructure.cs` — held for a global `ReceiptId` primary key, replay no-op, and a conditional debit. “One SQL statement” is the CTE, not the whole method: the guard `SELECT`s first, and a miss falls through to a read. “Follows a merged successor” held for credit (redirect) and failed for debit (throws `MergedAccountException`).
- `source/container-apps/web/platform/postgres/principal-write-guard-infrastructure.cs` — redirect is optional; null redirect throws.
- `source/container-apps/web/platform/postgres/credit-balance-domain.cs` — held. One principal, `LedgerModel`, major units.
- `source/container-apps/web/platform/postgres/postgres-db-module-server.cs` — held only when a connection string exists. Then it removes `ICreditLedger` and `IPaymentReferenceStore` and registers the scoped EF stores. No connection registers nothing.
- `source/container-apps/web/platform/payment/credit-merge-step-application.cs` — held. `IAccountMergeStep`. Debits the source and credits the target with `mergeRequest.Key` for both ids, and only when the balance is positive. No plan, customer, or organization.
- `source/container-apps/web/features/agentic-checkout/digital-offer-catalog-application.cs` — held, with the reading made precise. Tip credit is 0 (`UnitAmountMinor` 10). The pack is `UnitAmountMinor` 100 and `CreditAmount` 1.00m, not 100 credits.
- `source/container-apps/web/features/agentic-checkout/checkout-service-application.cs` — held. `PaymentGate`, then receipt `checkout:` plus the facilitator transaction, or `CheckoutSessionId` when the transaction is blank.
- `source/container-apps/web/features/agentic-checkout/credit-pack-checkout-tests.cs` — held. Bearer agent on `/api/checkout/sessions`, UCP, and ACP, asserting `ICreditLedger`.
- `Directory.Packages.props` — held. Eleven platform pins, `TimeWarp.Foundation.Domain` through `TimeWarp.402`. No Stripe, no Newtonsoft. `TimeWarp.Multiavatar` is the next line and is not a platform pin.
- `tools/dev-cli/services/template-smoke/platform-pin-rules.cs` — held. `PlatformPinCount` is 11. Fragments end at `TimeWarp.402`.
- `.template.config/template.json` — held. The `(true)` exclude lists `source/libraries/timewarp-402/**` and `tests/libraries/timewarp-402-tests/**`. Symbols are the five bools plus computed `templateRepository`. No billing symbol.
- `Directory.Build.props` and `source/container-apps/web/projects/web-application/web-application.csproj` — held. `UseX402Packages` is true when `timewarp-402.csproj` is absent. The web app project-references the csproj otherwise and package-references `TimeWarp.402` in package mode.
- `tools/dev-cli/services/template-smoke/template-smoke-matrix.cs` — held. PR pair and nightly one-flag-off list match the RFC. Not the power set.
- `source/libraries/timewarp-identity/timewarp-identity.csproj` and `tools/dev-cli/Directory.Build.props` — held. Trim and AOT analyzers on, `IsAotCompatible` left off. `PublishAot` is the dev CLI. No `PublishAot` on web-server.
- `kanban/to-do/729-rfc-opt-in-multi-tenancy-organizations-per-tenant-white-labeling/task.md` — held. Open RFC. Entra multi-org sign-in is described as one shared data space. No accepted organization aggregate. I did not re-read RFC 724; 729’s task says 724’s example is `Tenant` owning `Orders`.
- `source/libraries/timewarp-identity/principals/trust-tier.cs` — `None` through `Established`. Debit does not demote, as the RFC says. Promotion is wider than “Provisional or Keyed.”
- `tools/dev-cli/services/release-packages.cs` — packable set is every `IsPackable` csproj under `source/`. The RFC does not mention it. A billing library is packed without becoming platform pin 12, and it still needs a non-pin `PackageVersion` and a smoke feed entry.
- Grep of `*.cs`, `*.csproj`, `*.props`, and `*.json` for `Stripe.net`, `Stripe-Signature`, and `Newtonsoft` — no hits. Held.
- stripe-dotnet `src/Stripe.net/Stripe.net.csproj` on master, read 2027-01-01 — held, plus ConfigurationManager on netstandard2.0.
- stripe-dotnet `CHANGELOG.md` — the `53.0.0` sentence held, and later 53.x releases did move the pin, including `53.3.0` to `2026-12-16.endive`.
- stripe-dotnet issue 2967, jar-stripe 2026-09-21 — held. Newtonsoft is still in the csproj.
- `EventUtility.DefaultTimeTolerance` — held at 300 (`EventUtility.cs` on master).
- Stripe docs, signature and retries — the HMAC, the dot concatenation, constant-time `v1`, 300 seconds, live retries up to 3 days, and the 30-day event window all held. The evidence row omits `v0`, debug entries, “`t` is not `event.created`,” the sandbox’s shorter retry, and the doc’s ban on using `created` as an order key.
- `GET /v1/subscriptions/{id}` — held. The retrieve page has no 30-day cap. I did not open invoice retrieve.

### grok-payments — 2027-01-01
**Overall:** B/B/B/B/B/A is the right shape (A and C on every decision widen PCI scope or put Stripe in the 402 rail), but the lean still loses a paid grant, double-grants one card payment, and drops a refund after merge.
**Decision 1 (module boundary):** B — `TimeWarp.402` is the agent rail (`PackageId` `TimeWarp.402`, namespace `TimeWarp.X402`, no card SDK). Stripe types there (A) or in `web-server` unconditionally (C) compile a card stack into every 402 consumer and into SmokeNoPostgres. Ports stay in `timewarp-billing` with no reference to Stripe, EF, ASP.NET, or `TimeWarp.402`. Only `timewarp-billing-stripe` speaks HTTP, and the template host references it only when Decision 6 is on. The host is the only composer: it turns a billing grant decision into `SettlementFundingService.ApplyAsync` or `ICreditLedger.DebitAsync`. The billing library must not grow a second ledger.
**Decision 2 (stripe client):** B, refined — A typed client is acceptable only as a closed allowlist, not as a general Stripe SDK. `Stripe.net` 53.x (A) does not fix the grant bugs below; it adds Newtonsoft and an API version that moves with the package. C breaks invariants 4 and 7. The refinement is mandatory: the verifier is a pure function of the raw body bytes, the `Stripe-Signature` header, the current and previous `whsec_` values, and the clock. Sign `timestamp + "." + body` with HMAC-SHA256 using the exact `t` substring. Accept if any `v1` matches; reject if none do. Compare with `CryptographicOperations.FixedTimeEquals` on equal-length decoded bytes, not string equality. A missing, empty, or non-`whsec_` secret fails closed and is never used as an HMAC key. Do not JSON-parse before the check. Cap the body before hashing. Log only "signature rejected" — never the body, the header, or `Authorization`. The client base address is the constant `https://api.stripe.com`, redirects are off, and the secret key is not sent to any other host. `livemode` on the event and on the fetched snapshot must match the key (`sk_live_` vs `sk_test_`). Form posts send only keys that method sets, with encoded values, an explicit `Stripe-Version`, and a stable `Idempotency-Key`. No encoder method can represent a PAN, CVC, or `card[number]`.
**Decision 3 (entitlement model):** B, refined — Keep `ICreditLedger` principal-keyed. A and C force plans into the metered gate. `BillingSubject` with a null organization id is the right 729 seam. The lean's clawback does not match the ledger that will run it. `DebitAsync` throws `ArgumentOutOfRangeException` when `amount <= 0`, throws `InsufficientCreditException` without consuming the operation id when the balance is short, and on success consumes `stripe:refund:` plus the Refund id forever. The return value does not say whether this call moved money or how much a prior call moved, and the interface has no applied-amount lookup. `CreditAsync` follows a merged successor; `DebitAsync` does not — `PrincipalWriteGuard` throws `MergedAccountException` unless the caller passes `redirect`, and only the credit path does. `GetBalanceAsync` does not follow either, so after `CreditMergeStep` the source balance is 0 and a naive `min(balance, unclawed)` is 0. Calling `DebitAsync(0)` throws, the shortfall row is never written, and Stripe retries until the 3-day cap. Both ledger methods commit on their own inside `PostgresSave.ExecuteAsync` unless the caller already set `PostgresDbContext.Database.CurrentTransaction`. A shortfall row on another transaction can roll back after the debit has committed, and the retry is then a no-op, so the remainder is forgotten. Clawback must: resolve the survivor the way `CreditAsync` does; debit only a positive `min(balance, remaining unclawed for this Refund id)` inside the same transaction as the inbox, the projection, and the shortfall; treat amount 0 as a shortfall write, not a debit; key that debit on the Refund id, not the charge id. A partial refund claws that refund's share of the original grant, not `min(balance, entire grant)`. The credit decimal comes from the code catalog (price id → major-unit credit), which is what agentic checkout already does with `CreditAmount`. Stripe minor units are a gate (currency USD, `amount_paid > 0`, quantity within the server max, amount consistent with the catalog price), not the argument to `CreditAsync`. A 100% coupon or a $0 trial must 200 without calling `CreditAsync`. `ApplyAsync` still promotes Provisional or Keyed to Funded and still credits a quarantined principal; a refund must not demote (that part of the lean matches the ledger). Quarantine does not block `DebitAsync`, so a hold does not stop the new balance from being spent. While a shortfall or an open dispute exists, refuse another fiat pack for that principal. That check stays in the billing host, not in `MeteredCapabilityGate`.
**Decision 4 (webhook convergence):** B, refined — C trusts a spoofable redirect. A deadlocks on skipped events. B's "event is a wake-up, snapshot is the state" is right, and the pipeline as written is not. Inserting the event id and returning 200 on a unique conflict drops the grant unless that insert commits in the same `PostgresDbContext` transaction as the projection and the ledger write. `EfCreditLedger` will not enlist a second context; it will commit the credit early and a later rollback of the inbox cannot undo it. Skipping side effects when `event.created` is older than the watermark loses the paid transition: a newer `customer.subscription.updated` or an unpaid success-URL fetch can store a watermark and an unpaid snapshot, and the older `invoice.paid` or `checkout.session.completed` is then ignored. The success URL also has no signature. If it credits `CurrentUser` instead of the principal the server wrote into session metadata at create time, a leaked `cs_` id (Referer, logs, history, a link scanner) steals the pack. The watermark may refuse to replace a newer projection with an older snapshot. It must not skip idempotent grant or clawback rules run from a freshly fetched snapshot. Fetch outside the lock, then lock, recheck, and grant. The success URL must not advance the watermark and must not choose the principal; it may display status or call the same paid-snapshot rules. Grant only when the fetched snapshot is actually paid (`payment_status=paid` for a payment-mode session, invoice `paid` for a subscription) and `amount_paid > 0`. `charge.succeeded` and `payment_intent.succeeded` never grant. `checkout.session.completed` grants only for `mode=payment`, receipt `stripe:cs:` plus the session id. A subscription invoice grants `stripe:in:` plus the invoice id only when that invoice is not the invoice of a payment already granted under `stripe:cs:` (payment-mode `invoice_creation`, or the same PaymentIntent). Otherwise the global receipt primary key cannot collapse the double credit. Do not copy `event.account` into the Connect slot. Reconcile retrieves re-run those grant rules; they are not a second pass through the watermark skip. A bad signature is 400 and is not stored. `ASPNETCORE_ENVIRONMENT` does not skip the check.
**Decision 5 (lifecycle and connect seam):** B, refined — A builds a second card UI and Connect payouts. C treats `past_due` as canceled and pulls plan changes back onto our origin. Store Stripe's status, fail closed on an unknown status, and let the portal change the plan and the payment method. `past_due` staying entitled is a product hook, not a second dunning clock. The seam that is missing is the dispute, not Connect. `charge.refunded` is not `charge.dispute.created`. A dispute leaves the snapshot `active`, the lean claws nothing, TrustTier stays Funded, and the credits remain spendable. Treat dispute-opened like a claw of the unspent catalog grant (same transaction rules as Decision 3) and refuse another fiat pack until the dispute is closed won; do not demote TrustTier. A dispute closed lost stays clawed. A partial refund uses that refund's amount, not the whole grant. Default `IRefundEffect` only does that claw; it does not throw (a throw is a 5xx retry storm) and it does not grant. Parent-child waits for 729. No `tenants` table, no parent customer, no `Stripe-Account` header while the account id is empty. Reject a webhook whose `account` is non-empty. The portal and Checkout session creators take the customer id and the price id from the authenticated principal's server-side catalog row, never from the query string or the body.
**Decision 6 (template flag and tests):** A, refined — Default false, and `billing` with `postgres` false excludes the sources, so SmokeNoPostgres gains no route, no package, and no secret. B and C put the client on apps that did not opt in. PR smoke stays SmokeDefault and SmokeNoPostgres. SmokeBilling is nightly. `stripe listen` is not a test and not an AppHost resource. The Jaribu list in the lean is necessary and not sufficient. Add vectors for: raw-body HMAC (a re-serialized JSON body must fail), wrong signature, missing header, non-numeric `t`, future and stale timestamps, no `v1`, a second `v1`, empty secret; `livemode` mismatch; unpaid and `amount_paid=0` sessions that do not call `CreditAsync`; a success URL whose signed-in principal is not the session principal and that does not move credit or the watermark; `checkout.session.completed` plus `invoice.paid` for one PaymentIntent granting once; a refund at balance 0 that does not call `DebitAsync`; a partial claw and a shortfall that commit together and do not claw again on retry; a merged source that debits the survivor instead of throwing `MergedAccountException`; TrustTier unchanged across that refund; the webhook route absent from the billing-off build; the 400 body and any browser DTO free of `sk_` and `whsec_`.
**Anything the author missed:** The secret key and the signing secret are different purposes. Rotation needs both `whsec_` values tried; `IProtectedSecretStore.UnprotectAsync` returns one string, so the protected value is a list, and `FindAsync` already reveals a four-character suffix (`ProtectedSecretSuffix`) which must stay the only admin view. `pk_` is the only Stripe value that may reach the browser. Do not log `IHttpClientFactory` headers. Invariant 6, read as "pass `amount_total / 100` to `CreditAsync`", contradicts the agentic catalog, where `UnitAmountMinor` is 100 and `CreditAmount` is `1.00m`, and `SettleAsync` credits the latter. Converting the charged minor units mints ledger credit for a seat price and mints a full pack for a discounted session. The success URL is not authenticity, and setting the watermark from it without an event `created` time (using the host clock) makes a later paid event look old. `checkout.session.completed` with `payment_status=unpaid` is normal for asynchronous payment methods; granting there, or letting that fetch advance the watermark, gives credit before funds or drops the later paid event. Spend-then-refund is residual fraud the shortfall row does not stop: `ApplyAsync` has already promoted the principal, debit does not demote, and nothing in the lean freezes a second pack. One-shot loss is the accepted ledger rule (no negative balance). A repeat purchase while the shortfall or a dispute is open is not. `CreditMergeStep` moves the balance with `mergeRequest.Key` as both the debit operation id and the credit receipt id, in two ledger calls. A refund that still names the source principal never sees that balance.
**Claims checked:**
- `source/libraries/timewarp-402/ledger/i-credit-ledger.cs` — held. Principal-keyed `CreditAsync` / `DebitAsync` / `GetBalanceAsync`; amounts are decimal major units; the Design says a receipt credits once, a failed debit does not consume its operation id, and debit does not change `TrustTier`.
- `source/libraries/timewarp-402/ledger/in-memory-credit-ledger.cs` — receipt and debit sets are process-global. The Design sentence that a durable store would key `(principal, receiptId)` is stale; it is not what EF does. Insufficient debit throws before `AppliedDebits` is written. `amount <= 0` throws.
- `source/libraries/timewarp-402/funding/settlement-funding-service.cs` — held. `ApplyAsync` resolves successors, then `CreditAsync`, then promotes only Provisional or Keyed (already Funded or Established is left; quarantine and a missing principal still credit). It never demotes.
- `source/libraries/timewarp-402/gate/metered-capability-gate.cs` — debit does not read `TrustTier` or quarantine. A quarantined principal with balance can spend. Prepaid debit operation ids are `credit:` plus a new guid, which is outside this RFC's refund key but shows the gate will spend a fiat grant with no billing check.
- `source/container-apps/web/platform/postgres/ef-credit-ledger-infrastructure.cs` — receipt replay held: `ON CONFLICT ("ReceiptId") DO NOTHING` and a global primary key (`goldens/domain-model/ledger/credit-receipt-entity-type-configuration.g.cs`). Insufficient debit inserts no `credit_debits` row. A unique violation on the operation id is treated as already applied. `amount <= 0` throws.
- `source/container-apps/web/platform/postgres/principal-write-guard-infrastructure.cs` and `postgres-save-infrastructure.cs` — the matrix line "PrincipalWriteGuard follows a merged successor" held only for `CreditAsync`, which passes `redirect`. `DebitAsync` calls `ExecuteAsync` without `redirect` and throws `MergedAccountException`. With no ambient transaction, `PostgresSave.ExecuteAsync` commits the ledger write by itself.
- `source/container-apps/web/platform/postgres/credit-receipt-domain.cs` — held. Receipt id is the global primary key.
- `source/container-apps/web/features/agentic-checkout/checkout-service-application.cs` — held. Receipt id is `checkout:` plus the facilitator transaction, or the session id when the transaction is blank. Payment is `PaymentGate`.
- `source/container-apps/web/features/agentic-checkout/digital-offer-catalog-application.cs` — held, with the unit split the RFC's invariant 6 must not blur: pack `UnitAmountMinor` 100, `CreditAmount` `1.00m`. `SettleAsync` sums `CreditAmount`.
- `source/container-apps/web/platform/payment/credit-merge-step-application.cs` — held. `mergeRequest.Key` is both the debit operation id and the credit receipt id. No plan, customer, or organization. The two calls are not one statement.
- `source/container-apps/web/projects/web-server/web-server-payment-services.cs` — held. `TryAddSingleton<ICreditLedger, InMemoryCreditLedger>`. No Stripe types.
- `source/container-apps/web/platform/postgres/postgres-db-module-server.cs` — held. When a connection string exists it `RemoveAll`s `ICreditLedger` and `IPaymentReferenceStore` and registers the EF implementations, and it replaces `IProtectedSecretStore`.
- `source/container-apps/web/platform/protected-secrets/protected-secret-store-application.cs` — the port the invariant names exists. `FindAsync` returns a suffix, not the secret. One plaintext per name.
- `source/libraries/timewarp-402/timewarp-402.csproj`, `Directory.Build.props` (`UseX402Packages`), `.template.config/template.json` — held. No Stripe and no Newtonsoft package reference in the tree searched. Libraries `timewarp-402/**` are excluded from the pack. Bool parameters are `api`, `grpc`, `web`, `yarp`, `postgres` only. `PlatformPinCount` is 11 in `tools/dev-cli/services/template-smoke/platform-pin-rules.cs`. Smoke PR rows are SmokeDefault and SmokeNoPostgres.
- `source/libraries/timewarp-402/overview.md` — held for the namespace split, free routes never calling the gate, disabled config as 503, and no merchant private keys in the package.

### grok-adversarial — 2027-01-01
**Overall:** The module split and the hand-rolled client hold. The nullable organization column, the lock held across the Stripe call, the `past_due` default, and the new template symbol do not.
**Decision 1 (module boundary):** B — `TimeWarp.402` is the agent rail (`PackageId` `TimeWarp.402`, namespace `TimeWarp.X402`, ledger port is `PrincipalId` only). Stripe types there would compile into every 402 consumer and break invariant 4. A host-only pile (C) cannot be reused and is hard to keep out of `SmokeNoPostgres`. The billing library still has to reference `TimeWarp.Identity` for `PrincipalId`, the same dual reference `timewarp-402.csproj` already has. It must not reference `TimeWarp.402`. `web-server.csproj` does not reference identity; the dual switch lives on `web-application.csproj`.
**Decision 2 (stripe client):** B — Not because web-server is Native AOT. It is not. `web-server.csproj` sets neither `PublishAot` nor `PublishTrimmed`. `PublishAot` is `tools/dev-cli/Directory.Build.props`. Identity turns the AOT analyzer on and leaves `IsAotCompatible` off on purpose. That bar does not force the adapter. B still wins on the dependency the repo actually refuses: `Directory.Packages.props` has no Newtonsoft, and the protocols this tree owns are hand-rolled HTTP (`HttpFacilitatorClient` with an injected handler, the WebAuthn comment that rejects Fido2NetLib, task 726's Resend client). Stripe.net 53.3.0 on master still package-references `Newtonsoft.Json` 13.0.3 and `System.Configuration.ConfigurationManager`, and its TFMs stop at `net10.0`. That graph stays out. The parser stays small only because Decision 4 refetches under our pinned `Stripe-Version` instead of trusting `data.object` (Stripe documents that the event body is frozen at the `api_version` it was created with). A is the wrong dissent: Newtonsoft in an opt-in app is still the first Newtonsoft reference in this repository.
**Decision 3 (entitlement model):** B without `OrganizationId` — Leave `ICreditLedger` principal-keyed. Fiat packs call `SettlementFundingService.ApplyAsync`. Plans are `IEntitlementReader`, not new ledger methods. Do not add `Guid? OrganizationId` now. Task 729 has no accepted organization type (its `task.md` is still the unwritten RFC, and its Decision 6 is whether single-tenant apps grow a tenant column at all). The hierarchy on that card is Organization, Workspace, or Location, not a settled `Guid`. A column whose only legal value is null is the unused tenant column 729 is trying not to ship, and a later non-Guid id cannot fill it. Key the snapshot by `PrincipalId`. A migration adds a tenant key after 729 names one. Seat assignment stays deferred, as the lean says.
**Decision 4 (webhook convergence):** B, fetch outside the lock — Dedupe the event id and project from a fresh snapshot, not an ordered state machine, and not the success URL. Do not hold a Postgres transaction across the Stripe round-trip. The lean says the row lock or advisory lock is held across step 5 (the fetch) and the upsert, in one transaction. `PostgresSave.ExecuteAsync` will not retry a body that already owns a transaction, and `PrincipalWriteGuard` joins an ambient one, so the credit grant and the principal locks sit inside that same transaction. `EfMergeBoundary` already runs every `IAccountMergeStep` under `FOR UPDATE` on both principals; a sibling step that PATCHes Stripe customer metadata would pin those identity locks for the HTTP call too. Directory sync does the opposite: Microsoft is fetched, then `RunDirectoryAsync` takes `pg_try_advisory_xact_lock` only around the local write. Task 728's evidence for this deploy path: the Neon string is a transaction pooler, session advisory locks are illegal there, and a transaction must end before the connection returns to the pool. `aca-neon-compute.cs` sets `MinReplicas = 0`. A lock held for a Stripe RTT pins a pooler server connection and can keep Neon awake. Stripe's own webhook page says to return 2xx before slow work and retries a non-2xx for up to three days. Invariant 3 (200 only after commit) is right; the fetch is not part of the commit. Verify and GET with no connection checked out. Then one short transaction: insert the event id, `FOR UPDATE` the projection row (no session advisory lock), skip when `event.created` is older than the watermark, otherwise upsert and grant. If the watermark moved while the snapshot was in flight, discard it and return 5xx. Do not refetch under the lock. The browser return may grant by receipt id. It must not move the watermark, and it must not stamp the host clock: `event.created` is earlier than `UtcNow`, so a watermark of "now" drops the webhook that still carries the economic fact. Reconcile is an operator command. A timer that reads local subscription rows is the Neon poll task 728 forbids until a worker exists that does not poll an empty queue.
**Decision 5 (lifecycle and connect seam):** B, and `past_due` denies — Store Stripe's status. The portal stays the self-service writer. Connect is an empty account id, no `Stripe-Account` header, no domain type that says Connect. Parent-child waits for 729. No second dunning clock and no local "revoked" bit. The default policy is the part that is too open. Stripe's subscription status table says `past_due` means the latest finalized invoice failed or was not attempted, that the status does not guarantee another payment attempt, and that Dashboard settings may leave the subscription `past_due` after retries end instead of moving it to `unpaid` or `canceled`. "Entitled while Stripe retries" is not what the status means. A template that allows it grants paid features for as long as that setting stays on `past_due`. `trialing` and `active` allow. `past_due` denies, same as `incomplete`, `unpaid`, `canceled`, and `paused`. The product that wants grace during Smart Retries replaces `IBillingAccessPolicy`. That is not option C: the row still stores `past_due`, and we do not build plan-change forms. Unknown statuses are testable only if the policy sees the raw string. Mapping onto the closed enum the lean lists turns a future status into a projection failure (5xx until Stripe stops retrying), and Decision 6's Jaribu list has no such vector. Store the raw status. A fixture whose status is not in the known set asserts deny and still commits the row. A second fixture asserts default `past_due` denies.
**Decision 6 (template flag and tests):** B — No new symbol. Bool parameters in `.template.config/template.json` are `api`, `grpc`, `web`, `yarp`, and `postgres`. `template-smoke-matrix.cs` is a hand list: PR variants are only SmokeDefault and SmokeNoPostgres. Feedback, the product feature that already needs durable rows, is excluded by the `(!postgres)` modifier, not by its own symbol. Task 726's resolution kept those five bools. Task 728 made "no new template symbol" an invariant. A `billing` parameter that is a no-op without postgres is a second switch for the postgres constraint, and it does nothing until someone extends that hand list. With Decision 2's typed client there is no Stripe package for SmokeDefault to restore, so option B's "every postgres app restores the Stripe client" clause is void. Compile the inbox, the projection, and the webhook behind `#if postgres`, and map the route only when the webhook secret is configured. The adapter project stays off `web-server.csproj` until a consumer adds it, the way 726 keeps MailKit off the host. Do not add SmokeBilling. Offline Jaribu vectors stay. `stripe listen` stays a developer note. `PlatformPinCount` stays 11.
**Anything the author missed:** Major-unit conversion has no currency exponent. `ICreditLedger` says amounts are decimal major units, typically USD, and the agentic pack is 100 minor to `1.00m`. Dividing every Stripe amount by 100 grants 100 times too much for a zero-decimal currency. The grant boundary has to use the price currency's exponent. The success URL and the merge step are the two other HTTP calls that the lean puts next to a watermark or a principal lock; both need the same "no connection during HTTP" rule as the webhook. Stripe now also ships thin events and tells the handler to ack before slow work. This design is snapshot-plus-refetch, which is fine, but it should say it is not the thin-event path and that the ack waits only on the short transaction. `send_invoice` subscriptions are `active` while the first invoice is unpaid; `active` allows will grant before payment on that collection method. `charge.refunded` carries a charge, not one Refund id, so the clawback key `stripe:refund:` needs the refund objects on that charge, not the event id.
**Claims checked:**
- `source/libraries/timewarp-402/timewarp-402.csproj` — PackageId, description, identity dual reference, NBitcoin and BouncyCastle only. No card SDK. Held.
- `source/libraries/timewarp-402/overview.md` and `ledger/i-credit-ledger.cs` — Namespace `TimeWarp.X402`, principal-keyed decimal credits, debit does not demote `TrustTier`. Held.
- `funding/settlement-funding-service.cs` — Credit then promote; quarantine and missing principal still credit. Held.
- `projects/web-server/web-server-payment-services.cs` and `platform/postgres/postgres-db-module-server.cs` — `TryAddSingleton` of the in-memory ledger; the module `RemoveAll`s both `ICreditLedger` and `IPaymentReferenceStore` and registers the EF stores. No Stripe types. Held.
- `ef-credit-ledger-infrastructure.cs`, `credit-balance-domain.cs` — Receipt id is one conditional statement; balance is major units. Held.
- `credit-merge-step-application.cs` — Debit and credit with `mergeRequest.Key` only. Held. `ef-merge-boundary-infrastructure.cs` runs that step inside `PrincipalWriteGuard`, which the RFC does not mention.
- `digital-offer-catalog-application.cs`, `checkout-service-application.cs` — Pack is 100 minor and `CreditAmount` 1.00m; tip credits 0; `SettleAsync` credits `CreditAmount` with receipt prefix `checkout:`. Held. Tip `UnitAmountMinor` is 10; the matrix does not claim otherwise.
- `Directory.Packages.props`, `platform-pin-rules.cs` — No Stripe.net and no Newtonsoft pin. `PlatformPinCount` is 11 and the last fragment is `TimeWarp.402`. Held.
- `.template.config/template.json` — Libraries excluded under `(true)`; bool parameters are the five above; `(!postgres)` drops `platform/postgres/**`. Held.
- `template-smoke-matrix.cs` — Not the power set. PR rows are SmokeDefault and SmokeNoPostgres. Held.
- `timewarp-identity.csproj`, `web-server.csproj`, `tools/dev-cli/Directory.Build.props` — AOT analyzer on identity, `IsAotCompatible` unset, `PublishAot` on the dev CLI only. "Web host is not Native AOT" held. The Decision 2 inference that this forbids Stripe.net did not.
- `web-application.csproj` — `UseX402Packages` dual reference. Held. `web-server.csproj` has no identity reference; a "host references identity" reading does not.
- stripe-dotnet `src/Stripe.net/Stripe.net.csproj` on master, fetched 2027-01-01 — Version 53.3.0, Newtonsoft.Json 13.0.3, ConfigurationManager on net8.0, net9.0, and net10.0, TFMs through net10.0, no `IsAotCompatible`, no net11.0. Held. Issue 2967's comment text was not re-read.
- Stripe docs, subscription statuses and webhooks, fetched 2027-01-01 — Three-day retry held. `past_due` can outlive the retry schedule and need not be followed by another attempt. That contradicts the lean's "while Stripe retries." `EventUtility.DefaultTimeTolerance` was not re-read in the SDK source.
- `postgres-db-context-infrastructure.cs` `RunDirectoryAsync`, `directory-sync.cs` — Advisory transaction lock wraps the snapshot write, not the Microsoft fetch. The billing lean would be a new, longer critical section.
- `kanban/to-do/729-.../task.md` — Open, no accepted organization aggregate. Held.
- `kanban/in-progress/726-rfc-production-email/rfc/rfc.md` resolution — No new template symbol; adapters stay off the host. Held.
- `kanban/in-progress/728-rfc-durable-background-jobs-scheduling-distributed-locks/rfc/rfc.md` — No new symbol; pooled Neon; no empty-queue timer; `pg_try_advisory_xact_lock` is the one existing lock. Held.

## Tally

| # | Topic | grok-architecture | grok-payments | grok-adversarial | Status |
| --- | --- | --- | --- | --- | --- |
| 1 | module boundary | B | B | B | 3–0 B, refined |
| 2 | stripe client | B | B, refined | B | 3–0 B, refined |
| 3 | entitlement model | B, catalog amount, keep organization slot | B, refined clawback | B, no organization column | resolved 2027-01-01: B, no organization column |
| 4 | webhook convergence | B, fetch outside the lock | B, do not skip grants | B, fetch outside the lock, no timer | 3–0 B, refined |
| 5 | lifecycle and connect seam | B, past_due allows | B, plus disputes | B, past_due denies | resolved 2027-01-01: B, past_due denies |
| 6 | template flag and tests | A, plus feed and exclusion check | A, plus vectors | B, no new symbol | resolved 2027-01-01: A |

## Resolution

Recorded 2027-01-01 after re-reading the ledger, the merge redirect, `PostgresSave`, the Stripe subscription status table, and task 728's Neon lock rules. Option text above is unchanged. These refinements are the rule the children implement.

### Decision 1 — B

`TimeWarp.Billing` holds ports and grant rules. It references `TimeWarp.Identity` for `PrincipalId` the way `timewarp-402.csproj` does. It does not reference Stripe, EF, ASP.NET, or `TimeWarp.402`. `TimeWarp.Billing.Stripe` is the only project that speaks HTTP. The template host references it only when Decision 6 is on. The web host, not the billing library, calls `SettlementFundingService.ApplyAsync` and `ICreditLedger`. Package ids must not match `PlatformPinIncludeFragments`. `web-server.csproj` does not reference identity today; the child does not add that reference to smuggle billing in.

### Decision 2 — B

A typed `HttpClient`, not `Stripe.net`. The reason is the dependency this repo does not have (`Newtonsoft.Json` 13.0.3 and `System.Configuration.ConfigurationManager` on Stripe.net 53.3.0) and an API pin that moved inside 53.x (`53.0.0` is `2026-09-30.endive`, `53.3.0` is `2026-12-16.endive` per the architecture ballot's changelog read). Web-server is not Native AOT. That fact does not pick the SDK.

The verifier is a pure function of the raw body, the header, the configured `whsec_` values, and the clock, as invariant 2 now says. The client base address is `https://api.stripe.com`. Redirects are off. The secret key is not sent to any other host. `livemode` on the event and on the fetched snapshot must match the key (`sk_live_` versus `sk_test_`). Form posts send only keys that method sets. No method can send a PAN, a CVC, or `card[number]`. `Stripe-Version` is one constant. Snapshots are refetched under that version. The event's `data.object` is not parsed as today's shape. This is the snapshot-event path, not thin events. `Stripe.net` can replace the interface later. It is not the first dependency.

### Decision 3 — B, keyed by PrincipalId

The ledger stays principal-keyed. Plans are `IEntitlementReader`. `MeteredCapabilityGate` does not learn them.

No `OrganizationId` column and no `BillingSubject` pair in this wave. Task 729 has not accepted an organization id type. A nullable `Guid` whose only legal value is null is the unused tenant column that RFC is trying not to ship. The snapshot is keyed by `PrincipalId`. A later migration adds a tenant key after 729 names one. Seat assignment waits with it.

The grant amount is the catalog's major-unit credit times quantity. Stripe minor units only check that the charged money matches the catalog price. Invariant 6 was wrong to say "converted at the grant boundary." It is corrected above.

Clawback, verified against `EfCreditLedger.DebitAsync` and `PostgresSave.ExecuteAsync`:

- Resolve the surviving principal the way `CreditAsync` does. `DebitAsync` does not. A debit of a retired principal throws `MergedAccountException`. `GetBalanceAsync` does not follow either.
- Debit only a positive `min(balance, this refund's unclawed share of the catalog grant)`. A zero amount writes the shortfall and does not call `DebitAsync` (`amount <= 0` throws).
- The operation id is `stripe:refund:` plus that Refund id. `charge.refunded` carries a charge. The host reads each refund object on it. A partial refund claws that refund's share, not the whole grant.
- The debit, the shortfall row, the inbox row, and the projection commit in one `PostgresDbContext` transaction. With no ambient transaction, `PostgresSave` commits the ledger write alone, and a later rollback forgets the shortfall while the retry sees the operation id as already used.
- `charge.dispute.created` uses the same claw for the unspent catalog grant. A dispute closed won may reverse that claw with its own operation id. A dispute closed lost stays clawed. `TrustTier` does not change.
- While a shortfall or an open dispute exists, the billing host refuses another fiat pack for that principal. The metered gate does not learn that rule.
- A card pack credits the principal stored at session create. It does not credit some other agent principal. The agentic pack still credits the bearer agent, and only after `PaymentGate`.
- Re-key a subscription row only when the target has no entitlement row at all. "Has a subscription" means status `trialing`, `active`, `past_due`, or `paused`. A canceled row still occupies the key. The Stripe customer update is not done while principal row locks are held. The projection stores the desired principal, and a later webhook or the operator command retries the metadata write.

### Decision 4 — B, fetch outside the lock

Dedupe the event id. Project from a snapshot fetched with the pinned `Stripe-Version`. Do not use `event.created` as an order key. Do not hold a Postgres transaction, a `FOR UPDATE`, or an advisory lock across the Stripe call. Task 728: the Neon string is a transaction pooler, session advisory locks are illegal there, and `AcaNeonCompute` uses `MinReplicas = 0`. A lock held for a round-trip pins a pooled connection.

Pipeline:

1. Verify the signature. No database connection.
2. Reject a non-empty `account` field. That is Connect, which this wave does not process.
3. GET the snapshot. No database connection. A fetch failure returns 5xx and stores nothing.
4. One short transaction. Insert the event id. A unique conflict returns 200 and does nothing else, which is safe only because the first commit included the side effects. `FOR UPDATE` the projection row. No session advisory lock.
5. If the stored snapshot was fetched later than this one, do not overwrite it. Run grant and clawback rules from the newer stored snapshot. Otherwise upsert this snapshot and run the rules from it. Rules are idempotent by receipt id and refund id.
6. Commit, then return 200. Invariant 3 stands. The HTTP call is outside the transaction. The request still waits for one GET before 200, because there is no worker queue yet (task 728). That is the compromise with Stripe's "return 2xx before slow work."

The success URL may call steps 3–6 without inserting an event. It does not choose the principal, and it does not stamp a watermark from the host clock. It grants only through the receipt id.

Reconcile is an operator command. It re-fetches stored subscription ids and catalog invoices and runs the same rules. It is not a timer. A poll on an empty billing set would keep Neon awake, which task 728 refuses. A later worker may call the command. There is no `delivery_success=false` loop in this wave. That filter means "some endpoint on the account missed it," not "this endpoint missed it," and the operator command covers the gap by id.

Checkout sessions this host creates use `charge_automatically`. This wave does not create `send_invoice` subscriptions.

### Decision 5 — B, and past_due denies

Store the raw Stripe status. `trialing` and `active` allow. `past_due` denies, together with `incomplete`, `incomplete_expired`, `unpaid`, `canceled`, `paused`, and any status not in that set. The row still commits. An unknown status is not a 5xx retry loop.

The dissent is real. Architecture and payments kept the author lean (allow `past_due` while Stripe retries). Stripe's subscription status table says `past_due` means the latest invoice failed or was not attempted, that the status does not guarantee another attempt, and that Dashboard settings may leave the subscription `past_due` after retries end. A template that allows it grants paid features for as long as that setting stays on. The product that wants grace replaces `IBillingAccessPolicy`. That is not option C: we do not build plan-change forms, and we do not rewrite `past_due` into `canceled`.

The portal remains the self-service writer for plan, payment method, invoices, and cancellation. Connect stays an empty account id: no `Stripe-Account` header, no domain type that says Connect, and a non-empty event `account` is rejected. No parent customer and no `tenants` table.

`IRefundEffect` defaults to the clawback in Decision 3. It does not throw and it does not grant.

### Decision 6 — A

A `billing` parameter, default false. Sources and the adapter reference are excluded when `!billing || !postgres`. One nightly matrix row, SmokeBilling (defaults plus `--billing true`, postgres left on). PR smoke stays SmokeDefault and SmokeNoPostgres. Do not add `billing` to the other rows.

The adversarial ballot wanted no symbol, citing task 726 and task 728. Those tasks kept a core that every app already has (mail, jobs) and left adapters off the host. Billing's core and its adapter are both optional. A postgres-only compile would put the webhook route's types into every postgres app. The symbol is how `dotnet new` turns both on together. `PlatformPinCount` stays 11. `TimeWarp.Billing` is not added to `PlatformPinIncludeFragments`.

The child that adds the symbol also:

- Packs the new libraries in `TemplateSmokeMatrix.PlatformPackageProjects` so SmokeBilling can restore them, and excludes them from the template pack the way `timewarp-402` is excluded.
- Adds a `PackageVersion` that tracks the repo version without becoming platform pin 12. The stamp rewrites every `Version="$(TimeWarpPlatformVersion)"`. The pin rules count fragment matches and expect exactly 11. The child reads `FindRepositoryPinErrors` and satisfies both.
- Proves the off-diagonal: a test that `billing` true and `postgres` false excludes the billing sources. That is not another nightly smoke app.
- The signature vectors land with 727-002, where the pure function lives: raw-body HMAC (a re-serialized body fails), wrong signature, missing header, non-numeric `t`, future and stale timestamps, no `v1`, a second `v1`, an ignored extra entry, and an empty secret. This child ships the host vectors: `livemode` mismatch, unpaid and zero-amount sessions that do not call `CreditAsync`, a success URL whose signed-in principal is not the session principal and that does not move credit, one payment granted once across the session event and the invoice event, a refund at balance 0 that does not call `DebitAsync`, a partial claw and a shortfall that commit together, a merged source that debits the survivor, `TrustTier` unchanged, the webhook route absent from the billing-off build, and no `sk_` or `whsec_` in a 400 body or a browser DTO.

`stripe listen` is a developer note. It is not a test and not an AppHost resource.

### Where it folded

Design regions: `i-credit-ledger.cs`, `settlement-funding-service.cs`, `web-server-payment-services.cs`, `credit-merge-step-application.cs`, `credit-balance-domain.cs`, `ef-credit-ledger-infrastructure.cs`. `TryPromoteToFundedAsync` promotes every non-quarantined tier strictly below `Funded`, including `None`. The Design region now says that. The option text above still says Provisional or Keyed. No Stripe type, package, or route landed on this task.

Children, each `Lands-with: 727`:

- `727-001` ports, catalog grant rules, and the access policy. No Stripe and no EF.
- `727-002` the typed HTTP adapter and the signature verifier. The template host does not reference it.
- `727-003` the opt-in host: symbol, postgres projection, webhook, Checkout and portal redirects, grant, clawback, dispute, merge step, and the operator reconcile command.

Deferrals, not filed: Stripe Connect, parent-pays-for-children (after task 729 names an organization id), `send_invoice` subscriptions, a reconcile timer (after task 728 has a worker), `Stripe.net` as a drop-in replacement of the adapter interface, Adyen, Braintree, Paddle, and a general ledger.
