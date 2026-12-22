#region Purpose
// Generates FastEndpoint classes from [ApiEndpoint] contract types in referenced assemblies.
#endregion

#region Design
// Opt-in via the EnableApiEndpointGeneration MSBuild property (default false) so any project can
// reference the analyzers package without silently emitting endpoints.
// Scans referenced-assembly symbols rather than the current compilation's syntax: contracts live
// in a separate project from the server that hosts the generated endpoints.
// OpenAPI summary and description come from [Operation] on the request (EndpointEmitModel), never
// from an XML doc comment, so no documentation file is read and the host passes none.
// Host discovery walks only refs stamped [assembly: ApiEndpointsEmbedded] — MSBuild passes the
// transitive closure, so without the marker every framework namespace tree would be walked.
// Product contracts apply the public attributes-package marker; this generator also stamps an
// internal copy when the current compilation declares [ApiEndpoint] (test harness).
// ApiEndpointContractAssemblies (semicolon-separated AssemblyName values, e.g. web-contracts) is
// required when generation is enabled: it is an allow-list, not a docs namespace. Empty, typo, or
// unmarked names report TWE008 (Error) and emit nothing — TWA0019-style fail-closed.
// Equatable FastEndpointGenerationOptions + content-equal EndpointEmitModel so .Collect does not rebuild
// every *Endpoint.g.cs on unrelated host edits.
// Reports SG002 once per batch when FastEndpoints/BaseFastEndpoint are absent — feature flags
// can strip those references while the generator package remains attached.
// Catches all exceptions (CA1031): a throwing generator would break the entire compilation.
// Request type is Query or Command per metadata.RequestTypeName; HTTP verb comes from resolved
// enum member name (not the underlying int). Fail-closed verbs (TWE007): never default
// an unknown verb to Get — report and skip that contract.
// Missing nested Query/Command → TWE002, no emission.
// Auth:
// [EndpointAuthorize] → Policies/Roles/AuthSchemes; [EndpointAllowAnonymous] → AllowAnonymous;
// NEITHER attribute → emit nothing (FastEndpoints requires authentication by default).
// The anonymous reason is copied into EndpointSummary.Description so OpenAPI states the
// public choice instead of looking like a forgotten 401. Authorized endpoints keep the
// 401/403 metadata FastEndpoints adds when the verb is not anonymous.
// Empty request DTOs (no public properties) get EmptyRequestBinder — FE's default binder rejects them.
// Summary/Description only — no weather-specific ExampleRequest.
// OpenAPI feature grouping: FE Tags is endpoint-filter metadata only (no relationship with
// OpenAPI tags — see FastEndpoints configuration docs). Scalar sidebar groups by OpenAPI
// operation tags, so emission pairs Tags(...) with Description(d => d.WithTags(...)).
// Leaf feature Id comes from EndpointEmitModel (…Features.Admin.Roles → "Roles").
// Per-compilation route conflict via equatable models plus Collect and in-batch group-by
// (Route, HttpVerb). TWE003 on ALL parties; generate NONE of a conflict group. No static
// ConcurrentDictionary / RouteRegistry — IDE incremental and multi-project compiler-server
// runs cannot self-conflict or cross-pollute.
// Discovery via HostedRouteDiscovery (linked shared source); [ClientOnlyContract] on
// outer or nested skips generation (TWA0020 flags the contradiction in convention analyzers).
// The base type is always BaseFastEndpoint (the EndpointType override is deleted).
// Layout: this class wires the pipeline and runs the per-batch diagnostics (ProcessBatch).
// FastEndpointCollector discovers models, FastEndpointGenerationOptions reads MSBuild options,
// and FastEndpointEmitter renders all source text.
// Initialize: Generator is disabled by default. Consumers must explicitly set
// <EnableApiEndpointGeneration>true</EnableApiEndpointGeneration> (or via their feature flag
// system) in their .csproj / Directory.Build.props.
// Initialize: Attribute type + assembly stamp together (unlike TypedId post-init of the attribute
// class on every compilation). Servers that only consume marked refs must not grow an extra
// generated file on every host edit.
// Initialize: MSBuild properties controlling generation. Default Enable=false (opt-in).
// ApiEndpointContractAssemblies is required when enabled (AssemblyName allow-list).
// Initialize: Discover equatable emit models (no INamedTypeSymbol in the collected model).
// ProcessBatch: Phase 1: per-contract shape diagnostics (TWE002 / TWE007); only valid models emit.
// ProcessBatch: Phase 2: route+verb conflict groups — TWE003 on ALL parties; generate NONE of the
// group.
// ProcessBatch: CA1031: Source generators must be resilient
#endregion

