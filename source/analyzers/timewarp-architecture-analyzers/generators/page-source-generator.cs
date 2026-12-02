#region Purpose
// For a Blazor page class marked [Page("/route"[, "/alias", …][, Policy = Policies.X])] generates [Route]s,
// INavigableComponent/IStaticRoute, GetPageUrl(...), Policy accessor, and [Parameter] props for
// route tokens; plus one per-assembly PageRegistry of the pages that opt in as navigation
// destinations (task 239-001) and their typed [Nav] menu placements (task 556). Origin: web-spa
// Page Moxy template, replaced in task 053.
#endregion

#region Design
// Policy is a pit-of-success const binding (task 094), not a free-form string:
// - Omitted → emit Policies.Anonymous (product must define that const).
// - Policy = Policies.SettingsEdit (member access / simple identifier const ref) → emit that
//   expression verbatim so claim values like "settings.edit" work without identifier glue.
// - String literals and nameof(...) are rejected with TWE005 — one authoring form only.
// - Never silently fall back to Anonymous when Policy was written but unparseable.
// Route stays a string literal (routes are inherently literal templates).
// Attribute Policy property remains string so const string fields are valid attribute args;
// generation keys off syntax, not the attribute's compile-time string value.
// PageRegistry (task 239-001, evolved in task 556) is the single source of navigation destinations
// for Ctrl-K, the agent's navigate/site_map, and every generated menu component:
// - Navigable = true on [Page] has one meaning: this static-route page is a navigation destination
//   in PageRegistry.All (INavigationDestination), so Ctrl-K, Ask, WebMCP, and NavigationDestinations
//   may open it. Literal true/false only (syntax-keyed like Policy); anything else or a parameterized
//   primary route is TWE009 (fail-closed). A Navigable page with no [Nav] is legal and appears in no menu.
// - Menu membership is declared separately with [Nav(NavGroup.X, Order = n)] (AllowMultiple = true,
//   one per group). The application owns the NavGroup enum; each member declares its fixed
//   NavPlacement (Sidebar, SidebarBottom, Account) and optional Title via [NavGroupIn]. Enum
//   declaration order is group order; Order is position within that group only.
// - NavPlacement, NavGroupInAttribute, and NavAttribute live in TimeWarp.Architecture.Attributes so
//   every assembly shares one public enum type and Roslyn binds [Nav] / [NavGroupIn] semantically.
// - Generator holds no rendering rules: it records what was declared and emits PageRegistry.All,
//   PageRegistry.NavGroups, and PageRegistry.ForPlacement(NavPlacement). Each menu component asks
//   the registry for its own placement. Empty groups (for example flag-excluded pages or removed
//   slices) are omitted and are not an error.
// - Typed [Nav] build errors (all fail-closed diagnostics naming the fix):
//   - TWE016: [Nav] on a [Page] that is not Navigable = true.
//   - TWE017: [Nav] on a [Page] whose primary route has a parameter.
//   - TWE018: two pages with the same Order in one group (reported on every conflicting page).
//   - TWE019: the same group declared more than once on one page.
//   - TWE020: malformed [Nav] argument (non-enum group, enum member missing [NavGroupIn], or non-const Order).
// - Entries are generated static member reads (typeof + GetPageUrl/Title/NavIcon/Policy):
//   reflection-free, AOT/trim safe. PageRegistry.NavGroups reuses All[i] entries directly.
// - The registry is emitted only when the assembly declares at least one [Page], so assemblies
//   that merely carry the generator never need INavigableComponent's Icon type.
// Multi-route pages (task 096) — one [Page] with params additional routes, not stacked [Page]:
// - [Page("/clients", "/clients/revenue", "/clients/me-close")]. The first argument is the
//   PRIMARY route; the rest are ADDITIONAL routes. Stacked [Page] was rejected because each copy
//   could carry its own Policy/Navigable, so "which declaration owns the page" would need a rule;
//   one attribute keeps route + policy + opt-in in one place (same reason Navigable is a property).
//   AllowMultiple = false makes the language enforce it; TWE011 adds the teaching message.
// - Primary owns the page surface: GetPageUrl, IStaticRoute, RouteTemplate, PageRegistry, and the
//   TWE009 / TWE017 static-route judgments. Additional routes are emitted as [Route] aliases only —
//   never registry rows, never URL helpers — so a parameterized alias on a static navigable page
//   (e.g. /DesignSystem/{Part}) is fine.
// - PageRegistryEntry.RouteTemplates is init-only and lists every [Page] template, including
//   parameterized aliases. Nav match reads it. It is not a second registry row and not a URL
//   helper. The positional RouteTemplate stays the static primary.
// - Policy (TWE005) is per page, not per route: every route of the page is the same component.
// - An alias token named like an earlier route's token inherits its type when untyped ({ClientId}
//   after {ClientId:string}) and must agree when typed (else TWE011) — also between two aliases,
//   since the token gets one [Parameter] property. An alias-only token still gets that property,
//   since Blazor fails to bind a route value with no matching property.
// - TWE010: two routes of one page that Blazor treats as the same route (case-insensitive,
//   token-name-free shape), including a hand-written [Route] repeating a [Page] route. Distinct
//   hand-written [Route] aliases stay legal (the pre-096 workaround still compiles). Shape
//   normalization covers the {name} / {name:type} tokens RouteParam recognizes; catch-all ({*x}),
//   optional ({id?}) and parameterized-constraint tokens are not [Page] route grammar (no
//   [Parameter] is generated for them) and compare as literal text.
// - Errors (TWE005/010/011) are fail-closed: reported, and no page surface is emitted.
// - AgentActions (typeof list) names the catalog actions the agent may execute while this page is
//   on screen. Types are resolved with the semantic model and emitted fully qualified, so the
//   generated file needs none of the page file's usings. Every page that declares any (navigable
//   or not, parameterized or not) is a PageRegistry.ActionScopes row with all its route templates,
//   so the agent matches the current path to its page without a hand-written route list.
//   Each row also carries that page's Policy, Title, and Description (task 537) so site_map can
//   list a static action page that is not a menu row, and authorize it the same way as the menu.
// Incremental caching: PageModel is a value-equatable record (arrays by sequence) holding
// location-free PageDiagnostic and PageNavModel values; the Diagnostic is built in RegisterSourceOutput.
// A held Diagnostic/Location pins old SyntaxTrees and never compares equal, which made every edit
// re-run every step — and pages.Collect() would keep all of them alive in one cached array.
// Layout: this class only wires the pipeline. PageCollector builds PageModel (page-model.cs),
// PageNavCollector reads [Nav] placements and checks cross-page Order conflicts, and PageEmitter
// renders all source text.
#endregion

