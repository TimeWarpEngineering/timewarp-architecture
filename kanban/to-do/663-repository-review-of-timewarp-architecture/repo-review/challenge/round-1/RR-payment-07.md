# RR-payment-07 by grok-4.7 (reviewer-grok)

I'll judge only RR-payment-07 against the review standard, the finding's evidence, and the cited code.

RR-payment-07 Uphold

The limiter misses a mixed-case path, and routing still selects the endpoint. `NormalizePath` only trims whitespace and slashes (`abuse-rate-limiting-module-server.cs:75-76`). The three predicates then use C# constant patterns (`:57-70`), which compare strings by ordinal case. `CreatePartition` returns `GetNoLimiter("exempt")` for any other path (`:89-113`). `UseRateLimiter` runs after `UseRouting` and does not rewrite `Request.Path` (`program.cs:314-318`).

ASP.NET Core routing 11.0.1 matches those literals without case. `SingleEntryAsciiJumpTable.GetDestination` uses `Ascii.EqualsIgnoreCase`. `SingleEntryJumpTable` uses `StringComparison.OrdinalIgnoreCase`. FastEndpoints 9.0.0 has no route-case switch. `UseCaseSensitivePaths` is only the idempotency fingerprint, and this host does not set it. The contracts are lowercase: `api/tip`, `api/demo/metered-capability`, the four `api/identity/.../register` routes, and `ResolveEntraTenant.Route` (`api/settings/entra-tenant`). A request to `/API/tip` or `/api/identity/passkey/Register` matches those endpoints. YARP forwards the original path. The generated web routes are `/{prefix}/{**catch-all}` with no `PathSet` (`yarp/program.cs:90-97`), and the same templates are registered in `ingress-resource.cs:369-371`. The extra literal outranks `/api/{**catch-all}`, so the mixed-case path still reaches Web.Server.

The three windows are therefore skipped. Registration and the tip are anonymous, so the handler runs with no 429. Tenant lookup stays behind `SettingsWrite`. The per-IP window is still skipped for a caller who already passes that check. The Lightning cap is separate. `LightningInvoiceLimiter.IssueRequestAsync` limits invoice creation (`lightning-invoice-limiter-server.cs:97-112`), not the path, so that cap still holds. The payment-challenge window is the one that bounds the cheap 402, including x402 and EVM, and that window is the one case bypasses.

Counterexamples that do not close it: `/API` and `/API/` are rewritten to `/api/tip` before routing (`tip-discovery-alias-server.cs:24-36`), so those two spellings stay limited. A trailing slash is trimmed and stays limited. The abuse tests call only lowercase paths (`abuse-rate-limiting-tests.cs:77`, `:93`, `:109`). No org client emits the mixed-case form, so the constructed label is right.

The remedy holds. Compare with `StringComparison.OrdinalIgnoreCase`, which is the comparison the matcher uses for these ASCII literals. Reading the endpoint already selected by `UseRouting` also removes the hand-kept path list, which is what leaves checkout unlimited.

ORACLE_RESULT: Done

Status: complete
