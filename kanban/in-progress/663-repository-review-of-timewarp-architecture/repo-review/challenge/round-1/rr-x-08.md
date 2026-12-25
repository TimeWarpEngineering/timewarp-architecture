# RR-x-08 by grok-4.7 (reviewer-grok)

I'll judge only RR-x-08 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

RR-x-08 Uphold

Trigger holds, and it is constructed. `GetPage` accepts a route argument only when the syntax is a string literal (`page-collector.cs:101`). The primary slot is the first positional argument or a named `RouteTemplate` (`:103`). Anything else in that slot returns null at `:105`. `[Page(Routes.Home)]` is a member access, so it takes that path. `PageAttribute(string RouteTemplate, params string[] AdditionalRoutes)` accepts any constant string (`page-emitter.cs:256`). Every `[Page]` under `source/container-apps/web` passes a string literal. The generator test that uses `Routes.Revenue` puts that constant in the second argument (`page-source-generator-multi-route-tests.cs:236`), which is the TWE011 path.

Impact holds. A null model is removed before `RegisterSourceOutput` (`page-source-generator.cs:104`), so nothing calls `ReportDiagnostic` and nothing emits `[Route]` (`page-emitter.cs:39`). `PageAttribute` extends `System.Attribute` (`page-emitter.cs:243`), so the attribute itself is not a Blazor route. The component stays out of the route table and the build stays clean. The same non-literal in a later positional argument is reported as TWE011 (`page-collector.cs:112-116`), and `Should_Report_TWE011_For_Conflicting_Declarations` locks that in.

These do not defeat it. `RouteTemplate = Routes.Home` uses the same branch (`page-collector.cs:103`). A parenthesized constant is not a `LiteralExpressionSyntax` either. Const path fields exist (`AdminAiPath`, `ChoosePath`, and others) and none of them is passed to `[Page]`. No page in this tree also carries a hand-written `[Route]`. Reading the constant with `GetConstantValue` would go against the literal-only rule in the collector Design and in the TWE011 description. Line 125 returns null again whenever no literal primary was stored, so adding an error and then falling through still emits nothing.

The remedy holds. Record TWE011 for the non-literal primary and return `PageModel.Failed` with that diagnostic (`page-model.cs:88` takes any route string; an empty string is enough). `RegisterSourceOutput` reports `Errors` and skips emit (`page-source-generator.cs:110-114`). A generator test of `[Page(Routes.Home)]` that expects one TWE011 and no generated partial is the recurrence.

ORACLE_RESULT: Done

Status: complete
