#region Design
// GeneratorTestHarness: Stub types compiled INTO the contract assembly. The real ApiEndpointAttribute is referenced from the attributes assembly. Note: the generator matches OpenApiTags by simple name "OpenApiTags", so the attribute type must be named exactly that (no "Attribute" suffix).
#endregion

namespace TimeWarp.Architecture.SourceGenerator.Tests;

using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using System;
using System.IO;
using System.Linq;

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
    CSharpParseOptions parseOptions = CSharpParseOptions.Default.WithDocumentationMode(DocumentationMode.Parse);

    CSharpCompilation compilation = CSharpCompilation.Create(
      assemblyName,
      new[]
      {
        CSharpSyntaxTree.ParseText(contractSource, parseOptions),
        CSharpSyntaxTree.ParseText(SupportStubs, parseOptions),
      },
      FrameworkReferences,
      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    Compilation emitCompilation = compilation;
    if (stampMarker)
    {
      GeneratorDriver markerDriver = CSharpGeneratorDriver.Create(
        ImmutableArray.Create(new FastEndpointSourceGenerator().AsSourceGenerator()));
      markerDriver = markerDriver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation updated, out _);
      emitCompilation = updated;
    }

    using MemoryStream peStream = new();
    using MemoryStream xmlStream = new();
    Microsoft.CodeAnalysis.Emit.EmitResult emitResult = emitCompilation.Emit(peStream, xmlDocumentationStream: xmlStream);

    if (!emitResult.Success)
    {
      string errors = string.Join(
        Environment.NewLine,
        emitResult.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString()));
      throw new InvalidOperationException($"Contract assembly failed to compile:{Environment.NewLine}{errors}");
    }

    byte[] xmlBytes = xmlStream.ToArray();
    string documentationXml = System.Text.Encoding.UTF8.GetString(xmlBytes);
    peStream.Position = 0;
    MetadataReference reference = attachDocumentation
      ? MetadataReference.CreateFromStream(peStream, documentation: XmlDocumentationProvider.CreateFromBytes(xmlBytes))
      : MetadataReference.CreateFromStream(peStream);
    return (reference, documentationXml);
  }

  public static GeneratorDriverRunResult Run(MetadataReference contractReference, bool enabled)
    => Run([contractReference], enabled, enabled ? "Test.Contracts" : null);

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

    CSharpCompilation compilation = CSharpCompilation.Create(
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

    GeneratorDriver driver = CSharpGeneratorDriver.Create(
      generators: ImmutableArray.Create(new FastEndpointSourceGenerator().AsSourceGenerator()),
      additionalTexts: additionalTexts,
      optionsProvider: new TestAnalyzerConfigOptionsProvider(options));

    return driver.RunGenerators(compilation).GetRunResult();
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

    var compilation = CSharpCompilation.Create(
      "Test.IngressHost",
      syntaxTrees: Array.Empty<SyntaxTree>(),
      references: references,
      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    var generator = new IngressRoutePrefixGenerator();

    var options = buildProperties.ToDictionary(pair => $"build_property.{pair.Key}", pair => pair.Value);

    GeneratorDriver driver = CSharpGeneratorDriver.Create(
      generators: ImmutableArray.Create(generator.AsSourceGenerator()),
      optionsProvider: new TestAnalyzerConfigOptionsProvider(options));

    return driver.RunGenerators(compilation).GetRunResult();
  }
}
internal sealed class InMemoryAdditionalText : AdditionalText
{
  private readonly SourceText Text;

  public InMemoryAdditionalText(string path, string content)
  {
    Path = path;
    Text = SourceText.From(content);
  }

  public override string Path { get; }

  public override SourceText GetText(CancellationToken cancellationToken = default) => Text;
}