namespace TimeWarp.Architecture.Analyzers;

[Generator]
public class FastEndpointSourceGenerator : IIncrementalGenerator
{

  public void Initialize(IncrementalGeneratorInitializationContext context)
  {
    IncrementalValueProvider<bool> stampMarkerIncrementalValueProvider =
      context.CompilationProvider.Select(
        static (compilation, _) => HostedRouteDiscovery.CompilationDeclaresApiEndpoint(compilation));

    context.RegisterSourceOutput(stampMarkerIncrementalValueProvider, static (sourceProductionContext, shouldStamp) =>
    {
      if (!shouldStamp)
      {
        return;
      }

      sourceProductionContext.AddSource("ApiEndpointsEmbeddedAttribute.g.cs", SourceText.From(FastEndpointEmitter.MarkerAttributeSource, Encoding.UTF8));
      sourceProductionContext.AddSource("ApiEndpointsEmbedded.g.cs", SourceText.From(FastEndpointEmitter.MarkerSource, Encoding.UTF8));
    });

    IncrementalValueProvider<FastEndpointGenerationOptions> generationOptionsIncrementalValueProvider =
      context.AnalyzerConfigOptionsProvider.Select(
        static (analyzerConfigOptionsProvider, _) => FastEndpointGenerationOptions.Read(analyzerConfigOptionsProvider.GlobalOptions));

    IncrementalValueProvider<ImmutableArray<string>> missingContractAssembliesIncrementalValueProvider =
      context.CompilationProvider
        .Combine(generationOptionsIncrementalValueProvider)
        .Select(static (tuple, _) => FastEndpointCollector.FindMissingContractAssemblies(tuple.Left, tuple.Right));

    context.RegisterSourceOutput(missingContractAssembliesIncrementalValueProvider, static (sourceProductionContext, missing) =>
    {
      foreach (string detail in missing)
      {
        sourceProductionContext.ReportDiagnostic(Diagnostic.Create(
          DiagnosticDescriptors.ApiEndpointContractAssembliesInvalidDiagnosticDescriptor,
          Location.None,
          detail));
      }
    });

    IncrementalValuesProvider<EndpointEmitModel> candidatesIncrementalValuesProvider =
      context.CompilationProvider
        .Combine(generationOptionsIncrementalValueProvider)
        .SelectMany(
          static (tuple, _) =>
          {
            (Compilation compilation, FastEndpointGenerationOptions genFastEndpointGenerationOptions) = tuple;
            if (!genFastEndpointGenerationOptions.Enabled || genFastEndpointGenerationOptions.ContractAssemblies.IsDefaultOrEmpty)
            {
              return ImmutableArray<EndpointEmitModel>.Empty;
            }

            return FastEndpointCollector.DiscoverCandidates(compilation, genFastEndpointGenerationOptions.ContractAssemblies);
          });

    IncrementalValueProvider<ImmutableArray<EndpointEmitModel>> batchIncrementalValueProvider = candidatesIncrementalValuesProvider.Collect();

    IncrementalValueProvider<bool> fastEndpointsAvailableIncrementalValueProvider =
      context.CompilationProvider.Select(
        static (compilation, _) =>
        {
          INamedTypeSymbol? fastEndpointsNamedTypeSymbol =
            compilation.GetTypeByMetadataName("FastEndpoints.IEndpoint");
          INamedTypeSymbol? baseFastEndpointNamedTypeSymbol =
            compilation.GetTypeByMetadataName("TimeWarp.Foundation.Features.BaseFastEndpoint`2");
          return fastEndpointsNamedTypeSymbol is not null && baseFastEndpointNamedTypeSymbol is not null;
        });

    IncrementalValueProvider<(ImmutableArray<EndpointEmitModel> Models, bool FeAvailable, FastEndpointGenerationOptions Options)> inputIncrementalValueProvider =
      batchIncrementalValueProvider.Combine(fastEndpointsAvailableIncrementalValueProvider).Combine(generationOptionsIncrementalValueProvider)
        .Select(static (tuple, _) =>
        {
          ((ImmutableArray<EndpointEmitModel> models, bool feAvailable), FastEndpointGenerationOptions fastEndpointGenerationOptions) = tuple;
          return (models, feAvailable, fastEndpointGenerationOptions);
        });

    context.RegisterSourceOutput(inputIncrementalValueProvider, static (sourceProductionContext, data) => ProcessBatch(sourceProductionContext, data.Models, data.FeAvailable, data.Options));
  }

