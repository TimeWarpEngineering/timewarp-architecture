# RR-analyzers-06 by grok-4.7 (reviewer-grok)

I'll judge only RR-analyzers-06 against the review standard, the finding text, and the cited code. Reading those sources first.

The finding claims the route-conflict check treats token names as part of the route. I'll read the generator and the page collector at the cited lines.

The grouping key is the raw route string. Next I’ll check how those routes are emitted and how Blazor and ASP.NET treat a token-name difference.

RR-analyzers-06 Uphold

TWE003 groups by the raw server route and the verb with an ordinal compare (`fast-endpoint-source-generator.cs:194-238`). `ServerTemplate` rewrites an uppercase constraint to `:guid` and keeps the token name (`api-route-template.cs:24-30`), so `api/a/{Id:guid}` and `api/a/{Key:guid}` stay in different groups and both emit. No current `[ApiRoute]` pair differs only by token name, so the trigger is constructed.

ASP.NET's `DefaultEndpointSelector` throws `AmbiguousMatchException` when two valid candidates share a score. A guid URL matches both `:guid` templates, and the parameter name is not part of the match, so that request is a 500. FastEndpoints 9.0.0's startup duplicate check keys `verb + ":" + raw route text`, so it misses the same pair and still calls `MapMethods` for both. The generated `Get("…")` is not a `MapGet`, so ASP0022 does not see it.

The page half holds. `ShapeKey` is lowercase and drops the token name (`page-collector.cs:249-260`), and TWE010 uses it only inside one `[Page]` (`page-collector.cs:143-162`). The test `Should_Report_TWE010_For_Duplicate_Routes` covers `/clients/{ClientId}` against `/clients/{Id}` on that one page. `PageSourceGenerator` never compares keys across pages. Blazor's `InboundRouteEntryAmbiguityEqualityComparer` ignores parameter names and throws `InvalidOperationException` while building the route table, so two pages with those templates fail routing. No current `[Page]` pair has that shape.

The fix is right if the endpoint group stays `(shape key, verb)`. Dropping the verb would flag GET `api/a/{Id:guid}` against POST `api/a/{Key:guid}`, which do not conflict. `ShapeKey` is the right key for a name-only difference. It is not full Blazor equality: `:int` and `:guid` share precedence and Blazor treats them as ambiguous, while `ShapeKey` keeps the constraint type, and `Should_Not_Report_TWE010_For_Routes_Differing_Only_By_Constraint_Type` locks that in. That is a separate hole, not this claim.

ORACLE_RESULT: Done

Status: complete
