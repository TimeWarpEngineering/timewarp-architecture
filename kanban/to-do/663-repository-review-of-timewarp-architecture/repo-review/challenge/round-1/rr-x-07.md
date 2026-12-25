# RR-x-07 by grok-4.7 (reviewer-grok)

I'll judge only RR-x-07 against the review standard, the finding, and the cited code. Reading those sources first.

The finding is a constructed route-encoding claim. I'll read its evidence and the generator code it cites.

The emitter interpolates route values with no escape. I'll check every string route parameter and whether a later caller encodes them.

RR-x-07 Uphold

Trigger holds, and it is constructed. `BuildRoute` puts each parameter into the format string as `{Name}` or `{Name:yyyy-MM-dd}` (`contracts-collector.cs:246-255`). `RouteBody` emits that hole inside `FormattableString.Invariant($"…")` (`contracts-emitter.cs:83`). Neither generator project calls `Uri.EscapeDataString`. The only `[ApiRoute]` string parameter in this tree is `api/settings/authentication-setup/{ItemId}/intended` (`mark-authentication-setup-intended-contracts.cs:29`). Its validator is `NotEmpty` (`:49`). Every catalog id is a hyphenated token (`authentication-setup-checklist-application.cs:92-160`), and the Setup page sends `item.Id` from that list (`SetupPage.razor:44-47`). No caller produces `/`, `?`, or `#`.

Impact holds. `HttpApiService` builds `new Uri(PrepareRoute(…))` from `GetRoute()` and does not encode the path (`http-api-service.cs:98`, `:222-229`). A slash adds a segment, `?` starts the query, and `#` becomes a fragment that `HttpClient` does not send. Typed ids format as Guid "D" (`typed-id-emitter.cs:136`), dates use `yyyy-MM-dd`, and invariant numbers do not split a path. Query values are already escaped in `GetQueryString` (`api-request-extensions.cs:29-36`), so this hole is only the generated path.

These do not defeat it. `ChallengeEntra.GetRoute` is hand-written and already escapes its query (`challenge-entra-contracts.cs:27-30`). Page `{Part}` is an alias on `/DesignSystem` (`DesignSystemPage.razor.cs:37-39`). `GetPageUrl` follows the primary route and does not take that token (`page-emitter.cs:16-17`). `design-system-part-lookup.cs:42-43` appends the slug itself. No other `[Page]` token is an unconstrained string. Encoding the whole route in `PrepareRoute` would also encode the structural slashes.

The remedy holds. Emit `Uri.EscapeDataString` around string parameters only, inside the interpolation expression. Catalog ids are unchanged by that call. A generator test whose value contains `/` or `?` is the recurrence.

Status: complete

Status: complete