  private static void ProcessBatch(
    SourceProductionContext sourceProductionContext,
    ImmutableArray<EndpointEmitModel> models,
    bool feAvailable,
    FastEndpointGenerationOptions fastEndpointGenerationOptions)
  {
    if (!fastEndpointGenerationOptions.Enabled)
    {
      return;
    }

    if (!feAvailable)
    {
      sourceProductionContext.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.MissingFastEndpointsDiagnosticDescriptor, Location.None));
      return;
    }

    try
    {
      var emitCandidates = new List<EndpointEmitModel>();

      foreach (EndpointEmitModel endpointEmitModel in models)
      {
        if (endpointEmitModel.MissingQueryOrCommand)
        {
          sourceProductionContext.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.ApiEndpointMissingQueryDiagnosticDescriptor,
            Location.None,
            endpointEmitModel.ClassName));
          continue;
        }

        if (endpointEmitModel.VerbUnresolved || string.IsNullOrEmpty(endpointEmitModel.HttpVerb) || string.IsNullOrWhiteSpace(endpointEmitModel.Route))
        {
          sourceProductionContext.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.ApiEndpointUnknownHttpVerbDiagnosticDescriptor,
            Location.None,
            endpointEmitModel.ClassName,
            string.IsNullOrEmpty(endpointEmitModel.UnresolvedVerbDisplay)
              ? (string.IsNullOrWhiteSpace(endpointEmitModel.Route) ? "<empty route>" : "<missing>")
              : endpointEmitModel.UnresolvedVerbDisplay));
          continue;
        }

        emitCandidates.Add(endpointEmitModel);
      }

      var groups = emitCandidates
        .GroupBy(static endpointEmitModel => (endpointEmitModel.Route, endpointEmitModel.HttpVerb), RouteVerbComparer.InstanceRouteVerbComparer)
        .ToList();

      foreach (IGrouping<(string Route, string HttpVerb), EndpointEmitModel> groupGrouping in groups)
      {
        var parties = groupGrouping.ToList();
        if (parties.Count > 1)
        {
          string allNames = string.Join(", ", parties.Select(static endpointEmitModel => endpointEmitModel.ClassName).OrderBy(static n => n, StringComparer.Ordinal));
          foreach (EndpointEmitModel partyEndpointEmitModel in parties)
          {
            sourceProductionContext.ReportDiagnostic(Diagnostic.Create(
              DiagnosticDescriptors.ApiEndpointRouteConflictDiagnosticDescriptor,
              Location.None,
              partyEndpointEmitModel.Route,
              partyEndpointEmitModel.HttpVerb,
              allNames));
          }

          continue;
        }

        EndpointEmitModel modelEndpointEmitModel = parties[0];
        string endpointClass = FastEndpointEmitter.GenerateEndpointClass(modelEndpointEmitModel);
        string fileName = $"{modelEndpointEmitModel.ClassName}Endpoint.g.cs";
        sourceProductionContext.AddSource(fileName, SourceText.From(endpointClass, Encoding.UTF8));
      }
    }
    catch (Exception exception)
    {
      sourceProductionContext.ReportDiagnostic(Diagnostic.Create(
        DiagnosticDescriptors.SourceGeneratorLogDiagnosticDescriptor,
        Location.None,
        $"Error generating endpoints: {exception.Message}"));
    }
  }

  private sealed class RouteVerbComparer : IEqualityComparer<(string Route, string HttpVerb)>
  {
    public static readonly RouteVerbComparer InstanceRouteVerbComparer = new();

    public bool Equals((string Route, string HttpVerb) x, (string Route, string HttpVerb) y)
      => string.Equals(x.Route, y.Route, StringComparison.Ordinal)
         && string.Equals(x.HttpVerb, y.HttpVerb, StringComparison.Ordinal);

    public int GetHashCode((string Route, string HttpVerb) obj)
      => HashCode.Combine(
        StringComparer.Ordinal.GetHashCode(obj.Route),
        StringComparer.Ordinal.GetHashCode(obj.HttpVerb));
  }
}
