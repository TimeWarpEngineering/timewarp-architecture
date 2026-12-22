#region Purpose
// Stub contract types and the driver the endpoint generator tests compile against.
#endregion

#region Design
// GeneratorTestHarness: Stub types compiled INTO the contract assembly. The real ApiEndpointAttribute is referenced from the attributes assembly. Note: the generator matches OpenApiTags by simple name "OpenApiTags", so the attribute type must be named exactly that (no "Attribute" suffix).
#endregion

namespace TimeWarp.Architecture.SourceGenerator.Tests;

internal static class GeneratorTestHarness
{
  public const string SupportStubs = """
    global using TimeWarp.Foundation.Features;

    namespace TimeWarp.Architecture
    {
        public enum HttpVerb { Get, Post, Put, Delete, Patch, Head, Options, Trace }

        // Simple-name matched by the ingress generator (ClientOnlyContractAttribute) — namespace is
        // irrelevant to that match, so a stub here stands in for the foundation-contracts attribute.
        [System.AttributeUsage(System.AttributeTargets.Class)]
        public sealed class ClientOnlyContractAttribute : System.Attribute
        {
            public ClientOnlyContractAttribute(string reason) { }
        }
    }
    namespace TimeWarp.Foundation.Features
    {
        [System.AttributeUsage(System.AttributeTargets.Class)]
        public sealed class ApiRouteAttribute : System.Attribute
        {
            public ApiRouteAttribute(string route, TimeWarp.Architecture.HttpVerb httpVerb) { }
        }

    }
    namespace TimeWarp.Architecture.Attributes
    {
        [System.AttributeUsage(System.AttributeTargets.Class, AllowMultiple = true)]
        public sealed class OpenApiTags : System.Attribute
        {
            public OpenApiTags(params string[] tags) { }
        }
    }
    """;

  public const string HostSupportStubs = """
    namespace TimeWarp.Foundation.Features
    {
        public abstract class BaseFastEndpoint<TRequest, TResponse> : FastEndpoints.IEndpoint { }
    }
    namespace FastEndpoints
    {
        public interface IEndpoint { }
    }
    """;

  private static readonly MetadataReference[] FrameworkReferences =
    ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
      .Split(Path.PathSeparator)
      .Where(path => path.Length > 0)
      .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
      .Append(MetadataReference.CreateFromFile(typeof(ApiEndpointAttribute).Assembly.Location))
      .ToArray();

  public static MetadataReference CompileContractAssembly(string contractSource)
    => CompileContractAssembly(contractSource, "Test.Contracts");

  public static MetadataReference CompileContractAssembly(string contractSource, string assemblyName)
    => CompileContractAssembly(contractSource, assemblyName, stampMarker: true);

  public static MetadataReference CompileContractAssembly(string contractSource, string assemblyName, bool stampMarker)
    => CompileContractAssembly(contractSource, assemblyName, stampMarker, attachDocumentation: true).Reference;

  public static (MetadataReference Reference, string DocumentationXml) CompileContractAssembly(
    string contractSource,
    string assemblyName,
    bool stampMarker,
    bool attachDocumentation)
  {
    CSharpParseOptions csharpParseOptions = CSharpParseOptions.Default.WithDocumentationMode(DocumentationMode.Parse);

    CSharpCompilation csharpCompilation = CSharpCompilation.Create(
      assemblyName,
      new[]
      {
        CSharpSyntaxTree.ParseText(contractSource, csharpParseOptions),
        CSharpSyntaxTree.ParseText(SupportStubs, csharpParseOptions),
      },
      FrameworkReferences,
      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    Compilation emitCompilation = csharpCompilation;
    if (stampMarker)
    {
      GeneratorDriver markerGeneratorDriver = CSharpGeneratorDriver.Create(
        ImmutableArray.Create(new FastEndpointSourceGenerator().AsSourceGenerator()));
      markerGeneratorDriver = markerGeneratorDriver.RunGeneratorsAndUpdateCompilation(csharpCompilation, out Compilation updatedCompilation, out _);
      emitCompilation = updatedCompilation;
    }

    using MemoryStream peMemoryStream = new();
    using MemoryStream xmlMemoryStream = new();
    Microsoft.CodeAnalysis.Emit.EmitResult emitResult = emitCompilation.Emit(peMemoryStream, xmlDocumentationStream: xmlMemoryStream);

    if (!emitResult.Success)
    {
      string errors = string.Join(
        Environment.NewLine,
        emitResult.Diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).Select(diagnostic => diagnostic.ToString()));
      throw new InvalidOperationException($"Contract assembly failed to compile:{Environment.NewLine}{errors}");
    }

    byte[] xmlBytes = xmlMemoryStream.ToArray();
    string documentationXml = System.Text.Encoding.UTF8.GetString(xmlBytes);
    peMemoryStream.Position = 0;
    MetadataReference metadataReference = attachDocumentation
      ? MetadataReference.CreateFromStream(peMemoryStream, documentation: XmlDocumentationProvider.CreateFromBytes(xmlBytes))
      : MetadataReference.CreateFromStream(peMemoryStream);
    return (metadataReference, documentationXml);
  }