namespace TimeWarp.Architecture.Analyzers;

/// <summary>Source generator that emits [Route], navigation helpers, parameter props, and PageRegistry for [Page] and [Nav] Blazor pages.</summary>
[Generator]
public sealed class PageSourceGenerator : IIncrementalGenerator
{
  /// <summary>Registers incremental generator steps for [Page] surface and PageRegistry emission.</summary>
  public void Initialize(IncrementalGeneratorInitializationContext context)
  {
    IncrementalValueProvider<string> rootNamespace = context.AnalyzerConfigOptionsProvider.Select(
      static (p, _) => Sanitize(p.GlobalOptions.TryGetValue("build_property.RootNamespace", out string? ns) && !string.IsNullOrWhiteSpace(ns)
        ? ns!
        : "Generated"));

    context.RegisterSourceOutput(rootNamespace, static (spc, ns) =>
      spc.AddSource("PageAttribute.g.cs", SourceText.From(PageEmitter.BuildAttribute(ns), Encoding.UTF8)));

    IncrementalValuesProvider<PageModel> pages = context.SyntaxProvider.CreateSyntaxProvider(
      predicate: static (node, _) => node is ClassDeclarationSyntax c && c.AttributeLists.Any(),
      transform: static (ctx, _) => PageCollector.GetPage((ClassDeclarationSyntax)ctx.Node, ctx.SemanticModel))
      .Where(static p => p is not null)
      .Select(static (p, _) => p!);

    context.RegisterSourceOutput(pages.Combine(rootNamespace), static (spc, pair) =>
    {
      PageModel page = pair.Left;
      if (!page.Errors.IsEmpty)
      {
        foreach (PageDiagnostic error in page.Errors)
          spc.ReportDiagnostic(error.ToDiagnostic());
        return;
      }

      if (page.NavigableDiagnostic is not null)
        spc.ReportDiagnostic(page.NavigableDiagnostic.ToDiagnostic());

      foreach (PageDiagnostic navDiagnostic in page.NavDiagnostics)
        spc.ReportDiagnostic(navDiagnostic.ToDiagnostic());

      spc.AddSource($"{page.HintName}.Page.g.cs", SourceText.From(PageEmitter.Emit(page, pair.Right), Encoding.UTF8));
    });

    context.RegisterSourceOutput(pages.Collect().Combine(rootNamespace), static (spc, pair) =>
    {
      if (pair.Left.IsDefaultOrEmpty) return;

      foreach (PageDiagnostic duplicateOrder in PageNavCollector.FindDuplicateNavOrders(pair.Left))
        spc.ReportDiagnostic(duplicateOrder.ToDiagnostic());

      spc.AddSource("PageRegistry.g.cs", SourceText.From(PageEmitter.EmitRegistry(pair.Left, pair.Right), Encoding.UTF8));
    });
  }

  private static string Sanitize(string ns)
  {
    StringBuilder sb = new(ns.Length);
    foreach (char c in ns)
      sb.Append(char.IsLetterOrDigit(c) || c == '.' || c == '_' ? c : '_');
    return sb.ToString();
  }
}
