#region Purpose
// Authoritative registry of TWE / SG diagnostic IDs for TimeWarp Architecture generators.
#endregion

#region Design
// Centralized so IDs stay unique and stable across generators. This file is
// the SSOT for TWE/SG — page/typed-id/FastEndpoint/ingress generators reference these descriptors
// rather than declaring private copies (SG001 was previously dual-declared).
// TWE001 / TWE004 were never reported and are deleted (IDs reserved — do not reuse without a
// deliberate new meaning). TWE002 (missing Query/Command) and TWE007 (unknown verb) are wired in
// FastEndpointSourceGenerator; TWE003 is per-compilation route conflict (all parties, no emit).
// TWE008 is the FastEndpoint fail-closed allow-list (TWA0019-style): EnableApiEndpointGeneration
// requires ApiEndpointContractAssemblies AssemblyName values that match marked referenced
// assemblies — empty/typo/unmarked must not silently emit nothing.
// TWA* convention IDs live in the convention-analyzers package, not here (ingress TWA0017–0019
// are the historical exception, declared on IngressRoutePrefixGenerator).
// TWE009 is the [Page] Navigable opt-in contract: a registry destination needs a static route and
// a literal bool (syntax-keyed generator), otherwise the page would silently miss the registry.
// TWE010/TWE011 are the [Page] multi-route contract: two route templates on one page
// that Blazor would treat as the same route (TWE010), and route declarations the generator cannot
// emit faithfully — stacked [Page], a non-literal additional route, or a token whose type disagrees
// with an earlier route of the page (TWE011). Both are fail-closed: the page surface is not generated.
// TWE012/TWE013/TWE014 are retired and reserved — do not reuse. They were the
// [Offerable] contract of the server-offers model, which listed actions x items
// with pre-filled arguments; it was replaced by typed availability flags on the read contracts and
// page-scoped actions, so no generator reports them. Reusing an ID would give old build logs and
// suppressions a different meaning.
// TWE015 is the [ContractState] contract: a contract the generator cannot turn into an ActionSet (no single
// Query/Command plus Response, no public parameterless request constructor, a name a hand-written member already
// uses), a DraftRequests type that is not a listed contract, or missing web-spa infrastructure (IBaseAction,
// DefaultApiHandler, the API service, IConfirmationService for a [Destructive] contract). Fail-closed per contract.
// TWE016–TWE020 are the typed [Nav] placement contract: [Nav] requires [Page(..., Navigable = true)]
// (TWE016) on a static primary route (TWE017), unique Order per group across pages (TWE018), at most one [Nav]
// per group on one page (TWE019), and a valid [NavGroupIn]-annotated enum member plus constant int Order (TWE020).
// TWE021 is the domain model contract (task 585): a class model that applies the TimeWarp domain profile
// but uses a shape the domain and EF mapping generators do not emit (DomainModelReader lists the rules).
// TWE022 is the strict ownership contract (task 724): a model that opts in has an ownership graph the
// matrix rejects, or a delete tag the matrix does not allow. Fail-closed per model: nothing is generated
// from it, and the message names the rule it breaks. A strict model reports TWE022 even when TWE021 also fires.
// Severity: generation-contract violations (TWE002/003/007/008/009/010/011/015/016/017/018/019/020/021/022, TWE005/006) are Errors so a broken
// endpoint/page/id fails the build; SG* are Warnings (resilience / missing deps / log).
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal static class DiagnosticDescriptors
{

  public static readonly DiagnosticDescriptor ApiEndpointMissingQueryDiagnosticDescriptor = new(
    id: "TWE002",
    title: "Missing Query/Command class",
    messageFormat: "No Query or Command class found in {0}",
    category: "ApiEndpoint",
    DiagnosticSeverity.Error,
    isEnabledByDefault: true);

  public static readonly DiagnosticDescriptor ApiEndpointRouteConflictDiagnosticDescriptor = new(
    id: "TWE003",
    title: "Route conflict detected",
    messageFormat: "Route '{0}' with HTTP method '{1}' is claimed by multiple [ApiEndpoint] contracts: {2}",
    category: "ApiEndpoint",
    DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Each route+verb pair may be hosted by at most one contract. All parties in a conflict group are reported and none of them are generated.");

  public static readonly DiagnosticDescriptor PageInvalidPolicyDiagnosticDescriptor = new(
    id: "TWE005",
    title: "Invalid [Page] Policy argument",
    messageFormat: "[Page] Policy must be a const field reference (e.g. Policies.SettingsEdit), not a string literal, nameof(...), or other expression. Omit Policy for Policies.Anonymous.",
    category: "Page",
    DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Pit of success: product policy constants are the single source of truth for registered policy names. Identifier glue and string literals silently mis-authorize.");

  public static readonly DiagnosticDescriptor PageInvalidNavigableDiagnosticDescriptor = new(
    id: "TWE009",
    title: "Invalid [Page] Navigable opt-in",
    messageFormat: "[Page] Navigable on '{0}' {1}; the page is not added to PageRegistry",
    category: "Page",
    DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Fail-closed: a navigation destination must be reachable without arguments (static route, IStaticRoute) and the opt-in must be the literal true or false.");

  public static readonly DiagnosticDescriptor PageDuplicateRouteDiagnosticDescriptor = new(
    id: "TWE010",
    title: "Duplicate [Page] route",
    messageFormat: "Route '{1}' on '{0}' duplicates another route of the same page; no page surface is generated",
    category: "Page",
    DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Fail-closed: two routes of one page that differ only by case or token names are the same Blazor route (ambiguous match at runtime). Applies to the primary route, [Page] additional routes, and hand-written [Route] attributes on the same declaration.");

  public static readonly DiagnosticDescriptor PageConflictingRouteDeclarationDiagnosticDescriptor = new(
    id: "TWE011",
    title: "Conflicting [Page] route declaration",
    messageFormat: "[Page] on '{0}' {1}; no page surface is generated",
    category: "Page",
    DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Fail-closed: one [Page] per page, with the primary route first and additional routes as further string-literal arguments; a route token shared with an earlier route keeps that route's type.");

  public static readonly DiagnosticDescriptor ContractStateInvalidDiagnosticDescriptor = new(
    id: "TWE015",
    title: "[ContractState] cannot generate an action set",
    messageFormat: "[ContractState] on '{0}': {1}",
    category: "ContractState",
    DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Each [ContractState] contract needs one nested Query or Command with a public parameterless constructor and a nested Response, and no hand-written member of the same name on the state. DraftRequests lists only contracts of the attribute.");

  public static readonly DiagnosticDescriptor PageNavRequiresNavigableDiagnosticDescriptor = new(
    id: "TWE016",
    title: "[Nav] requires [Page(..., Navigable = true)]",
    messageFormat: "[Nav] on '{0}' requires [Page(..., Navigable = true)]; add Navigable = true to [Page] or remove [Nav]",
    category: "Page",
    DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Fail-closed: only navigable pages can appear in a navigation menu. Set Navigable = true on [Page] or remove [Nav].");

  public static readonly DiagnosticDescriptor PageNavParameterizedRouteDiagnosticDescriptor = new(
    id: "TWE017",
    title: "[Nav] cannot list a parameterized primary route",
    messageFormat: "[Nav] on '{0}' cannot list parameterized primary route '{1}'; remove [Nav] or move the route parameter to an alias route",
    category: "Page",
    DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Fail-closed: a menu entry must navigate without route arguments. Remove [Nav] or make the primary route static and put parameters on an alias route.");

  public static readonly DiagnosticDescriptor PageNavDuplicateOrderDiagnosticDescriptor = new(
    id: "TWE018",
    title: "Duplicate [Nav] Order within a navigation group",
    messageFormat: "[Nav] on '{0}' uses Order {1} in group '{2}', which is also used by '{3}'; assign a distinct Order within '{2}'",
    category: "Page",
    DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Fail-closed: every page in a navigation group must declare a unique Order so menu order is deterministic.");

  public static readonly DiagnosticDescriptor PageNavDuplicateGroupDiagnosticDescriptor = new(
    id: "TWE019",
    title: "Duplicate [Nav] group on one page",
    messageFormat: "[Nav] on '{0}' declares group '{1}' more than once; remove the duplicate [Nav] attribute",
    category: "Page",
    DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Fail-closed: a page may carry multiple [Nav] attributes for different groups, but at most one per group.");

  public static readonly DiagnosticDescriptor PageNavInvalidDeclarationDiagnosticDescriptor = new(
    id: "TWE020",
    title: "Invalid [Nav] declaration",
    messageFormat: "[Nav] on '{0}' {1}; pass an enum member annotated with [NavGroupIn(NavPlacement.…)] and a compile-time int Order",
    category: "Page",
    DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Fail-closed: [Nav] requires a typed enum member marked with [NavGroupIn(NavPlacement.…)] and an optional compile-time int Order.");

  public static readonly DiagnosticDescriptor DomainModelUnsupportedDiagnosticDescriptor = new(
    id: "TWE021",
    title: "Class model shape the domain generators do not emit",
    messageFormat: "{0}",
    category: "DomainModel",
    DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Fail-closed: a class model that applies the TimeWarpDomain profile is generated whole or not at all.");

  public static readonly DiagnosticDescriptor DomainModelOwnershipDiagnosticDescriptor = new(
    id: "TWE022",
    title: "Domain model ownership graph is not valid",
    messageFormat: "{0}",
    category: "DomainModel",
    DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Fail-closed: a strict TimeWarpDomain model is generated whole or not at all. The message names the ownership rule.");

  public static readonly DiagnosticDescriptor TypedIdInvalidShapeDiagnosticDescriptor = new(
    id: "TWE006",
    title: "Invalid [TypedId] target",
    messageFormat: "'{0}' is marked [TypedId] but is not a readonly partial record struct; no id surface (New/From/JsonConverter) is generated and JSON serialization would fail open",
    category: "TypedId",
    DiagnosticSeverity.Error,
    isEnabledByDefault: true);

  public static readonly DiagnosticDescriptor ApiEndpointUnknownHttpVerbDiagnosticDescriptor = new(
    id: "TWE007",
    title: "Unresolvable route or HttpVerb",
    messageFormat: "Contract '{0}' has an unresolvable route or HttpVerb ('{1}'); require [ApiRoute] with a non-empty template and a verb in: Get, Post, Put, Delete, Patch, Head, Options — no endpoint is generated",
    category: "ApiEndpoint",
    DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Fail-closed: missing/empty ApiRoute or unknown verb never defaults to Get or silent skip.");

  public static readonly DiagnosticDescriptor ApiEndpointContractAssembliesInvalidDiagnosticDescriptor = new(
    id: "TWE008",
    title: "ApiEndpointContractAssemblies is missing or does not match a marked contracts assembly",
    messageFormat: "EnableApiEndpointGeneration requires ApiEndpointContractAssemblies as an allow-list of AssemblyName values: {0}",
    category: "ApiEndpoint",
    DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Fail-closed: an empty, mistyped, or unmarked allow-list must not silently emit no endpoints. Use the AssemblyName (web-contracts, api-contracts), not the namespace.");

  public static readonly DiagnosticDescriptor SourceGeneratorLogDiagnosticDescriptor = new(
    id: "SG001",
    title: "Source Generator Log",
    messageFormat: "{0}",
    category: "SourceGenerator",
    DiagnosticSeverity.Warning,
    isEnabledByDefault: true);

  public static readonly DiagnosticDescriptor MissingFastEndpointsDiagnosticDescriptor = new(
    id: "SG002",
    title: "Missing FastEndpoints dependencies",
    messageFormat: "EnableApiEndpointGeneration is set to true, but FastEndpoints or BaseFastEndpoint could not be found in the compilation. Ensure the api feature and required packages are referenced.",
    category: "SourceGenerator",
    DiagnosticSeverity.Warning,
    isEnabledByDefault: true);

  public static readonly DiagnosticDescriptor TypedIdBclGeneratorErrorDiagnosticDescriptor = new(
    id: "SG010",
    title: "TypedId generator error",
    messageFormat: "Error generating TypedId BCL surface for {0}: {1}",
    category: "SourceGenerator",
    DiagnosticSeverity.Warning,
    isEnabledByDefault: true);

  public static readonly DiagnosticDescriptor TypedIdEfGeneratorErrorDiagnosticDescriptor = new(
    id: "SG011",
    title: "TypedId EF generator error",
    messageFormat: "Error generating TypedId EF converters: {0}",
    category: "SourceGenerator",
    DiagnosticSeverity.Warning,
    isEnabledByDefault: true);
}
