#region Purpose
// Generates the WebServerApiRoutePrefixes list the YARP ingress loops over, from the [ApiRoute]
// templates on hosted web-contracts operations — so the ingress route carve-outs cannot drift from
// the contracts.
#endregion

#region Design
// Opt-in via EnableIngressRouteGeneration (default false) so the Generators package can attach to a
// project without emitting this list unless the project is an ingress host.
// Scans referenced-assembly symbols (not the current compilation's syntax): the contracts live in
// web-contracts, a separate project from the AppHost/yarp that host the ingress. Discovery uses
// HostedRouteDiscovery.TryGetHostedOperation (linked shared source) — outer [ApiEndpoint] +
// nested Query/Command [ApiRoute] matched by FQN TimeWarp.Foundation.Features.ApiRouteAttribute via
// HostedRouteDiscovery.IsApiRouteAttribute; ClientOnly stays simple-name. ClientOnly
// on outer OR nested is excluded (those never reach the server, so they must not gain an ingress
// route).
// IngressWebContractAssemblies (semicolon/comma list) names the assemblies whose routes belong to
// Web.Server (web-contracts). Empty = every *marked* referenced assembly (parity with the
// FastEndpoint allow-list being required on servers; ingress hosts always name web-contracts).
// Discovery walks only [assembly: ApiEndpointsEmbedded] refs (shared HostedRouteDiscovery filter).
//
// GLOBAL NAMESPACE: the dotnet-new sourceName rewrite renames the
// template's root namespace per generated app but CANNOT reach generator output — a hardcoded
// namespace here would compile in this repo and break in every generated app whose consumer sits in
// a renamed namespace. A global-namespace type is reachable from any namespace, so the emitted class
// is namespace-agnostic by construction.
//
// ALWAYS emits when enabled, even with an empty result (ImmutableArray<string>.Empty): the AppHost's
// `foreach (var prefix in WebServerApiRoutePrefixes.All)` must compile in every feature-flag combo,
// including ones where no participating contract exists.
//
// Collapse: a route is reduced to its top-level `api/<segment>` prefix so five `api/identity/...`
// operations become one `/api/identity/{**catch-all}` ingress route whose literal segment outranks
// the Api.Server `/api/{**catch-all}`. A route whose first segment is not `api` is skipped — the
// Web.Server catch-all already serves everything non-api. Dedupe OrdinalIgnoreCase, sort Ordinal so
// the emitted list (and therefore the ingress config) is deterministic.
//
// Byte-stable emit: the file does not depend on discovery order, the machine, or the
// clock. Marked assemblies are walked by assembly name, ordinal. Routes inside that walk are sorted
// by template, then assembly name, before diagnostics are reported. Case-only prefix spellings
// collapse to the ordinal-least spelling (`api/Roles` wins over `api/roles`), then the distinct
// prefixes are sorted ordinal (uppercase before lowercase) and emitted as one literal per line.
// No timestamp, random id, or machine name is written. Configured assembly names and reserved
// prefixes are sorted ordinal before diagnostics, and foreign routes are sorted by template then
// assembly name, so a repeat run reports the same diagnostics in the same order.
// The on-disk file is UTF-8 with no BOM and ends with one LF. A raw string omits the newline
// before its closing quotes, so BuildSource adds that LF. The checked-in golden can then match
// editorconfig (lf, insert_final_newline) without a machine-dependent preamble.
//
// Diagnostics (both Warning; declared in AnalyzerReleases.Unshipped.md):
//   TWA0017 — a generated web prefix would shadow another server's route space: it equals or is a
//             parent of a hosted route in another *contracts* assembly (the Api.Server set), or a
//             web route's first segment collides with an IngressReservedPathPrefixes entry (grpc).
//   TWA0018 — a route cannot be collapsed to a top-level prefix (bare `api`, or a parameterized
//             second segment like `api/{id}`) — the ingress cannot own an ambiguous prefix.
//   TWA0019 — a name in IngressWebContractAssemblies matches no *marked* referenced assembly
//             (typo, AssemblyName override, template rename, or missing [assembly: ApiEndpointsEmbedded]):
//             the silent-empty trap this task exists to kill — every carve-out would vanish with no
//             signal. Reported per missing name.
// Location.None: the offending symbol lives in a referenced assembly with no syntax location here.
// Catches all exceptions (CA1031): a throwing generator would break the whole compilation.
// Execute: TWA0019: a configured contracts-assembly name that matches no *marked* reference is a
// silent-empty trap — every ingress carve-out would vanish with no signal (typo, AssemblyName
// override, template rename, or missing [assembly: ApiEndpointsEmbedded]). Align with discovery
// (GetMarkedReferencedAssemblies) and FastEndpoint TWE008. Report per missing name; generation
// still emits an (empty) All.
// Execute: Hosted web routes (source assemblies) and the collision set (other contracts
// assemblies).
// Execute: Collapse the web routes to top-level api/<segment> prefixes; TWA0018 on the
// non-derivable ones. Case-only duplicates keep the ordinal-least spelling, not whichever route was
// discovered first.
// Execute: Non-api (or empty) routes fall to the Web.Server catch-all; not an ingress carve-out.
// Execute: CA1031: a source generator must not throw into the compilation.
// ReportCollisions: (a) a web prefix P shadows a foreign hosted route T when T == P or T is under P
// (P + "/").
// ReportCollisions: (b) a web route whose first segment equals a reserved prefix (grpc) would be
// captured by the ingress ahead of the reserved server's own route.
// EnumerateHostedRoutes: Shared discovery: [ApiEndpoint] + nested Query/Command + [ApiRoute] +
// !ClientOnly.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[Generator]
public class IngressRoutePrefixGenerator : IIncrementalGenerator
{
  private const string ApiSegment = "api";
  private static readonly char[] SlashSeparator = { '/' };
  private static readonly char[] ListSeparators = { ';', ',' };

