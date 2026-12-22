#region Purpose
// Emits the house typed-id BCL surface (Value/New/From/Json/Parse/format/TypeConverter) onto [TypedId]
// readonly partial record structs, and EF ValueConverters into assemblies that reference EF Core.
#endregion

#region Design
// Both injected attributes are INTERNAL: each compilation running the generator gets its own copy, so
// nothing is exported and two generator-running assemblies referencing each other cannot collide
// (a public copy caused CS0436 at every [TypedId] usage site — proven by probe, review).
// Roslyn reads attribute *applications* from referenced-assembly metadata regardless of the attribute
// class's accessibility, so the EF pass still sees [TypedId] on referenced internal-attributed types.
// Matching is by simple name so each assembly's copy is equivalent.
// A [assembly: TypedIdsEmbedded] marker is stamped whenever a compilation declares typed ids; the EF
// pass walks only marked referenced assemblies instead of the whole reference closure (MSBuild passes
// the transitive closure to the compiler, so ReferencedAssemblySymbols covers transitive references —
// without the marker filter every framework assembly's namespace tree would be walked per run).
// The EF output is keyed on an equatable model (HasEf + sorted id list) so it only regenerates when
// the id set or EF-ness actually changes, not on every compilation edit.
// Referenced-assembly ids are validated by member shape (Value/From), not IsRecord — record structs
// compile to plain structs and IsRecord is false on metadata symbols.
// Invalid shapes (not a readonly partial record struct) report TWE006 as a build error: a silently
// skipped id would still compile as a contract property and serialize fail-open as {} — the exact
// defect this generator exists to close.
// The nested JsonConverter is public (EditorBrowsable Never) so System.Text.Json source generation can
// use it from a JsonSerializerContext in any assembly. A private converter made the context skip the id (SYSLIB1220 / SYSLIB1030).
// The TypeConverter stays private: only TypeDescriptor reads it.
// Record-struct equality stays compiler-synthesized — do not emit Equals/GetHashCode/==/!=.
// Comparison operators (< <= > >=) are emitted for CA1036 once IComparable is implemented.
// Format surface: every id implements IFormattable, ISpanFormattable, and IUtf8SpanFormattable, each
// member passing through to Guid so an interpolated string or UTF-8 buffer does not allocate a string
// first. IUtf8SpanParsable is emitted because Guid implements it on the pinned SDK; parse still
// rejects Guid.Empty. ToString() stays Value.ToString() so JSON, TypeConverter, routes, and EF are
// unchanged. No [TypedId] option — every id gets this BCL-only shape (contracts and Blazor WASM).
// Layout: this class only wires the pipeline. TypedIdCollector builds the models in
// typed-id-model.cs, and TypedIdEmitter renders all source text.
// Initialize: CA1031: source generators must be resilient
#endregion

namespace TimeWarp.Architecture.Analyzers;

[Generator]
public sealed class TypedIdSourceGenerator : IIncrementalGenerator
{
  public void Initialize(IncrementalGeneratorInitializationContext context)
  {
    context.RegisterPostInitializationOutput(static incrementalGeneratorPostInitializationContext =>
      incrementalGeneratorPostInitializationContext.AddSource("TypedIdAttribute.g.cs", SourceText.From(TypedIdEmitter.AttributeSource, Encoding.UTF8)));

    IncrementalValueProvider<ImmutableArray<TypedIdCandidate>> candidatesIncrementalValueProvider = context.SyntaxProvider
      .CreateSyntaxProvider(
        predicate: static (syntaxNode, _) => TypedIdCollector.IsCandidate(syntaxNode),
        transform: static (generatorSyntaxContext, cancellationToken) => TypedIdCollector.GetCandidate(generatorSyntaxContext, cancellationToken))
      .Where(static typedIdCandidate => typedIdCandidate is not null)
      .Select(static (typedIdCandidate, _) => typedIdCandidate!.Value)
      .Collect();

    context.RegisterSourceOutput(candidatesIncrementalValueProvider, static (sourceProductionContext, all) => TypedIdEmitter.EmitBclAndMarker(sourceProductionContext, all));

    IncrementalValueProvider<TypedIdEfModel> efModelIncrementalValueProvider = context.CompilationProvider
      .Combine(candidatesIncrementalValueProvider)
      .Select(static (pair, cancellationToken) => TypedIdCollector.BuildEfModel(pair.Left, pair.Right, cancellationToken));

    context.RegisterSourceOutput(efModelIncrementalValueProvider, static (sourceProductionContext, typedIdEfModel) =>
    {
      try
      {
        TypedIdEmitter.EmitEf(sourceProductionContext, typedIdEfModel);
      }
      catch (Exception exception)
      {
        sourceProductionContext.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.TypedIdEfGeneratorErrorDiagnosticDescriptor, Location.None, exception.Message));
      }
    });
  }
}
