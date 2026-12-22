#region Purpose
// TypedIdSourceGenerator emits the house id BCL surface (including format and UTF-8 parse
// interfaces) and EF converters.
#endregion

#region Design
// FrameworkReferences: only the shared framework directory of the trusted platform assemblies. The
// test host's list also holds this project's packages (EF Core through Npgsql since task 585), and
// a compilation that sees the real ValueConverter gets the EF converters, so the "no EF" tests
// would no longer test a compilation without EF. EF cases add EfStubs explicitly.
// Should_Not_Collide_When_Host_Declares_Own_Ids_And_References_Id_Assembly: CS0436 (source type conflicts with imported type) must not appear now that the injected attribute is internal and therefore not exported by the referenced id assembly.
// Should_TryFormat_Char_And_Utf8_And_Interpolation_Match_ToString: compile the generated id with a
// probe, emit, and load it. TryFormat to a char span and to a UTF-8 span, and $"{id}", must equal
// ToString(), including default(TId) as Guid.Empty. The same probe checks the UTF-8 parse surface:
// TryParse of the empty Guid's UTF-8 bytes returns false, Parse of them throws FormatException
// (fail closed on empty), and a New() id formatted to UTF-8 parses back equal.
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
      generatorDriverRunResult.Results.SelectMany(static generatorRunResult => generatorRunResult.GeneratedSources).Select(static generatedSourceResult => generatedSourceResult.SourceText.ToString()));

  private static MetadataReference CompileWithGeneratorToReference(string assemblyName, params string[] sources)
  {
    CSharpCompilation csharpCompilation = CreateCompilation(assemblyName, sources);
    GeneratorDriver generatorDriver = CSharpGeneratorDriver.Create(
      generators: ImmutableArray.Create(new TypedIdSourceGenerator().AsSourceGenerator()));
    _ = generatorDriver.RunGeneratorsAndUpdateCompilation(csharpCompilation, out Compilation updatedCompilation, out _);

    using var memoryStream = new MemoryStream();
    Microsoft.CodeAnalysis.Emit.EmitResult emitResult = updatedCompilation.Emit(memoryStream);
    emitResult.Success.ShouldBeTrue(
      string.Join(Environment.NewLine, emitResult.Diagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)));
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
    generated.ShouldContain("IUtf8SpanParsable<OrderId>");
    generated.ShouldContain("IFormattable,");
    generated.ShouldContain("ISpanFormattable,");
    generated.ShouldContain("IUtf8SpanFormattable");
    generated.ShouldContain("public override string ToString() => Value.ToString();");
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

    generatorDriverRunResult.Diagnostics.ShouldContain(static diagnostic => diagnostic.Id == "TWE006" && diagnostic.Severity == DiagnosticSeverity.Error);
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

    generatorDriverRunResult.Diagnostics.ShouldContain(static diagnostic => diagnostic.Id == "TWE006" && diagnostic.Severity == DiagnosticSeverity.Error);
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
    diagnostics.ShouldNotContain(static diagnostic => diagnostic.Id == "CS0436");
    diagnostics.ShouldNotContain(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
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
      .SelectMany(static generatorRunResult => generatorRunResult.GeneratedSources)
      .Count(static generatedSourceResult => generatedSourceResult.HintName.Contains("OrderId.TypedId", StringComparison.Ordinal))
      .ShouldBe(1);
    return Task.CompletedTask;
  }

  public static async Task Should_TryFormat_Char_And_Utf8_And_Interpolation_Match_ToString()
  {
    const string probeSource =
      """
      namespace Sample;

      public static class FormatProbe
      {
        public static OrderId NewId() => OrderId.New();
        public static OrderId DefaultId() => default;
        public static string EmptyGuidText() => System.Guid.Empty.ToString();
        public static string ToStringOf(OrderId orderId) => orderId.ToString();
        public static string InterpolatedOf(OrderId orderId) => $"{orderId}";

        public static string CharSpanOf(OrderId orderId)
        {
          System.Span<char> destination = stackalloc char[64];
          if (!orderId.TryFormat(destination, out int charsWritten, default, null))
            throw new System.InvalidOperationException("char TryFormat failed");
          return new string(destination[..charsWritten]);
        }

        public static string Utf8SpanOf(OrderId orderId)
        {
          System.Span<byte> utf8Destination = stackalloc byte[64];
          if (!orderId.TryFormat(utf8Destination, out int bytesWritten, default, null))
            throw new System.InvalidOperationException("utf8 TryFormat failed");
          return System.Text.Encoding.UTF8.GetString(utf8Destination[..bytesWritten]);
        }

        public static bool Utf8TryParseEmpty()
        {
          System.ReadOnlySpan<byte> utf8Text = System.Text.Encoding.UTF8.GetBytes(System.Guid.Empty.ToString());
          return OrderId.TryParse(utf8Text, null, out _);
        }

        public static OrderId Utf8ParseEmpty()
        {
          System.ReadOnlySpan<byte> utf8Text = System.Text.Encoding.UTF8.GetBytes(System.Guid.Empty.ToString());
          return OrderId.Parse(utf8Text, null);
        }

        public static bool Utf8RoundTrip(OrderId orderId)
        {
          System.Span<byte> utf8Destination = stackalloc byte[64];
          if (!orderId.TryFormat(utf8Destination, out int bytesWritten, default, null))
            throw new System.InvalidOperationException("utf8 TryFormat failed");
          System.ReadOnlySpan<byte> utf8Text = utf8Destination[..bytesWritten];
          return OrderId.TryParse(utf8Text, null, out OrderId parsed)
            && parsed == orderId
            && OrderId.Parse(utf8Text, null) == orderId;
        }
      }
      """;

    CSharpCompilation csharpCompilation = CreateCompilation("Test.TypedIds.Format", [SampleSource, probeSource]);
    GeneratorDriver generatorDriver = CSharpGeneratorDriver.Create(
      generators: ImmutableArray.Create(new TypedIdSourceGenerator().AsSourceGenerator()));
    _ = generatorDriver.RunGeneratorsAndUpdateCompilation(csharpCompilation, out Compilation updatedCompilation, out _);

    await using MemoryStream memoryStream = new();
    Microsoft.CodeAnalysis.Emit.EmitResult emitResult = updatedCompilation.Emit(memoryStream);
    emitResult.Success.ShouldBeTrue(
      string.Join(Environment.NewLine, emitResult.Diagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)));
    memoryStream.Position = 0;

    TypedIdLoadContext typedIdLoadContext = new();
    Assembly assembly = typedIdLoadContext.LoadFromStream(memoryStream);
    Type formatProbeType = assembly.GetType("Sample.FormatProbe")!;

    AssertFormatMatchesToString(formatProbeType, formatProbeType.GetMethod("NewId")!.Invoke(null, null)!);

    object defaultOrderId = formatProbeType.GetMethod("DefaultId")!.Invoke(null, null)!;
    string emptyGuidText = (string)formatProbeType.GetMethod("EmptyGuidText")!.Invoke(null, null)!;
    AssertFormatMatchesToString(formatProbeType, defaultOrderId);
    InvokeString(formatProbeType, "ToStringOf", defaultOrderId).ShouldBe(emptyGuidText);

    ((bool)formatProbeType.GetMethod("Utf8TryParseEmpty")!.Invoke(null, null)!).ShouldBeFalse();
    TargetInvocationException targetInvocationException = Should.Throw<TargetInvocationException>(
      () => formatProbeType.GetMethod("Utf8ParseEmpty")!.Invoke(null, null));
    targetInvocationException.InnerException.ShouldBeOfType<FormatException>();

    object newOrderId = formatProbeType.GetMethod("NewId")!.Invoke(null, null)!;
    ((bool)formatProbeType.GetMethod("Utf8RoundTrip")!.Invoke(null, [newOrderId])!).ShouldBeTrue();
  }

  private static void AssertFormatMatchesToString(Type formatProbeType, object orderId)
  {
    string toString = InvokeString(formatProbeType, "ToStringOf", orderId);
    InvokeString(formatProbeType, "CharSpanOf", orderId).ShouldBe(toString);
    InvokeString(formatProbeType, "Utf8SpanOf", orderId).ShouldBe(toString);
    InvokeString(formatProbeType, "InterpolatedOf", orderId).ShouldBe(toString);
  }

  private static string InvokeString(Type formatProbeType, string methodName, object orderId)
    => (string)formatProbeType.GetMethod(methodName)!.Invoke(null, [orderId])!;

  private sealed class TypedIdLoadContext : AssemblyLoadContext
  {
    public TypedIdLoadContext()
      : base(isCollectible: true)
    {
    }

    protected override Assembly? Load(AssemblyName assemblyName) => null;
  }
}