  private static readonly DiagnosticDescriptor RouteSpaceCollisionDiagnosticDescriptor = new
  (
    "TWA0017",
    "Ingress web prefix shadows another server's route space",
    "Generated ingress prefix '/{0}/{{**catch-all}}' shadows '{1}' owned by another server — the web catch-all would capture requests meant for {2}",
    "Design",
    DiagnosticSeverity.Warning,
    isEnabledByDefault: true
  );

  private static readonly DiagnosticDescriptor NonDerivablePrefixDiagnosticDescriptor = new
  (
    "TWA0018",
    "Ingress route prefix is not derivable",
    "Web-contracts route '{0}' cannot be collapsed to a top-level ingress prefix ({1}) — the ingress cannot own an ambiguous or parameterized top-level segment",
    "Design",
    DiagnosticSeverity.Warning,
    isEnabledByDefault: true
  );

  private static readonly DiagnosticDescriptor MissingContractsAssemblyDiagnosticDescriptor = new
  (
    "TWA0019",
    "Configured ingress contracts assembly not found among marked references",
    "Configured ingress contracts assembly '{0}' was not found among marked referenced assemblies ([assembly: ApiEndpointsEmbedded]) — no Web.Server ingress routes will be generated from it; check IngressWebContractAssemblies for a typo, a renamed/stale assembly name, or a missing marker",
    "Design",
    DiagnosticSeverity.Warning,
    isEnabledByDefault: true
  );

  public void Initialize(IncrementalGeneratorInitializationContext context)
  {
    IncrementalValueProvider<GenerationOptions> optionsIncrementalValueProvider = context.AnalyzerConfigOptionsProvider.Select(
      static (analyzerConfigOptionsProvider, _) => GenerationOptions.Read(analyzerConfigOptionsProvider.GlobalOptions));

    IncrementalValueProvider<(Compilation Compilation, GenerationOptions Options)> inputIncrementalValueProvider =
      context.CompilationProvider.Combine(optionsIncrementalValueProvider);

    context.RegisterSourceOutput(inputIncrementalValueProvider, static (sourceProductionContext, tuple) => Execute(sourceProductionContext, tuple.Compilation, tuple.Options));
  }

