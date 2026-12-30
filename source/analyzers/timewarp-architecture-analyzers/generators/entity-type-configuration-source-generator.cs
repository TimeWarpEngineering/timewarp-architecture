#region Purpose
// Emits the EF Core IEntityTypeConfiguration of each «AggregateRoot» in the Ramani class models that
// apply the TimeWarp domain profile.
#endregion

#region Design
// Task 585 (task 580 Decisions 2 and 3). Runs where EnableEntityTypeConfigurationGeneration is true:
// web-infrastructure, inside the template's postgres region, so an app generated with postgres off
// has the property off and gets no mapping. The generator also needs EF Core Relational in the
// compilation (the mapping calls ToTable); without it nothing is emitted either.
// The model file compiles into web-infrastructure too (sharedLayers, task 584), so this generator
// reads the chain from its own compilation with the same reader as DomainModelSourceGenerator; the
// domain types it maps come from web-domain through the project reference. It reports nothing:
// TWE021 and TWE022 belong to the domain generator, and a model it refuses is skipped here.
// Initialize: CA1031: a generator must not take the build down; an unexpected failure is SG001.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[Generator(LanguageNames.CSharp)]
public sealed class EntityTypeConfigurationSourceGenerator : IIncrementalGenerator
{
  public const string EnabledProperty = "EnableEntityTypeConfigurationGeneration";

  private const string RelationalExtensionsMetadataName = "Microsoft.EntityFrameworkCore.RelationalEntityTypeBuilderExtensions";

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
      .Select(static (analyzerConfigOptionsProvider, _) => DomainModelReader.IsEnabled(analyzerConfigOptionsProvider.GlobalOptions, EnabledProperty))
      .Combine(context.CompilationProvider.Select(static (compilation, _) => compilation.GetTypeByMetadataName(RelationalExtensionsMetadataName) is not null))
      .Select(static (pair, _) => pair.Left && pair.Right);

    context.RegisterSourceOutput
    (
      domainModelReadResultIncrementalValueProvider.Combine(enabledIncrementalValueProvider),
      static (sourceProductionContext, pair) =>
      {
        if (!pair.Right)
        {
          return;
        }

        foreach (DomainModel domainModel in pair.Left.ModelsEquatableArray)
        {
          try
          {
            EntityTypeConfigurationEmitter.Emit(sourceProductionContext, domainModel);
          }
          catch (Exception exception)
          {
            sourceProductionContext.ReportDiagnostic
            (
              Diagnostic.Create
              (
                DiagnosticDescriptors.SourceGeneratorLogDiagnosticDescriptor,
                Location.None,
                "EntityTypeConfigurationSourceGenerator failed on class model '" + domainModel.ModelName + "': " + exception.Message
              )
            );
          }
        }
      }
    );
  }
}
