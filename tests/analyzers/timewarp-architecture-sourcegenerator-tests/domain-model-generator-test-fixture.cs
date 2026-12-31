#region Purpose
// Shared fixture for the domain model and EF mapping generator tests: the throwaway models, the
// compilation they run in, and the golden files.
#endregion

#region Design
// Task 585. The sources are the real files: DomainProfile from the web platform tree and the
// throwaway models from web-domain-tests, read by repository path, so a change to either shows up
// here. The ids live in their own assembly compiled with TypedIdSourceGenerator, as web-ids does,
// so the reader binds WidgetId and GadgetId from metadata. Foundation-domain is compiled here from
// its real source files into its own assembly, because the package model refuses a project
// reference from this test project to foundation-domain (PK010); it is dependency-free, so its
// sources and the SDK implicit usings (SdkImplicitUsings) are enough. The model compilation references that assembly and
// the real TimeWarp.Ramani.Classes and EF Core (Relational, through the
// Npgsql provider web-infrastructure uses) assemblies this test project loads, so "the output
// compiles" means against the code and packages the app uses.
// ImplicitUsings stands in for the SDK's implicit usings the web projects compile with.
// HandWrittenPartial supplies the two bodies the domain generator leaves partial (the derived
// IsDiscontinued and the NavigationRead.Custom Parts navigation).
// Goldens: one file per generated source under goldens/domain-model/, named by GoldenFileName:
// the hint name with each dot segment in kebab case (the kebab-path-names audit judges each
// segment) plus .golden so the test project does not compile them. Set TIMEWARP_UPDATE_GOLDENS=1 to rewrite them
// after an intended generator change, then review the diff.
//
// Run:
// Runs the generators named by the switches over the throwaway models plus extra sources.
//
// Generated:
// The generated sources of a run, by hint name.
#endregion

namespace TimeWarp.Architecture.SourceGenerator.Tests;

internal static class DomainModelGeneratorTestFixture
{
  public const string GoldensRelativePath = "tests/analyzers/timewarp-architecture-sourcegenerator-tests/goldens/domain-model";

  public const string HandWrittenPartial = """
    namespace TimeWarp.Architecture.DomainModel.Widgets.Domain;

    public sealed partial class Widget
    {
      public partial bool IsDiscontinued => Name.Length == 0;

      public partial global::System.Collections.Generic.IReadOnlyList<WidgetPart> Parts => [.. PartsList.OrderBy(part => part.Code)];
    }
    """;

  private const string ImplicitUsings = """
    global using System;
    global using System.Collections.Generic;
    global using System.Linq;
    """;

  private const string SdkImplicitUsings = """
    global using System;
    global using System.Collections.Generic;
    global using System.IO;
    global using System.Linq;
    global using System.Net.Http;
    global using System.Threading;
    global using System.Threading.Tasks;
    """;

  private const string WidgetIdsSource = """
    [assembly: System.Reflection.AssemblyMetadata("TimeWarp.Domain.Key:customers:Customer.Id", "global::TimeWarp.Architecture.DomainModel.Widgets.CustomerId")]

    namespace TimeWarp.Architecture.DomainModel.Widgets
    {
      [TimeWarp.Architecture.TypedId]
      public readonly partial record struct WidgetId;

      [TimeWarp.Architecture.TypedId]
      public readonly partial record struct GadgetId;

      [TimeWarp.Architecture.TypedId]
      public readonly partial record struct TenantId;

      [TimeWarp.Architecture.TypedId]
      public readonly partial record struct OrderId;

      [TimeWarp.Architecture.TypedId]
      public readonly partial record struct CustomerId;
    }
    """;

