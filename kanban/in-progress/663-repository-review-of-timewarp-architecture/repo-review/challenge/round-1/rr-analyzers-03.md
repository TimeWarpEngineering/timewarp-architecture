# RR-analyzers-03 by grok-4.7 (reviewer-grok)

I'll judge only RR-analyzers-03 against the review standard, the finding's evidence, and the cited code.

The finding claims unreadable route tokens compile silently. I'll read the cited generators and the grammar rule, then check whether the trigger and impact hold.

RR-analyzers-03 Revise

Corrected claim: Violation, constructed. A route token the contracts generator does not consume, and an uppercase constraint that is not a `[TypedId]`, compile with no route diagnostic. Calls miss only when the emitted constraint cannot accept the value.

Trigger holds, and it is constructed. `RouteParam` (`contracts-collector.cs:28`) is `\{(\w+)(?:\s*:\s*(\w+(?:\(\d+\))?))?\}`. `BuildRoute` (`contracts-collector.cs:233-251`) copies a segment that does not match and adds no member, so `GetRoute()` returns `RouteTemplate` (`contracts-emitter.cs:86-88`). An uppercase constraint is a typed id (`api-route-template.cs:21-22`); when lookup fails, the member type is the name as written and the route constraint is `guid` (`contracts-collector.cs:244-251`). `ServerTemplate` (`api-route-template.cs:24-30`) rewrites that same uppercase form, and the endpoint emits it (`endpoint-metadata.cs:201`, `fast-endpoint-emitter.cs:83`). TWA0051 accepts any whole segment with one brace pair (`api-route-grammar-analyzer.cs:119-124`). No `[ApiRoute]` under `source/container-apps` uses these forms. `Should_Type_Unresolved_Uppercase_Constraint_By_Name_With_Guid_Route` locks the silent `guid` rewrite for an unresolved uppercase name.

Impact, split. `{Date:DateTime}` and `{Count:Int32}` become `{Date:guid}` and `{Count:guid}` with members `DateTime` and `Int32`. A date or an int is not a guid. The measured date request 404s, and the int path is the same rewrite. `{*Path}`, `{Id:int:min(1)}`, and `{Id:range(1,5)}` stay literal, with no member and no diagnostic. `GetRoute()` returns the braces, and that URL does not match. The server template is left as written. `IntRouteConstraint`, `MinRouteConstraint`, and `RangeRouteConstraint` are ASP.NET constraint types, and `{*Path}` is a catch-all parameter, so a request that satisfies the template is not the unknown-constraint failure. The handler still has no generated member. `{Name:Guid}` is the same unresolved-uppercase path and does not 404: `Guid` text matches `:guid`. TWA0056 reports only a constraint spelled `guid`, ignoring case, whose name is `Id` or ends in `Id` (`guid-id-analyzer.cs:78`, `137-140`). Copying a page route such as `{PrincipalId:Guid}` onto `[ApiRoute]` hits that warning. `{Date:DateTime}` does not.

These do not remove the finding. `{Id:min(1)}` matches the regex, maps to `int`, and keeps `min(1)`. An uppercase word that is not a type fails later as an unknown C# type. That is outside the measured rows. `DateTime` and `Int32` are real types, so those rows stay silent.

The remedy holds. One parser shared by the contracts generator, `ServerTemplate`, and TWA0051 returns a token or a reason. TWA0051 reports a token the parser does not consume, and an uppercase constraint that does not resolve to a `[TypedId]`. The unresolved-uppercase test then expects that diagnostic.

Status: complete
