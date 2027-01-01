# Opt in hosted Stripe billing on the web host

Lands-with: 727

## Description

Turn on hosted Stripe Checkout, the billing portal, and webhook intake for a generated app that opts in, and keep every other app free of those types. The binding is Decisions 4, 5, and 6 of task 727, composed with the ports from 727-001 and the client from 727-002. Locate `rfc/rfc.md` with `find kanban -type f -path '*/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/rfc.md'` (exactly one match).

Card numbers stay on Stripe-hosted pages. This task does not add Stripe Connect, a parent customer, a `tenants` table, a `send_invoice` subscription, a reconcile timer, or a second processor.

## Depends on

- 727-001
- 727-002

## Checklist

- [ ] A `billing` symbol in `.template.config/template.json`, default false. Feature sources and the adapter reference are excluded when `!billing || !postgres`. The host feature folder is template-excluded. Do not sprinkle `#if billing` through `program.cs`. Do not add `billing` to the dogfood `DefineConstants` lists, and do not leave a live `ProjectReference` that makes `dev build` compile the webhook into web-server. `web-server.csproj` still does not reference `TimeWarp.Identity`
- [ ] One nightly `SmokeBilling` row: defaults plus `--billing true`, postgres left on. Do not add `billing` to the other matrix rows. PR smoke stays `SmokeDefault` and `SmokeNoPostgres`. A test proves `billing` true and `postgres` false excludes the billing sources. That test is not another nightly smoke app
- [ ] Pack both new libraries in `TemplateSmokeMatrix.PlatformPackageProjects` and exclude them from the template pack the way `timewarp-402` is excluded. Add a `PackageVersion` that tracks the repo version without becoming platform pin 12. Read `FindRepositoryPinErrors`. The stamp rewrites every `Version="$(TimeWarpPlatformVersion)"`. `PlatformPinCount` stays 11. Do not add `TimeWarp.Billing` to `PlatformPinIncludeFragments`
- [ ] Webhook pipeline, in this order: verify the signature with no database connection; reject a non-empty event `account`; GET the snapshot with no database connection (a fetch failure is 5xx and stores nothing); one short transaction that inserts the event id, `FOR UPDATE` the projection, and does not take a session advisory lock; if the stored snapshot was fetched later, do not overwrite it, and run grant and clawback from that newer snapshot; otherwise upsert this snapshot and run the rules from it; commit, then return 200. A unique event id returns 200 and does nothing else. Do not use `event.created` as an order key. Do not hold a transaction, a row lock, or an advisory lock across HTTP
- [ ] The success URL may run the fetch and the rules without inserting an event. It does not choose the principal, and it does not stamp a watermark from the host clock. Grants go through the receipt id only. The credited principal is the one stored at session create
- [ ] A fiat pack calls `SettlementFundingService.ApplyAsync` (catalog major units). A subscription entitlement does not call `ApplyAsync`. Clawback debits the survivor inside one `PostgresDbContext` transaction that also writes the shortfall, the inbox row, and the projection. With no ambient transaction, `PostgresSave` would commit the ledger write alone. While a shortfall or an open dispute exists, this host refuses another fiat pack for that principal. `MeteredCapabilityGate` does not learn that rule
- [ ] Checkout sessions this host creates use `charge_automatically`. The portal is the self-service writer for plan, payment method, invoices, and cancellation. `IRefundEffect` defaults to the clawback. It does not throw and it does not grant. No `Stripe-Account` header
- [ ] The Stripe customer metadata write is not done while principal row locks are held. The projection stores the desired principal. A later webhook or the operator command retries that write. The billing merge step is a sibling of `CreditMergeStep` and does not reuse the merge key as a Stripe receipt. It does not call Stripe while those row locks are held
- [ ] Reconcile is an operator command that re-fetches stored subscription ids and catalog invoices and runs the same rules. It is not a timer. `stripe listen` is a developer note, not a test and not an AppHost resource
- [ ] Secrets are configuration or `IProtectedSecretStore`. Webhook secret rotation is a list of `whsec_` values in one protected value. `pk_` is the only Stripe value that may reach the browser. A 400 body and a browser DTO contain no `sk_` and no `whsec_`
- [ ] Jaribu, no Stripe network: `livemode` mismatch, unpaid and zero-amount sessions do not call `CreditAsync`, a success URL whose signed-in principal is not the session principal does not move credit, one payment is granted once across the session event and the invoice event, a refund at balance 0 does not call `DebitAsync`, a partial claw and a shortfall commit together, a merged source debits the survivor, `TrustTier` is unchanged, and the webhook route is absent from the billing-off build

## Notes

Task 728 is why there is no worker queue and no timer. The request waits for one GET before 200. That is the recorded compromise with Stripe's "return 2xx before slow work." A later worker may call the operator command after 728 has one.