  private static void Execute(SourceProductionContext sourceProductionContext, Compilation compilation, GenerationOptions generationOptions)
  {
    if (!generationOptions.Enabled)
    {
      return;
    }

    try
    {
      if (generationOptions.SourceAssemblies.Count > 0)
      {
        var markedNames = HostedRouteDiscovery.GetMarkedReferencedAssemblies(compilation)
          .Select(static assemblySymbol => assemblySymbol.Name)
          .ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (string configured in generationOptions.SourceAssemblies.OrderBy(static name => name, StringComparer.Ordinal))
        {
          if (!markedNames.Contains(configured))
          {
            sourceProductionContext.ReportDiagnostic(Diagnostic.Create(MissingContractsAssemblyDiagnosticDescriptor, Location.None, configured));
          }
        }
      }

      List<HostedRoute> webRoutes = [];
      List<HostedRoute> foreignRoutes = [];

      foreach (IAssemblySymbol assemblySymbol in HostedRouteDiscovery.GetMarkedReferencedAssemblies(compilation)
        .OrderBy(static assemblySymbol => assemblySymbol.Name, StringComparer.Ordinal))
      {
        bool isSource = generationOptions.SourceAssemblies.Count == 0
          || generationOptions.SourceAssemblies.Contains(assemblySymbol.Name);

        foreach (HostedRoute hostedRoute in EnumerateHostedRoutes(assemblySymbol))
        {
          if (isSource)
          {
            webRoutes.Add(hostedRoute);
          }
          else
          {
            foreignRoutes.Add(hostedRoute);
          }
        }
      }

      Dictionary<string, string> canonicalPrefixes = new(StringComparer.OrdinalIgnoreCase);

      foreach (HostedRoute routeHostedRoute in webRoutes
        .OrderBy(static hostedRoute => hostedRoute.Template, StringComparer.Ordinal)
        .ThenBy(static hostedRoute => hostedRoute.AssemblyName, StringComparer.Ordinal))
      {
        string[] segments = routeHostedRoute.Template.Trim('/').Split(SlashSeparator, StringSplitOptions.RemoveEmptyEntries);

        if (segments.Length == 0 || !segments[0].Equals(ApiSegment, StringComparison.OrdinalIgnoreCase))
        {
          continue;
        }

        if (segments.Length == 1)
        {
          sourceProductionContext.ReportDiagnostic(Diagnostic.Create(NonDerivablePrefixDiagnosticDescriptor, Location.None, routeHostedRoute.Template, "bare 'api' with no top-level segment"));
          continue;
        }

        if (segments[1].Contains('{', StringComparison.Ordinal))
        {
          sourceProductionContext.ReportDiagnostic(Diagnostic.Create(NonDerivablePrefixDiagnosticDescriptor, Location.None, routeHostedRoute.Template, "parameterized second segment"));
          continue;
        }

        string prefix = ApiSegment + "/" + segments[1];
        if (canonicalPrefixes.TryGetValue(prefix, out string? existing)
          && existing is not null
          && string.CompareOrdinal(existing, prefix) <= 0)
        {
          continue;
        }

        canonicalPrefixes[prefix] = prefix;
      }

      SortedSet<string> prefixesSortedSet = new(canonicalPrefixes.Values, StringComparer.Ordinal);

      ReportCollisions(sourceProductionContext, prefixesSortedSet, foreignRoutes, webRoutes, generationOptions.ReservedPrefixes);

      sourceProductionContext.AddSource(
        "WebServerApiRoutePrefixes.g.cs",
        SourceText.From(BuildSource(prefixesSortedSet), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)));
    }
    catch (Exception exception)
    {
      sourceProductionContext.ReportDiagnostic(Diagnostic.Create(
        DiagnosticDescriptors.SourceGeneratorLogDiagnosticDescriptor,
        Location.None,
        $"IngressRoutePrefixGenerator error: {exception.Message}"));
    }
  }

  private static void ReportCollisions
  (
    SourceProductionContext sourceProductionContext,
    SortedSet<string> prefixesSortedSet,
    List<HostedRoute> foreignRoutes,
    List<HostedRoute> webRoutes,
    ImmutableArray<string> reservedPrefixes
  )
  {
    foreach (string prefix in prefixesSortedSet)
    {
      string prefixSlash = prefix + "/";
      foreach (HostedRoute foreignHostedRoute in foreignRoutes
        .OrderBy(static hostedRoute => hostedRoute.Template, StringComparer.Ordinal)
        .ThenBy(static hostedRoute => hostedRoute.AssemblyName, StringComparer.Ordinal))
      {
        string template = foreignHostedRoute.Template.Trim('/');
        if (template.Equals(prefix, StringComparison.OrdinalIgnoreCase)
          || template.StartsWith(prefixSlash, StringComparison.OrdinalIgnoreCase))
        {
          sourceProductionContext.ReportDiagnostic(Diagnostic.Create(RouteSpaceCollisionDiagnosticDescriptor, Location.None, prefix, foreignHostedRoute.Template, foreignHostedRoute.AssemblyName));
        }
      }
    }

    if (reservedPrefixes.Length > 0)
    {
      foreach (HostedRoute hostedRoute in webRoutes
        .OrderBy(static hostedRoute => hostedRoute.Template, StringComparer.Ordinal)
        .ThenBy(static hostedRoute => hostedRoute.AssemblyName, StringComparer.Ordinal))
      {
        string[] segments = hostedRoute.Template.Trim('/').Split(SlashSeparator, StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0)
        {
          continue;
        }

        foreach (string reserved in reservedPrefixes.OrderBy(static prefix => prefix, StringComparer.Ordinal))
        {
          if (segments[0].Equals(reserved, StringComparison.OrdinalIgnoreCase))
          {
            sourceProductionContext.ReportDiagnostic(Diagnostic.Create(RouteSpaceCollisionDiagnosticDescriptor, Location.None, segments[0], hostedRoute.Template, $"the reserved '{reserved}' prefix"));
          }
        }
      }
    }
  }

  private static IEnumerable<HostedRoute> EnumerateHostedRoutes(IAssemblySymbol assemblySymbol)
  {
    foreach (INamespaceSymbol namespaceSymbol in HostedRouteDiscovery.GetAllNamespaces(assemblySymbol.GlobalNamespace))
    {
      foreach (INamedTypeSymbol namedTypeSymbol in namespaceSymbol.GetTypeMembers())
      {
        if (!HostedRouteDiscovery.TryGetHostedOperation(namedTypeSymbol, out HostedOperationInfo hostedOperationInfo))
        {
          continue;
        }

        yield return new HostedRoute(hostedOperationInfo.RouteTemplate, assemblySymbol.Name);
      }
    }
  }

  private static string BuildSource(SortedSet<string> prefixesSortedSet)
  {
    string body = prefixesSortedSet.Count == 0
      ? "ImmutableArray<string>.Empty"
      : "ImmutableArray.Create(\n"
        + string.Join(",\n", prefixesSortedSet.Select(p => $"    \"{p}\"")) + ")";

    string source = $$"""
      // <auto-generated/>
      #nullable enable
      using System.Collections.Immutable;

      /// <summary>
      /// Top-level '/api/&lt;segment&gt;' prefixes owned by Web.Server, derived from the hosted
      /// web-contracts [ApiRoute] templates (task 107). The YARP ingress loops over <see cref="All"/>
      /// to declare its Web.Server carve-outs, so the ingress cannot drift from the contracts.
      /// Emitted in the global namespace on purpose (see IngressRoutePrefixGenerator Design region).
      /// </summary>
      public static class WebServerApiRoutePrefixes
      {
        /// <summary>The distinct top-level api prefixes, sorted ordinally.</summary>
        public static readonly ImmutableArray<string> All = {{body}};
      }
      """;

    return source.Length > 0 && source[^1] == '\n' ? source : source + "\n";
  }

  private readonly struct HostedRoute
  {
    public HostedRoute(string template, string assemblyName)
    {
      Template = template;
      AssemblyName = assemblyName;
    }

    public string Template { get; }
    public string AssemblyName { get; }
  }

  private sealed class GenerationOptions
  {
    private GenerationOptions(bool enabled, ImmutableHashSet<string> sourceAssemblies, ImmutableArray<string> reservedPrefixes)
    {
      Enabled = enabled;
      SourceAssemblies = sourceAssemblies;
      ReservedPrefixes = reservedPrefixes;
    }

    public bool Enabled { get; }
    public ImmutableHashSet<string> SourceAssemblies { get; }
    public ImmutableArray<string> ReservedPrefixes { get; }

    public static GenerationOptions Read(AnalyzerConfigOptions globalAnalyzerConfigOptions)
    {
      bool enabled = false;
      if (globalAnalyzerConfigOptions.TryGetValue("build_property.EnableIngressRouteGeneration", out string? enabledValue)
        && bool.TryParse(enabledValue, out bool parsed))
      {
        enabled = parsed;
      }

      var sourceAssemblies = ReadList(globalAnalyzerConfigOptions, "build_property.IngressWebContractAssemblies")
        .ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);

      var reservedPrefixes = ReadList(globalAnalyzerConfigOptions, "build_property.IngressReservedPathPrefixes")
        .ToImmutableArray();

      return new GenerationOptions(enabled, sourceAssemblies, reservedPrefixes);
    }

    private static IEnumerable<string> ReadList(AnalyzerConfigOptions globalAnalyzerConfigOptions, string key)
    {
      if (globalAnalyzerConfigOptions.TryGetValue(key, out string? value) && !string.IsNullOrWhiteSpace(value))
      {
        return value.Split(ListSeparators, StringSplitOptions.RemoveEmptyEntries)
          .Select(part => part.Trim())
          .Where(part => part.Length > 0);
      }

      return Array.Empty<string>();
    }
  }
}
