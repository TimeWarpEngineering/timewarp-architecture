#region Purpose
// Emits [ApiRoute] members on partial contract types,
// and copies [Operation] name, description, group, and tool hints onto that partial when the request carries them.
// The marker attribute is a public type in TimeWarp.Foundation.Features (same namespace as
// IApiRequest / HttpVerb) via RegisterPostInitializationOutput, then discovered with
// ForAttributeWithMetadataName. FastEndpoint/ingress match the same FQN — not per-consumer
// RootNamespace internals, and not simple-name string match.
#endregion

#region Design
// Attributes are public in TimeWarp.Foundation.Features so ForAttributeWithMetadataName can key a
// metadata name that does not vary with the generated app's RootNamespace sourceName
// rewrite leaves TimeWarp.Foundation.* intact) and a foreign ApiRouteAttribute cannot collide.
// Discovery is one ForAttributeWithMetadataName per metadata name; the predicate requires a partial
// class (records/structs are skipped). The pipeline is collected and merged into an
// equatable record struct ContractTarget (ImmutableArray parts) so trivia-only re-transforms do not re-emit,
// and one `{fqn}.g.cs` per type avoids AllowMultiple hint-name collisions. Extra same-kind
// attributes on one type are ignored after the first successful ContractPart (first-wins) so that merged
// file stays compilable; multi-route member APIs are out of scope.
// Static templates emit `GetRoute => RouteTemplate` (no interpolation). Parameterized templates
// emit `GetRoute(...)` plus a parameterless `GetRoute` that forwards to it so the format string
// is not duplicated. Generated member types use `global::System.Guid` / `global::System.DateTime`.
// removed `[AuthApiRequest]` (it emitted a `UserId` no hosted handler read) and
// `[OpenDataQueryParameters]` (it emitted paging members the only list handler ignored). Both
// published query parameters on a handler's behalf; every query member is now declared by hand on
// the contract, beside the handler that reads it.
// Route tokens are `{Name}` or `{Name:constraint}`. The colon is the only delimiter that starts a
// type/constraint token. An optional colon (`:?`) plus a required second `\w+` stole
// the last letter of identifiers that look like types (`{Date}` → Dat + e, `{LocationId}` → LocationI + d).
// Recognized constraint tokens and the C# type they emit:
//   guid → global::System.Guid; datetime → global::System.DateTime (GetRoute formats yyyy-MM-dd);
//   string / alpha / required / minlength* / maxlength* / length* / range* / regex* → string;
//   min* / max* (that did not match minlength/maxlength) → int;
//   any other token is used as the C# type as-is (int, long, bool, …);
//   omitted constraint → string.
// Constraint args are the parenthesized-digits form only (`min(1)`, `minlength(3)`). Multiple
// constraints, comma args, catch-alls, and `{name=default}` are not parsed.
// [Operation] (TimeWarp.Contracts.OperationAttribute) on the same partial is copied as
// OperationName and, when the matching named argument is not whitespace, OperationDescription,
// OperationGroup, and OperationTitle. DestructiveAttribute and OpenWorldAttribute are read by
// those metadata names. A present attribute copies OperationDestructive or OperationOpenWorld;
// an absent attribute omits the member, because unset is not false. A bare [Destructive] or
// [OpenWorld] (no constructor argument, or any value other than false) is true.
// A whitespace name supplies no operation, description, group, title, and hints included:
// the attribute constructor rejects that name, and EndpointEmitModel uses the same rule.
// Group, title, and the two hints are metadata. They are not inserted into RouteTemplate or
// GetRoute. Kind is not copied. The same type seen more than once keeps the first Operation part.
// Each generated route member carries a [Description] naming its route value, so the OpenAPI
// path parameter built from it has a description. No XML doc comment is emitted (task 562-002).
// Layout: this class only wires the pipeline. ContractsCollector builds the models in
// contracts-model.cs, and ContractsEmitter renders all source text.
#endregion

namespace TimeWarp.Foundation.Contracts.Generators;

[Generator]
public sealed class ContractsGenerator : IIncrementalGenerator
{
  internal const string AttributeNamespace = "TimeWarp.Foundation.Features";
  internal const string ApiRouteAttributeMetadataName = AttributeNamespace + ".ApiRouteAttribute";

  public void Initialize(IncrementalGeneratorInitializationContext context)
  {
    context.RegisterPostInitializationOutput(static incrementalGeneratorPostInitializationContext =>
      incrementalGeneratorPostInitializationContext.AddSource("ContractsGeneratorAttributes.g.cs", SourceText.From(ContractsEmitter.BuildAttributes(), Encoding.UTF8)));

    IncrementalValuesProvider<ContractTarget> routesIncrementalValuesProvider = CreateAttributeProvider(
      context, ApiRouteAttributeMetadataName, static (generatorAttributeSyntaxContext, _) => ContractsCollector.Transform(generatorAttributeSyntaxContext, ContractsCollector.RouteName));
    IncrementalValuesProvider<ContractTarget> mergedIncrementalValuesProvider = routesIncrementalValuesProvider.Collect()
      .SelectMany(static (targets, _) => ContractsCollector.MergeTargets(targets));

    context.RegisterSourceOutput(mergedIncrementalValuesProvider, static (sourceProductionContext, contractTarget) =>
      sourceProductionContext.AddSource($"{contractTarget.HintBase}.g.cs", SourceText.From(ContractsEmitter.Wrap(contractTarget), Encoding.UTF8)));
  }

  private static IncrementalValuesProvider<ContractTarget> CreateAttributeProvider(
    IncrementalGeneratorInitializationContext incrementalGeneratorInitializationContext,
    string metadataName,
    Func<GeneratorAttributeSyntaxContext, CancellationToken, ContractTarget?> transform)
  {
    return incrementalGeneratorInitializationContext.SyntaxProvider
      .ForAttributeWithMetadataName(
        metadataName,
        predicate: static (syntaxNode, _) => IsPartialClass(syntaxNode),
        transform: transform)
      .Where(static contractTarget => contractTarget is not null)
      .Select(static (contractTarget, _) => contractTarget!.Value);
  }

  private static bool IsPartialClass(SyntaxNode syntaxNode) =>
    syntaxNode is ClassDeclarationSyntax classDeclarationSyntax
    && classDeclarationSyntax.Modifiers.Any(SyntaxKind.PartialKeyword);
}
