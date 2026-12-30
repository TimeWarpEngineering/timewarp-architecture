#region Purpose
// Emits the domain code of each Ramani class model that applies the TimeWarp domain profile: the
// entities' structural partials, the value objects and the enumerations.
#endregion

#region Design
// Task 585 (task 580 Decisions 2 and 3). Runs where EnableDomainModelGeneration is true, which is
// web-domain. A -model.cs file also compiles into web-infrastructure (sharedLayers, task 584); the
// property is off there, so the domain types exist once, in web-domain, and web-infrastructure sees
// them through its reference. EntityTypeConfigurationSourceGenerator reads the same models there.
// Only this generator reports TWE021 and TWE022, so a model error is reported once, in the layer that builds
// first. The EF generator skips an unusable model without a word.
// Pipeline: DomainModelReader.Extract per Build() chain (Ramani's locator plus the attribute type
// binding), Collect, DomainModelReader.Read, then emit per model. Ramani's own generator emits
// nothing for these models (records off) and reports their CM diagnostics.
// Initialize: CA1031: a generator must not take the build down; an unexpected failure is SG001.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[Generator(LanguageNames.CSharp)]
public sealed class DomainModelSourceGenerator : IIncrementalGenerator
{
  public const string EnabledProperty = "EnableDomainModelGeneration";

  public void Initialize(IncrementalGeneratorInitializationContext context)
  {
    IncrementalValueProvider<DomainModelReadResult> domainModelReadResultIncrementalValueProvider = context.SyntaxProvider
      .CreateSyntaxProvider
      (
        predicate: static (syntaxNode, cancellationToken) => ClassModelChainLocator.IsPotentialMatch(syntaxNode, cancellationToken),
        transform: static (generatorSyntaxContext, cancellationToken) => DomainModelReader.Extract(generatorSyntaxContext, cancellationToken)
      )
      .Where(static domainModelExtraction => domainModelExtraction is not null)
      .Select(static (domainModelExtraction, _) => domainModelExtraction!)
      .Collect()
      .Select(static (domainModelExtractions, cancellationToken) => DomainModelReader.Read(domainModelExtractions, cancellationToken));

    IncrementalValueProvider<bool> enabledIncrementalValueProvider = context.AnalyzerConfigOptionsProvider
      .Select(static (analyzerConfigOptionsProvider, _) => DomainModelReader.IsEnabled(analyzerConfigOptionsProvider.GlobalOptions, EnabledProperty));

    context.RegisterSourceOutput
    (
      domainModelReadResultIncrementalValueProvider.Combine(enabledIncrementalValueProvider),
      static (sourceProductionContext, pair) =>
      {
        if (!pair.Right)
        {
          return;
        }

        foreach (DomainModelDiagnostic domainModelDiagnostic in pair.Left.DiagnosticsEquatableArray)
        {
          DiagnosticDescriptor diagnosticDescriptor = domainModelDiagnostic.DiagnosticId == "TWE022"
            ? DiagnosticDescriptors.DomainModelOwnershipDiagnosticDescriptor
            : DiagnosticDescriptors.DomainModelUnsupportedDiagnosticDescriptor;
          sourceProductionContext.ReportDiagnostic
          (
            Diagnostic.Create(diagnosticDescriptor, domainModelDiagnostic.ToLocation(), domainModelDiagnostic.Message)
          );
        }

        foreach (DomainModel domainModel in pair.Left.ModelsEquatableArray)
        {
          try
          {
            DomainModelEmitter.Emit(sourceProductionContext, domainModel);
          }
          catch (Exception exception)
          {
            sourceProductionContext.ReportDiagnostic
            (
              Diagnostic.Create
              (
                DiagnosticDescriptors.SourceGeneratorLogDiagnosticDescriptor,
                Location.None,
                "DomainModelSourceGenerator failed on class model '" + domainModel.ModelName + "': " + exception.Message
              )
            );
          }
        }
      }
    );
  }
}
