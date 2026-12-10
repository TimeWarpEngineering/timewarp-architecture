#region Design
// FrameworkReferences: only the shared framework directory of the trusted platform assemblies. The
// test host's list also holds this project's packages (EF Core through Npgsql since task 585), and
// a compilation that sees the real ValueConverter gets the EF converters, so the "no EF" tests
// would no longer test a compilation without EF. EF cases add EfStubs explicitly.
// Should_Not_Collide_When_Host_Declares_Own_Ids_And_References_Id_Assembly: CS0436 (source type conflicts with imported type) must not appear now that the injected attribute is internal and therefore not exported by the referenced id assembly.
#endregion

namespace TimeWarp.Architecture.SourceGenerator.Tests;

internal class TypedIdSourceGenerator_Tests
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<TypedIdSourceGenerator_Tests>();

  private const string SampleSource = """
    namespace Sample;

    [TimeWarp.Architecture.TypedId]
    public readonly partial record struct OrderId;
    """;

  private const string EfStubs = """
    namespace Microsoft.EntityFrameworkCore.Storage.ValueConversion
    {
        public abstract class ValueConverter<TModel, TProvider>
        {
            protected ValueConverter(
                System.Linq.Expressions.Expression<System.Func<TModel, TProvider>> convertToProviderExpression,
                System.Linq.Expressions.Expression<System.Func<TProvider, TModel>> convertFromProviderExpression)
            {
            }
        }
    }
    namespace Microsoft.EntityFrameworkCore
    {
        public class ModelConfigurationBuilder
        {
            public PropertiesBuilder<TProperty> Properties<TProperty>() => null!;
        }
        public class PropertiesBuilder<TProperty>
        {
            public PropertiesBuilder<TProperty> HaveConversion<TConverter>() => this;
        }
    }
    """;

  private static readonly string SharedFrameworkDirectory = Path.GetDirectoryName(typeof(object).Assembly.Location)!;

  private static readonly MetadataReference[] FrameworkReferences =
    ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
      .Split(Path.PathSeparator)
      .Where(static path => path.Length > 0 && string.Equals(Path.GetDirectoryName(path), SharedFrameworkDirectory, StringComparison.Ordinal))
      .Select(static path => (MetadataReference)MetadataReference.CreateFromFile(path))
      .ToArray();

  private static CSharpCompilation CreateCompilation(
    string assemblyName,
    string[] sources,
    MetadataReference[]? extraReferences = null)
  {
    return CSharpCompilation.Create(
      assemblyName,
      sources.Select(static s => CSharpSyntaxTree.ParseText(s)),
      FrameworkReferences.Concat(extraReferences ?? []),
      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
  }

  private static GeneratorDriverRunResult Run(CSharpCompilation csharpCompilation)
  {
    GeneratorDriver generatorDriver = CSharpGeneratorDriver.Create(
      generators: ImmutableArray.Create(new TypedIdSourceGenerator().AsSourceGenerator()));
    return generatorDriver.RunGenerators(csharpCompilation).GetRunResult();
  }

  private static string Concat(GeneratorDriverRunResult generatorDriverRunResult) =>
    string.Join(
      Environment.NewLine,
      generatorDriverRunResult.Results.SelectMany(static r => r.GeneratedSources).Select(static s => s.SourceText.ToString()));

  private static MetadataReference CompileWithGeneratorToReference(string assemblyName, params string[] sources)
  {
    CSharpCompilation csharpCompilation = CreateCompilation(assemblyName, sources);
    GeneratorDriver generatorDriver = CSharpGeneratorDriver.Create(
      generators: ImmutableArray.Create(new TypedIdSourceGenerator().AsSourceGenerator()));
    _ = generatorDriver.RunGeneratorsAndUpdateCompilation(csharpCompilation, out Compilation updatedCompilation, out _);

    using var memoryStream = new MemoryStream();
    Microsoft.CodeAnalysis.Emit.EmitResult emitResult = updatedCompilation.Emit(memoryStream);
    emitResult.Success.ShouldBeTrue(
      string.Join(Environment.NewLine, emitResult.Diagnostics.Where(static d => d.Severity == DiagnosticSeverity.Error)));
    return MetadataReference.CreateFromImage(memoryStream.ToArray());
  }

  public static Task Should_Emit_Internal_TypedIdAttribute()
  {
    string generated = Concat(Run(CreateCompilation("Test.TypedIds", [SampleSource])));

    generated.ShouldContain("namespace TimeWarp.Architecture");
    generated.ShouldContain("internal sealed class TypedIdAttribute : System.Attribute");
    generated.ShouldNotContain("public sealed class TypedIdAttribute");
    generated.ShouldContain("AttributeTargets.Struct");
    generated.ShouldContain("internal sealed class TypedIdsEmbeddedAttribute : System.Attribute");
    return Task.CompletedTask;
  }

  public static Task Should_Emit_Bcl_Surface_For_Partial_Readonly_Record_Struct()
  {
    string generated = Concat(Run(CreateCompilation("Test.TypedIds", [SampleSource])));

    generated.ShouldContain("public readonly partial record struct OrderId");
    generated.ShouldContain("public static OrderId New()");
    generated.ShouldContain("Guid.CreateVersion7()");
    generated.ShouldContain("public static OrderId From(Guid value)");
    generated.ShouldContain("OrderId cannot be empty.");
    generated.ShouldContain("IComparable<OrderId>");
    generated.ShouldContain("IParsable<OrderId>");
    generated.ShouldContain("ISpanParsable<OrderId>");
    generated.ShouldContain("public sealed class OrderIdJsonConverter");
    generated.ShouldContain("WriteStringValue(value.Value)");
    generated.ShouldContain("OrderId cannot be empty or invalid.");
    generated.ShouldContain("ReadAsPropertyName");
    generated.ShouldContain("WriteAsPropertyName");
    generated.ShouldContain("class OrderIdTypeConverter");
    generated.ShouldContain("[JsonConverter(typeof(OrderIdJsonConverter))]");
    generated.ShouldContain("[TypeConverter(typeof(OrderIdTypeConverter))]");
    return Task.CompletedTask;
  }

  public static Task Should_Stamp_Assembly_Marker_When_Ids_Exist()
  {
    string generated = Concat(Run(CreateCompilation("Test.TypedIds", [SampleSource])));
    generated.ShouldContain("[assembly: TimeWarp.Architecture.TypedIdsEmbedded]");
    return Task.CompletedTask;
  }

  public static Task Should_Not_Stamp_Assembly_Marker_Without_Ids()
  {
    string generated = Concat(Run(CreateCompilation("Test.TypedIds", ["namespace Sample; public class Nothing;"])));
    generated.ShouldNotContain("[assembly: TimeWarp.Architecture.TypedIdsEmbedded]");
    return Task.CompletedTask;
  }

  public static Task Should_Report_TWE006_For_Non_Partial_Record_Struct()
  {
    GeneratorDriverRunResult generatorDriverRunResult = Run(CreateCompilation("Test.TypedIds", ["""
      namespace Sample;

      [TimeWarp.Architecture.TypedId]
      public readonly record struct BadId;
      """]));

    generatorDriverRunResult.Diagnostics.ShouldContain(static d => d.Id == "TWE006" && d.Severity == DiagnosticSeverity.Error);
    Concat(generatorDriverRunResult).ShouldNotContain("public static BadId New()");
    return Task.CompletedTask;
  }

  public static Task Should_Report_TWE006_For_Plain_Struct()
  {
    GeneratorDriverRunResult generatorDriverRunResult = Run(CreateCompilation("Test.TypedIds", ["""
      namespace Sample;

      [TimeWarp.Architecture.TypedId]
      public readonly partial struct BadId;
      """]));

    generatorDriverRunResult.Diagnostics.ShouldContain(static d => d.Id == "TWE006" && d.Severity == DiagnosticSeverity.Error);
    Concat(generatorDriverRunResult).ShouldNotContain("public static BadId New()");
    return Task.CompletedTask;
  }

  public static Task Should_Not_Emit_Ef_Without_ValueConverter()
  {
    string generated = Concat(Run(CreateCompilation("Test.TypedIds", [SampleSource])));

    generated.ShouldNotContain("ValueConverter");
    generated.ShouldNotContain("ConfigureTypedIdConventions");
    return Task.CompletedTask;
  }

  public static Task Should_Emit_Ef_Converters_For_Source_Ids_When_ValueConverter_Present()
  {
    string generated = Concat(Run(CreateCompilation("Test.TypedIds", [SampleSource, EfStubs])));

    generated.ShouldContain("internal sealed class OrderIdValueConverter");
    generated.ShouldContain("ValueConverter<global::Sample.OrderId, Guid>");
    generated.ShouldContain("global::Sample.OrderId.From(v)");
    generated.ShouldContain("ConfigureTypedIdConventions");
    generated.ShouldContain("Properties<global::Sample.OrderId>().HaveConversion<OrderIdValueConverter>()");
    generated.ShouldContain("namespace TimeWarp.Architecture.TypedIds.Ef");
    return Task.CompletedTask;
  }

  public static Task Should_Emit_Ef_Converters_For_Ids_In_Referenced_Assembly()
  {
    MetadataReference idAssemblyMetadataReference = CompileWithGeneratorToReference("Sample.Ids", SampleSource);

    CSharpCompilation hostCSharpCompilation = CreateCompilation(
      "Sample.EfHost",
      ["namespace Host; public class Anchor;", EfStubs],
      [idAssemblyMetadataReference]);

    string generated = Concat(Run(hostCSharpCompilation));

    generated.ShouldContain("internal sealed class OrderIdValueConverter");
    generated.ShouldContain("ValueConverter<global::Sample.OrderId, Guid>");
    generated.ShouldContain("Properties<global::Sample.OrderId>().HaveConversion<OrderIdValueConverter>()");
    return Task.CompletedTask;
  }

  public static Task Should_Not_Collide_When_Host_Declares_Own_Ids_And_References_Id_Assembly()
  {
    MetadataReference idAssemblyMetadataReference = CompileWithGeneratorToReference("Sample.Ids", SampleSource);

    CSharpCompilation hostCSharpCompilation = CreateCompilation(
      "Sample.Host",
      ["""
      namespace Host;

      [TimeWarp.Architecture.TypedId]
      public readonly partial record struct SessionId;
      """],
      [idAssemblyMetadataReference]);

    GeneratorDriver generatorDriver = CSharpGeneratorDriver.Create(
      generators: ImmutableArray.Create(new TypedIdSourceGenerator().AsSourceGenerator()));
    _ = generatorDriver.RunGeneratorsAndUpdateCompilation(hostCSharpCompilation, out Compilation updatedCompilation, out _);

    ImmutableArray<Diagnostic> diagnostics = updatedCompilation.GetDiagnostics();
    diagnostics.ShouldNotContain(static d => d.Id == "CS0436");
    diagnostics.ShouldNotContain(static d => d.Severity == DiagnosticSeverity.Error);
    return Task.CompletedTask;
  }

  public static Task Should_Emit_Once_For_Multiple_Attributed_Partial_Declarations()
  {
    GeneratorDriverRunResult generatorDriverRunResult = Run(CreateCompilation("Test.TypedIds", ["""
      namespace Sample;

      [TimeWarp.Architecture.TypedId]
      public readonly partial record struct OrderId;

      [TimeWarp.Architecture.TypedId]
      public readonly partial record struct OrderId;
      """]));

    generatorDriverRunResult.Results
      .SelectMany(static r => r.GeneratedSources)
      .Count(static s => s.HintName.Contains("OrderId.TypedId", StringComparison.Ordinal))
      .ShouldBe(1);
    return Task.CompletedTask;
  }
}