  private const string TeachingIdsSource = """
    namespace TimeWarp.Architecture.DomainModel.Orders
    {
      [TimeWarp.Architecture.TypedId]
      public readonly partial record struct OrderLineId;

      [TimeWarp.Architecture.TypedId]
      public readonly partial record struct TenantId;

      [TimeWarp.Architecture.TypedId]
      public readonly partial record struct OrderId;

      [TimeWarp.Architecture.TypedId]
      public readonly partial record struct CustomerId;
    }

    namespace TimeWarp.Architecture.DomainModel.Folders
    {
      [TimeWarp.Architecture.TypedId]
      public readonly partial record struct ContainerId;

      [TimeWarp.Architecture.TypedId]
      public readonly partial record struct FolderId;
    }

    namespace TimeWarp.Architecture.DomainModel.SelfTenants
    {
      [TimeWarp.Architecture.TypedId]
      public readonly partial record struct SelfTenantId;
    }
    """;

  private static readonly Lazy<MetadataReference[]> ModelReferencesLazy = new(CreateModelReferencesLazy);

  public static string RepoRoot()
  {
    DirectoryInfo? directoryInfo = new(AppContext.BaseDirectory);
    while (directoryInfo is not null)
    {
      if (File.Exists(Path.Combine(directoryInfo.FullName, "source/Directory.Build.props")))
      {
        return directoryInfo.FullName;
      }

      directoryInfo = directoryInfo.Parent;
    }

    throw new InvalidOperationException("Could not locate repo root from " + AppContext.BaseDirectory);
  }

  public static string[] ModelSources() =>
  [
    File.ReadAllText(Path.Combine(RepoRoot(), "source/container-apps/web/platform/domain-model/domain-profile-model.cs")),
    File.ReadAllText(Path.Combine(RepoRoot(), "tests/container-apps/web/web-domain-tests/domain-model/widgets-model.cs")),
    File.ReadAllText(Path.Combine(RepoRoot(), "tests/container-apps/web/web-domain-tests/domain-model/gadgets-model.cs")),
  ];

  public static (GeneratorDriverRunResult RunResult, Compilation OutputCompilation) Run
  (
    IEnumerable<string> sources,
    bool domain,
    bool entityTypeConfiguration,
    bool withEntityFrameworkCore = true
  )
  {
    IEnumerable<MetadataReference> references = withEntityFrameworkCore
      ? ModelReferencesLazy.Value
      : ModelReferencesLazy.Value.Where(static metadataReference => !(metadataReference.Display ?? "").Contains("EntityFrameworkCore", StringComparison.Ordinal));
    CSharpCompilation csharpCompilation = CSharpCompilation.Create
    (
      "Test.DomainModel",
      sources.Append(ImplicitUsings).Select(static source => CSharpSyntaxTree.ParseText(source, CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview))),
      references,
      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
    );

    Dictionary<string, string> options = [];
    if (domain)
    {
      options["build_property." + DomainModelSourceGenerator.EnabledProperty] = "true";
    }

    if (entityTypeConfiguration)
    {
      options["build_property." + EntityTypeConfigurationSourceGenerator.EnabledProperty] = "true";
    }

