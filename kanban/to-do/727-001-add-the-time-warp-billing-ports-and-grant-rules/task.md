# Add the TimeWarp.Billing ports and grant rules

Lands-with: 727

## Description

Add the packable library `TimeWarp.Billing` (`source/libraries/timewarp-billing/`). It holds entitlement, access, grant, and clawback rules. It does not speak HTTP, does not reference Stripe, EF Core, ASP.NET, or `TimeWarp.402`, and it does not register anything on the web host. The binding is Decision 1 and Decision 3 of task 727. Locate `rfc/rfc.md` with `find kanban -type f -path '*/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/rfc.md'` (exactly one match). The resolution section is the rule. The option text above it is what the reviewers voted on.

`PackageId` is `TimeWarp.Billing`. That id must not match `PlatformPinIncludeFragments` (`TimeWarp.Identity`, `TimeWarp.402`, `TimeWarp.Foundation.`, `TimeWarp.Modules`, and the analyzer package ids). Do not add it to that fragment list, and do not make it platform pin 12. Reference `TimeWarp.Identity` for `PrincipalId` the way `timewarp-402.csproj` does (project when the source tree is present, package otherwise). Add the project to `timewarp-architecture.slnx` beside `timewarp-402`. `web-server.csproj` does not reference identity today; do not add that reference, and do not reference this library from `web-server`, `web-application`, or `web-spa`.

## Checklist

- [ ] `IEntitlementReader` and the subscription snapshot are keyed by `PrincipalId`. No `OrganizationId` column and no `BillingSubject` pair
- [ ] `IBillingAccessPolicy` allows only `trialing` and `active`. It denies `past_due`, `incomplete`, `incomplete_expired`, `unpaid`, `canceled`, `paused`, and any other status. The raw status string is stored. An unknown status is a deny, not a throw
- [ ] A grant is the catalog major-unit credit times quantity, and only when the caller's snapshot is paid, amount paid is positive, and the charged minor units match the catalog price for that currency. Minor units are the money check. They are not divided into the ledger amount
- [ ] A one-time pack receipt is `stripe:cs:` plus the Checkout Session id, and only for a paid `payment`-mode session. A subscription credit receipt is `stripe:in:` plus the Invoice id, and only for a paid invoice. The other event does not grant for that price. `charge.succeeded` and `payment_intent.succeeded` do not grant. A zero or unpaid snapshot does not produce a credit call
- [ ] Clawback resolves the surviving principal the way `CreditAsync` follows a merge successor. The debit amount is a positive `min(balance, this refund's unclawed share)`. A zero amount is a shortfall result and is not a debit call (`DebitAsync` throws when `amount <= 0`). The operation id is `stripe:refund:` plus that Refund id. A partial refund claws that share, not the whole grant. `charge.refunded` is a charge with refund objects, not one Refund id
- [ ] `charge.dispute.created` claws the unspent catalog grant. Closed won may reverse that claw with its own operation id. Closed lost stays clawed. Nothing here changes `TrustTier`
- [ ] Re-key is allowed only when the target has no entitlement row. "Has a subscription" means status `trialing`, `active`, `past_due`, or `paused`. A canceled row still occupies the key
- [ ] Jaribu covers the grant, deny, zero-amount, partial-claw, and merged-successor cases without a database or a network. Purpose and Design regions on every new file

## Notes

Seat assignment and an organization plan wait until task 729 names an organization id. The web host (727-003) is what calls `ICreditLedger` and `SettlementFundingService.ApplyAsync`. This library returns the amounts and the receipt ids. It does not call them.
