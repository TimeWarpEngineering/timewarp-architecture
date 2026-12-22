#region Purpose
// FastEndpoint assembly-marker + ApiEndpointContractAssemblies allow-list.
#endregion

namespace TimeWarp.Architecture.SourceGenerator.Tests;

internal class FastEndpointSourceGenerator_ContractAssemblies_Tests
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FastEndpointSourceGenerator_ContractAssemblies_Tests>();

  private const string WeatherContract = """
    using TimeWarp.Architecture;
    using TimeWarp.Architecture.Attributes;

    namespace Test.Features.WeatherForecast;

    [ApiEndpoint]
    public static partial class GetWeatherForecasts
    {
        [ApiRoute("api/weatherForecasts", HttpVerb.Get)]
        public sealed partial class Query
        {
            public int? Days { get; set; }
        }

        public sealed class Response { }
    }
    """;

  private const string RolesContract = """
    using TimeWarp.Architecture;
    using TimeWarp.Architecture.Attributes;

    namespace Test.Features.Admin.Roles;

    [ApiEndpoint]
    public static partial class CreateRole
    {
        [ApiRoute("api/admin/roles", HttpVerb.Post)]
        public sealed partial class Command
        {
            public string? Name { get; set; }
        }

        public sealed class Response { }
    }
    """;

  public static Task Should_Stamp_Assembly_Marker_When_ApiEndpoint_Exists()
  {
    string generated = ConcatGenerated(RunOnSource(WeatherContract));
    generated.ShouldContain("internal sealed class ApiEndpointsEmbeddedAttribute : System.Attribute");
    generated.ShouldContain("[assembly: TimeWarp.Architecture.ApiEndpointsEmbedded]");
    generated.ShouldNotContain("GetWeatherForecastsEndpoint");
    return Task.CompletedTask;
  }

  public static Task Should_Not_Stamp_Assembly_Marker_Without_ApiEndpoint()
  {
    string generated = ConcatGenerated(RunOnSource("namespace Sample; public class Nothing;"));
    generated.ShouldNotContain("[assembly: TimeWarp.Architecture.ApiEndpointsEmbedded]");
    generated.ShouldNotContain("ApiEndpointsEmbeddedAttribute");
    return Task.CompletedTask;
  }

  public static Task Should_Report_TWE008_When_Allow_List_Empty()
  {
    MetadataReference contractMetadataReference = GeneratorTestHarness.CompileContractAssembly(WeatherContract);

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.Run([contractMetadataReference], enabled: true, contractAssemblies: null);

    generatorDriverRunResult.Diagnostics.ShouldContain(static diagnostic => diagnostic.Id == "TWE008" && diagnostic.Severity == DiagnosticSeverity.Error);
    generatorDriverRunResult.Results.Sum(static generatorRunResult => generatorRunResult.GeneratedSources.Length).ShouldBe(0);
    return Task.CompletedTask;
  }

  public static Task Should_Report_TWE008_When_Configured_Assembly_Not_Found()
  {
    MetadataReference contractMetadataReference = GeneratorTestHarness.CompileContractAssembly(WeatherContract);

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.Run(
      [contractMetadataReference],
      enabled: true,
      contractAssemblies: "web-contractz");

    generatorDriverRunResult.Diagnostics.ShouldContain(static diagnostic =>
      diagnostic.Id == "TWE008"
      && diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("web-contractz"));
    generatorDriverRunResult.Results.Sum(static generatorRunResult => generatorRunResult.GeneratedSources.Length).ShouldBe(0);
    return Task.CompletedTask;
  }

  public static Task Should_Report_TWE008_When_Configured_Assembly_Is_Unmarked()
  {
    MetadataReference unmarkedMetadataReference = GeneratorTestHarness.CompileContractAssembly(
      WeatherContract,
      "Test.Contracts",
      stampMarker: false);

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.Run(
      [unmarkedMetadataReference],
      enabled: true,
      contractAssemblies: "Test.Contracts");

    generatorDriverRunResult.Diagnostics.ShouldContain(static diagnostic =>
      diagnostic.Id == "TWE008"
      && diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("ApiEndpointsEmbedded"));
    generatorDriverRunResult.Results.Sum(static generatorRunResult => generatorRunResult.GeneratedSources.Length).ShouldBe(0);
    return Task.CompletedTask;
  }

  public static Task Should_Generate_Only_From_Allow_Listed_Marked_Assembly()
  {
    MetadataReference webMetadataReference = GeneratorTestHarness.CompileContractAssembly(RolesContract, "web-contracts");
    MetadataReference apiMetadataReference = GeneratorTestHarness.CompileContractAssembly(WeatherContract, "api-contracts");

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.Run(
      [webMetadataReference, apiMetadataReference],
      enabled: true,
      contractAssemblies: "web-contracts");

    ImmutableArray<GeneratedSourceResult> generated =
      generatorDriverRunResult.Results.SelectMany(static generatorRunResult => generatorRunResult.GeneratedSources).ToImmutableArray();
    generated.Length.ShouldBe(1);
    string generatedCode = generated[0].SourceText.ToString();
    generatedCode.ShouldContain("CreateRoleEndpoint");
    generatedCode.ShouldNotContain("GetWeatherForecastsEndpoint");
    generatorDriverRunResult.Diagnostics.ShouldNotContain(static diagnostic => diagnostic.Id == "TWE008");
    return Task.CompletedTask;
  }

  public static Task Should_Skip_Unmarked_Foreign_Assembly_Even_When_It_Has_ApiEndpoint()
  {
    MetadataReference webMetadataReference = GeneratorTestHarness.CompileContractAssembly(RolesContract, "web-contracts");
    MetadataReference unmarkedApiMetadataReference = GeneratorTestHarness.CompileContractAssembly(
      WeatherContract,
      "api-contracts",
      stampMarker: false);

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.Run(
      [webMetadataReference, unmarkedApiMetadataReference],
      enabled: true,
      contractAssemblies: "web-contracts");

    ImmutableArray<GeneratedSourceResult> generated =
      generatorDriverRunResult.Results.SelectMany(static generatorRunResult => generatorRunResult.GeneratedSources).ToImmutableArray();
    generated.Length.ShouldBe(1);
    generated[0].SourceText.ToString().ShouldContain("CreateRoleEndpoint");
    generated[0].SourceText.ToString().ShouldNotContain("GetWeatherForecastsEndpoint");
    return Task.CompletedTask;
  }

  private static GeneratorDriverRunResult RunOnSource(string source)
  {
    CSharpParseOptions csharpParseOptions = CSharpParseOptions.Default.WithDocumentationMode(DocumentationMode.Parse);
    CSharpCompilation csharpCompilation = CSharpCompilation.Create(
      "web-contracts",
      [
        CSharpSyntaxTree.ParseText(source, csharpParseOptions),
        CSharpSyntaxTree.ParseText(GeneratorTestHarness.SupportStubs, csharpParseOptions),
      ],
      ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Where(static path => path.Length > 0)
        .Select(static path => (MetadataReference)MetadataReference.CreateFromFile(path))
        .Append(MetadataReference.CreateFromFile(typeof(ApiEndpointAttribute).Assembly.Location)),
      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    GeneratorDriver generatorDriver = CSharpGeneratorDriver.Create(
      ImmutableArray.Create(new FastEndpointSourceGenerator().AsSourceGenerator()));
    return generatorDriver.RunGenerators(csharpCompilation).GetRunResult();
  }

  private static string ConcatGenerated(GeneratorDriverRunResult generatorDriverRunResult)
    => string.Join("\n", generatorDriverRunResult.Results.SelectMany(static generatorRunResult => generatorRunResult.GeneratedSources).Select(static generatedSourceResult => generatedSourceResult.SourceText.ToString()));
}