    GeneratorDriver generatorDriver = CSharpGeneratorDriver.Create
    (
      generators: [new DomainModelSourceGenerator().AsSourceGenerator(), new EntityTypeConfigurationSourceGenerator().AsSourceGenerator()],
      optionsProvider: new TestAnalyzerConfigOptionsProvider(options),
      parseOptions: CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview)
    );
    generatorDriver = generatorDriver.RunGeneratorsAndUpdateCompilation(csharpCompilation, out Compilation outputCompilation, out _);
    return (generatorDriver.GetRunResult(), outputCompilation);
  }

  public static SortedDictionary<string, string> Generated(GeneratorDriverRunResult generatorDriverRunResult)
  {
    SortedDictionary<string, string> generatedSortedDictionary = new(StringComparer.Ordinal);
    foreach (GeneratedSourceResult generatedSourceResult in generatorDriverRunResult.Results.SelectMany(static generatorRunResult => generatorRunResult.GeneratedSources))
    {
      generatedSortedDictionary.Add(generatedSourceResult.HintName, generatedSourceResult.SourceText.ToString());
    }

    return generatedSortedDictionary;
  }

  public static string GoldenFileName(string hintName) =>
    string.Join('.', hintName.Split('.').Select(KebabSegment)) + ".golden";

  public static string[] Errors(Compilation compilation) =>
  [
    .. compilation.GetDiagnostics()
      .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
      .Select(static diagnostic => diagnostic.ToString())
  ];

  private static string KebabSegment(string segment)
  {
    System.Text.StringBuilder stringBuilder = new(segment.Length + 8);
    for (int index = 0; index < segment.Length; index++)
    {
      char character = segment[index];
      if (index > 0 && char.IsUpper(character))
      {
        char previous = segment[index - 1];
        bool wordStart = char.IsLower(previous) || char.IsDigit(previous)
          || (char.IsUpper(previous) && index + 1 < segment.Length && char.IsLower(segment[index + 1]));
        if (wordStart)
        {
          stringBuilder.Append('-');
        }
      }

      stringBuilder.Append(char.ToLowerInvariant(character));
    }

    return stringBuilder.ToString();
  }

  private static MetadataReference[] CreateModelReferencesLazy()
  {
    Assembly[] assemblies =
    [
      typeof(TimeWarp.Ramani.Classes.ClassModelBuilder).Assembly,
      typeof(Microsoft.EntityFrameworkCore.DbContext).Assembly,
      typeof(Microsoft.EntityFrameworkCore.OwnedAttribute).Assembly,
      typeof(Microsoft.EntityFrameworkCore.RelationalEntityTypeBuilderExtensions).Assembly,
    ];
    List<MetadataReference> references =
    [
      .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Concat(assemblies.Select(static assembly => assembly.Location))
        .Where(static path => path.Length > 0)
        .Distinct(StringComparer.Ordinal)
        .Select(static path => (MetadataReference)MetadataReference.CreateFromFile(path)),
    ];
    references.Add(CompileFoundationDomain([.. references]));
    MetadataReference widgetIdsMetadataReference = CompileIds("Test.DomainModel.WidgetIds", WidgetIdsSource, [.. references]);
    MetadataReference teachingIdsMetadataReference = CompileIds("Test.DomainModel.TeachingIds", TeachingIdsSource, [.. references]);
    references.Add(widgetIdsMetadataReference);
    references.Add(teachingIdsMetadataReference);
    return [.. references];
  }

  private static MetadataReference CompileFoundationDomain(MetadataReference[] references)
  {
    string foundationDomainPath = Path.Combine(RepoRoot(), "source/foundation/foundation-domain");
    string[] sources =
    [
      .. Directory.EnumerateFiles(foundationDomainPath, "*.cs", SearchOption.AllDirectories)
        .Where(static path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
          && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
        .Order(StringComparer.Ordinal)
        .Select(File.ReadAllText),
      SdkImplicitUsings,
    ];
    return Emit("TimeWarp.Foundation.Domain", CSharpCompilation.Create
    (
      "TimeWarp.Foundation.Domain",
      sources.Select(static source => CSharpSyntaxTree.ParseText(source, CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview))),
      references,
      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
    ));
  }

  private static MetadataReference Emit(string assemblyName, Compilation compilation)
  {
    using MemoryStream peMemoryStream = new();
    Microsoft.CodeAnalysis.Emit.EmitResult emitResult = compilation.Emit(peMemoryStream);
    emitResult.Success.ShouldBeTrue(assemblyName + Environment.NewLine + string.Join(Environment.NewLine, emitResult.Diagnostics));
    return MetadataReference.CreateFromImage(peMemoryStream.ToArray());
  }

  private static MetadataReference CompileIds(string assemblyName, string source, MetadataReference[] references)
  {
    CSharpCompilation csharpCompilation = CSharpCompilation.Create
    (
      assemblyName,
      [CSharpSyntaxTree.ParseText(source)],
      references,
      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
    );
    GeneratorDriver generatorDriver = CSharpGeneratorDriver.Create(new TypedIdSourceGenerator().AsSourceGenerator());
    _ = generatorDriver.RunGeneratorsAndUpdateCompilation(csharpCompilation, out Compilation idsCompilation, out _);
    return Emit(assemblyName, idsCompilation);
  }
}
