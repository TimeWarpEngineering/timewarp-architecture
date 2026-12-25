# RR-analyzers-01 by grok-4.7 (reviewer-grok)

I'll judge only RR-analyzers-01 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding claims `{Name:string}` compiles and then makes every server request return 500. I'll check that against the route template, both generators, and the grammar the skill ships.

RR-analyzers-01 Uphold

Trigger holds, and it is constructed. `ServerTemplate` rewrites only a constraint whose first letter is uppercase (`api-route-template.cs:24-30`). `{Name:string}` is unchanged. A hosted `[ApiEndpoint]` contract then emits that text as the FastEndpoints route (`endpoint-metadata.cs:201`, `fast-endpoint-emitter.cs:83`). The contracts generator treats `string` as a real constraint and drops it, so `RouteTemplate` is `{Name}` (`contracts-collector.cs:243-251`). `Should_Keep_Explicit_Constraints_On_Type_Like_Names` locks that client half (`contracts-generator-core-tests.cs:134-141`). No `[ApiRoute]` in this tree uses `:string`. TWA0051 accepts any brace-wrapped segment (`api-route-grammar-analyzer.cs:119-124`). `route-grammar.md:35` tells an author the token remains valid.

Impact holds. ASP.NET Core 11’s default constraint map has `int`, `guid`, `alpha`, `required`, `minlength`, and the other built-ins, and it has no `string`. The resolver throws “The constraint reference 'string' could not be resolved to a type.” Matcher construction reads the whole endpoint data source, so one bad route fails later routed requests as well. This host registers health checks, static assets, Razor, and the hub on that same source (`program.cs:327-360`), with `RoutePrefix = null`. The build stays clean and the process starts; the table is built on the first routed request. The reviewer’s scratch result, `/s/{Name:string}` and `/other` both 500, matches that.

These do not defeat it. A `[ClientOnlyContract]` or a contract without `[ApiEndpoint]` never reaches the emitter (`fast-endpoint-collector.cs:71-87`). The page collector already drops `:string` (`page-collector.cs:249-254`), which the finding says. `{Name:alpha}` and `{Name:minlength(1)}` are real constraints and stay. `{Name:String}` is uppercase, so it is rewritten to `:guid` and is the other token bug. Nothing in this repo adds a `string` entry to `ConstraintMap`.

The remedy holds. Stripping `:string` in `ServerTemplate` matches the contracts generator and the page collector. Rejecting it in TWA0051 also stops the 500: a bare `{Name}` already means string, and a break of the redundant form is allowed. The shared parser named as recurrence is what keeps the two generators from splitting the same token again.

Status: complete