  public static GeneratorDriverRunResult Run(MetadataReference contractMetadataReference, bool enabled)
    => Run([contractMetadataReference], enabled, enabled ? "Test.Contracts" : null);

  public static GeneratorDriverRunResult Run(
    IEnumerable<MetadataReference> contractReferences,
    bool enabled,
    string? contractAssemblies,
    IEnumerable<AdditionalText>? additionalTexts = null)
  {
    List<MetadataReference> references =
    [
      MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
      MetadataReference.CreateFromFile(typeof(ApiEndpointAttribute).Assembly.Location),
    ];
    references.AddRange(contractReferences);

    CSharpCompilation csharpCompilation = CSharpCompilation.Create(
      "Test.Server",
      syntaxTrees: [CSharpSyntaxTree.ParseText(HostSupportStubs)],
      references: references,
      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    Dictionary<string, string> options = [];
    if (enabled)
    {
      options["build_property.EnableApiEndpointGeneration"] = "true";
    }

    if (!string.IsNullOrWhiteSpace(contractAssemblies))
    {
      options["build_property.ApiEndpointContractAssemblies"] = contractAssemblies;
    }

    GeneratorDriver generatorDriver = CSharpGeneratorDriver.Create(
      generators: ImmutableArray.Create(new FastEndpointSourceGenerator().AsSourceGenerator()),
      additionalTexts: additionalTexts,
      optionsProvider: new TestAnalyzerConfigOptionsProvider(options));

    return generatorDriver.RunGenerators(csharpCompilation).GetRunResult();
  }

  public static GeneratorDriverRunResult RunIngress(
    IEnumerable<MetadataReference> contractReferences,
    IReadOnlyDictionary<string, string> buildProperties)
  {
    var references = new List<MetadataReference>
    {
      MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
      MetadataReference.CreateFromFile(typeof(ApiEndpointAttribute).Assembly.Location),
    };
    references.AddRange(contractReferences);

    var csharpCompilation = CSharpCompilation.Create(
      "Test.IngressHost",
      syntaxTrees: Array.Empty<SyntaxTree>(),
      references: references,
      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    var ingressRoutePrefixGenerator = new IngressRoutePrefixGenerator();

    var options = buildProperties.ToDictionary(keyValuePair => $"build_property.{keyValuePair.Key}", keyValuePair => keyValuePair.Value);

    GeneratorDriver generatorDriver = CSharpGeneratorDriver.Create(
      generators: ImmutableArray.Create(ingressRoutePrefixGenerator.AsSourceGenerator()),
      optionsProvider: new TestAnalyzerConfigOptionsProvider(options));

    return generatorDriver.RunGenerators(csharpCompilation).GetRunResult();
  }
}
internal sealed class InMemoryAdditionalText : AdditionalText
{
  private readonly SourceText SourceText;

  public InMemoryAdditionalText(string path, string content)
  {
    Path = path;
    SourceText = SourceText.From(content);
  }

  public override string Path { get; }

  public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText;
}
