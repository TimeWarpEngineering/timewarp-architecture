#region Purpose
// Route conflicts, OpenAPI emission, verb coverage, and TWE002 and TWE007 on a contract the
// endpoint generator cannot host.
#endregion

#region Design
// Should_Be_Stable_Across_Dual_Runs_Without_Phantom_Conflicts: Static RouteRegistry self-conflicted on IDE incremental re-runs; Collect batch must not.
// Should_Ignore_Foreign_ApiRouteAttribute_Same_Simple_Name: FQN match only: Other.Lib.ApiRouteAttribute shares the simple name but must not satisfy HostedRouteDiscovery.IsApiRouteAttribute. Fully qualify the attribute application — the harness has global using TimeWarp.Foundation.Features.
#endregion

namespace TimeWarp.Architecture.SourceGenerator.Tests;

internal class FastEndpointSourceGenerator_RouteConflicts_Tests
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FastEndpointSourceGenerator_RouteConflicts_Tests>();

  private const string ConflictingContracts = """
    using TimeWarp.Architecture;
    using TimeWarp.Architecture.Attributes;

    namespace Test.Features.WeatherForecast;

    [ApiEndpoint]
    public static partial class GetWeatherForecasts
    {
        [ApiRoute("api/weather", HttpVerb.Get)]
        public sealed partial class Query { public int? Days { get; set; } }
        public sealed class Response { }
    }

    [ApiEndpoint]
    public static partial class GetCurrentWeather
    {
        [ApiRoute("api/weather", HttpVerb.Get)]
        public sealed partial class Query { public int? Days { get; set; } }
        public sealed class Response { }
    }
    """;

  public static Task Should_Detect_Route_Conflicts_On_All_Parties_And_Generate_None()
  {
    MetadataReference contractMetadataReference = GeneratorTestHarness.CompileContractAssembly(ConflictingContracts);

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.Run(contractMetadataReference, enabled: true);

    ImmutableArray<Diagnostic> diagnostics = generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics).ToImmutableArray();
    ImmutableArray<Diagnostic> conflicts = diagnostics.Where(diagnostic => diagnostic.Id == "TWE003").ToImmutableArray();
    conflicts.Length.ShouldBe(2, "TWE003 must fire once per party in the conflict group");

    foreach (Diagnostic conflictDiagnostic in conflicts)
    {
      string message = conflictDiagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture);
      message.ShouldContain("api/weather");
      message.ShouldContain("GetWeatherForecasts");
      message.ShouldContain("GetCurrentWeather");
    }

    int generatedCount = generatorDriverRunResult.Results.Sum(generatorRunResult => generatorRunResult.GeneratedSources.Length);
    generatedCount.ShouldBe(0, "no endpoint in a conflict group is generated");

    return Task.CompletedTask;
  }

  public static Task Should_Be_Stable_Across_Dual_Runs_Without_Phantom_Conflicts()
  {
    MetadataReference contractMetadataReference = GeneratorTestHarness.CompileContractAssembly("""
      using TimeWarp.Architecture;
      using TimeWarp.Architecture.Attributes;

      namespace Test.Features.Items;

      [ApiEndpoint]
      public static partial class GetItem
      {
          [ApiRoute("api/items/{id}", HttpVerb.Get)]
          public sealed partial class Query { public string? Id { get; set; } }
          public sealed class Response { }
      }
      """);

    CSharpCompilation csharpCompilation = CSharpCompilation.Create(
      "Test.Server",
      syntaxTrees: [CSharpSyntaxTree.ParseText(GeneratorTestHarness.HostSupportStubs)],
      references: new[]
      {
        MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(ApiEndpointAttribute).Assembly.Location),
        contractMetadataReference,
      },
      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    var fastEndpointSourceGenerator = new FastEndpointSourceGenerator();
    Dictionary<string, string> options = new()
    {
      ["build_property.EnableApiEndpointGeneration"] = "true",
      ["build_property.ApiEndpointContractAssemblies"] = "Test.Contracts",
    };

    GeneratorDriver generatorDriver = CSharpGeneratorDriver.Create(
      generators: ImmutableArray.Create(fastEndpointSourceGenerator.AsSourceGenerator()),
      optionsProvider: new TestAnalyzerConfigOptionsProvider(options));

    generatorDriver = generatorDriver.RunGenerators(csharpCompilation);
    GeneratorDriverRunResult firstGeneratorDriverRunResult = generatorDriver.GetRunResult();
    firstGeneratorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics).ShouldNotContain(diagnostic => diagnostic.Id == "TWE003");
    firstGeneratorDriverRunResult.Results.Sum(generatorRunResult => generatorRunResult.GeneratedSources.Length).ShouldBe(1);

    generatorDriver = generatorDriver.RunGenerators(csharpCompilation);
    GeneratorDriverRunResult secondGeneratorDriverRunResult = generatorDriver.GetRunResult();
    secondGeneratorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics).ShouldNotContain(diagnostic => diagnostic.Id == "TWE003");
    secondGeneratorDriverRunResult.Results.Sum(generatorRunResult => generatorRunResult.GeneratedSources.Length).ShouldBe(1);

    return Task.CompletedTask;
  }
}

internal class FastEndpointSourceGenerator_OpenApi_Tests
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FastEndpointSourceGenerator_OpenApi_Tests>();

  private static readonly MetadataReference OperationAttributeMetadataReference =
    MetadataReference.CreateFromFile(typeof(TimeWarp.Contracts.OperationAttribute).Assembly.Location);

  private const string DocumentedContract = """
    using TimeWarp.Architecture;
    using TimeWarp.Architecture.Attributes;

    namespace Test.Features.WeatherForecast;

    [ApiEndpoint]
    [OpenApiTags("Weather", "Forecasting")]
    public static partial class GetWeatherForecasts
    {
        [ApiRoute("api/weatherForecasts", HttpVerb.Get)]
        [TimeWarp.Contracts.Operation
        (
          "weather-forecasts.list",
          Description = "Gets weather forecasts for specified days",
          Details = "Retrieves detailed weather forecasts including temperature and conditions"
        )]
        public sealed partial class Query
        {
            public int? Days { get; set; }
        }

        public sealed class Response { }
    }
    """;

  public static Task Should_Generate_OpenApi_Documentation()
  {
    MetadataReference contractMetadataReference = GeneratorTestHarness.CompileContractAssembly(DocumentedContract);

    GeneratorDriverRunResult generatorDriverRunResult =
      GeneratorTestHarness.Run([contractMetadataReference, OperationAttributeMetadataReference], enabled: true, "Test.Contracts");

    ImmutableArray<GeneratedSourceResult> generated =
      generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.GeneratedSources).ToImmutableArray();
    generated.Length.ShouldBe(1);

    string generatedCode = generated[0].SourceText.ToString();

    generatedCode.ShouldContain("Gets weather forecasts for specified days");
    generatedCode.ShouldContain("Retrieves detailed weather forecasts including temperature and conditions");

    generatedCode.ShouldContain("Tags(");
    generatedCode.ShouldContain("WithTags(");
    generatedCode.ShouldContain("\"WeatherForecast\"");
    generatedCode.ShouldContain("\"Weather\"");
    generatedCode.ShouldContain("\"Forecasting\"");

    generatedCode.ShouldNotContain("ExampleRequest");
    generatedCode.ShouldContain("s.Summary =");
    generatedCode.ShouldContain("s.Description =");

    return Task.CompletedTask;
  }

  public static Task Should_Append_Anonymous_Reason_To_Operation_Details()
  {
    MetadataReference contractMetadataReference = GeneratorTestHarness.CompileContractAssembly("""
      using TimeWarp.Architecture;
      using TimeWarp.Architecture.Attributes;

      namespace Test.Features.Profiles;

      [ApiEndpoint]
      [EndpointAllowAnonymous("Dual-mode demo read.")]
      public static partial class GetProfile
      {
          [ApiRoute("api/Users/Current/Profile", HttpVerb.Get)]
          [TimeWarp.Contracts.Operation
          (
            "profiles.get-current",
            Description = "Loads the current profile.",
            Details = "Anonymous callers receive the demo profile."
          )]
          public sealed partial class Query { }

          public sealed class Response { }
      }
      """);

    GeneratorDriverRunResult generatorDriverRunResult =
      GeneratorTestHarness.Run([contractMetadataReference, OperationAttributeMetadataReference], enabled: true, "Test.Contracts");
    string generatedCode = generatorDriverRunResult.Results
      .SelectMany(static generatorRunResult => generatorRunResult.GeneratedSources)
      .Single()
      .SourceText.ToString();

    generatedCode.ShouldContain("s.Summary = \"Loads the current profile.\";");
    generatedCode.ShouldContain(
      "Anonymous callers receive the demo profile. Intentionally anonymous. Dual-mode demo read.");
    generatedCode.ShouldContain("WithTags(");
    generatedCode.ShouldNotContain("ProducesProblem(400");

    return Task.CompletedTask;
  }
}

internal class FastEndpointSourceGenerator_ShapeAndVerb_Tests
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FastEndpointSourceGenerator_ShapeAndVerb_Tests>();

  public static Task Should_Report_TWE002_When_Missing_Query_Or_Command()
  {
    MetadataReference contractMetadataReference = GeneratorTestHarness.CompileContractAssembly("""
      using TimeWarp.Architecture.Attributes;

      namespace Test.Features.Broken;

      [ApiEndpoint]
      public static partial class NoRequestNested
      {
          public sealed class Response { }
      }
      """);

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.Run(contractMetadataReference, enabled: true);

    ImmutableArray<Diagnostic> diagnostics = generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics).ToImmutableArray();
    diagnostics.ShouldContain(diagnostic => diagnostic.Id == "TWE002" && diagnostic.Severity == DiagnosticSeverity.Error);
    generatorDriverRunResult.Results.Sum(generatorRunResult => generatorRunResult.GeneratedSources.Length).ShouldBe(0);

    return Task.CompletedTask;
  }

  public static Task Should_Report_TWE007_For_Unknown_HttpVerb()
  {
    MetadataReference contractMetadataReference = GeneratorTestHarness.CompileContractAssembly("""
      using TimeWarp.Architecture;
      using TimeWarp.Architecture.Attributes;

      namespace Test.Features.Items;

      [ApiEndpoint]
      public static partial class TraceItem
      {
          [ApiRoute("api/items/trace", HttpVerb.Trace)]
          public sealed partial class Query { public string? Id { get; set; } }
          public sealed class Response { }
      }
      """);

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.Run(contractMetadataReference, enabled: true);

    ImmutableArray<Diagnostic> diagnostics = generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics).ToImmutableArray();
    diagnostics.ShouldContain(diagnostic => diagnostic.Id == "TWE007" && diagnostic.Severity == DiagnosticSeverity.Error);
    generatorDriverRunResult.Results.Sum(generatorRunResult => generatorRunResult.GeneratedSources.Length).ShouldBe(0);
    string allSources = string.Join("\n", generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.GeneratedSources).Select(generatedSourceResult => generatedSourceResult.SourceText.ToString()));
    allSources.ShouldNotContain("""Get("api/items/trace")""");

    return Task.CompletedTask;
  }

  public static Task Should_Report_TWE007_When_ApiRoute_Missing()
  {
    MetadataReference contractMetadataReference = GeneratorTestHarness.CompileContractAssembly("""
      using TimeWarp.Architecture.Attributes;

      namespace Test.Features.Broken;

      [ApiEndpoint]
      public static partial class NoApiRoute
      {
          public sealed partial class Query { public string? Id { get; set; } }
          public sealed class Response { }
      }
      """);

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.Run(contractMetadataReference, enabled: true);

    ImmutableArray<Diagnostic> diagnostics = generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics).ToImmutableArray();
    diagnostics.ShouldContain(diagnostic =>
      diagnostic.Id == "TWE007"
      && diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Contains("missing ApiRoute"));
    generatorDriverRunResult.Results.Sum(generatorRunResult => generatorRunResult.GeneratedSources.Length).ShouldBe(0);

    return Task.CompletedTask;
  }

  public static Task Should_Ignore_Foreign_ApiRouteAttribute_Same_Simple_Name()
  {
    MetadataReference contractMetadataReference = GeneratorTestHarness.CompileContractAssembly("""
      using TimeWarp.Architecture.Attributes;

      namespace Other.Lib
      {
          internal sealed class ApiRouteAttribute : System.Attribute
          {
              public ApiRouteAttribute(string route, int verb) { }
          }
      }

      namespace Test.Features.Broken
      {
          [ApiEndpoint]
          public static partial class ForeignApiRoute
          {
              [Other.Lib.ApiRoute("api/collided", 1)]
              public sealed partial class Query { public string? Id { get; set; } }
              public sealed class Response { }
          }
      }
      """);

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.Run(contractMetadataReference, enabled: true);

    ImmutableArray<Diagnostic> diagnostics = generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics).ToImmutableArray();
    diagnostics.ShouldContain(diagnostic =>
      diagnostic.Id == "TWE007"
      && diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Contains("missing ApiRoute"));
    generatorDriverRunResult.Results.Sum(generatorRunResult => generatorRunResult.GeneratedSources.Length).ShouldBe(0);
    string allSources = string.Join("\n", generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.GeneratedSources).Select(generatedSourceResult => generatedSourceResult.SourceText.ToString()));
    allSources.ShouldNotContain("api/collided");

    return Task.CompletedTask;
  }

  public static Task Should_Report_TWE007_When_Route_Template_Empty()
  {
    MetadataReference contractMetadataReference = GeneratorTestHarness.CompileContractAssembly("""
      using TimeWarp.Architecture;
      using TimeWarp.Architecture.Attributes;

      namespace Test.Features.Broken;

      [ApiEndpoint]
      public static partial class EmptyRoute
      {
          [ApiRoute("", HttpVerb.Get)]
          public sealed partial class Query { public string? Id { get; set; } }
          public sealed class Response { }
      }
      """);

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.Run(contractMetadataReference, enabled: true);

    ImmutableArray<Diagnostic> diagnostics = generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics).ToImmutableArray();
    diagnostics.ShouldContain(diagnostic =>
      diagnostic.Id == "TWE007"
      && diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Contains("empty route"));
    generatorDriverRunResult.Results.Sum(generatorRunResult => generatorRunResult.GeneratedSources.Length).ShouldBe(0);

    return Task.CompletedTask;
  }

  public static Task Should_Emit_Head_And_Options_Verbs()
  {
    MetadataReference contractMetadataReference = GeneratorTestHarness.CompileContractAssembly("""
      using TimeWarp.Architecture;
      using TimeWarp.Architecture.Attributes;

      namespace Test.Features.Probe;

      [ApiEndpoint]
      public static partial class HeadProbe
      {
          [ApiRoute("api/probe", HttpVerb.Head)]
          public sealed partial class Query { public string? Id { get; set; } }
          public sealed class Response { }
      }

      [ApiEndpoint]
      public static partial class OptionsProbe
      {
          [ApiRoute("api/probe", HttpVerb.Options)]
          public sealed partial class Query { public string? Id { get; set; } }
          public sealed class Response { }
      }
      """);

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.Run(contractMetadataReference, enabled: true);

    ImmutableArray<GeneratedSourceResult> generated =
      generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.GeneratedSources).ToImmutableArray();
    generated.Length.ShouldBe(2);

    string all = string.Join("\n", generated.Select(generatedSourceResult => generatedSourceResult.SourceText.ToString()));
    all.ShouldContain("""Head("api/probe")""");
    all.ShouldContain("""Options("api/probe")""");
    generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics)
      .ShouldNotContain(diagnostic => diagnostic.Id == "TWE003" || diagnostic.Id == "TWE007");

    return Task.CompletedTask;
  }

  public static Task Should_Skip_ClientOnly_ApiEndpoint_Without_Emission()
  {
    MetadataReference contractMetadataReference = GeneratorTestHarness.CompileContractAssembly("""
      using TimeWarp.Architecture;
      using TimeWarp.Architecture.Attributes;

      namespace Test.Features.Mock;

      [ApiEndpoint]
      [ClientOnlyContract("SPA mock only — not hosted.")]
      public static partial class MockOnly
      {
          [ApiRoute("api/mock-only", HttpVerb.Get)]
          public sealed partial class Query { public string? Id { get; set; } }
          public sealed class Response { }
      }

      [ApiEndpoint]
      public static partial class NestedClientOnly
      {
          [ApiRoute("api/nested-mock", HttpVerb.Get)]
          [ClientOnlyContract("ClientOnly on nested Query.")]
          public sealed partial class Query { public string? Id { get; set; } }
          public sealed class Response { }
      }
      """);

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.Run(contractMetadataReference, enabled: true);

    generatorDriverRunResult.Results.Sum(generatorRunResult => generatorRunResult.GeneratedSources.Length).ShouldBe(0);
    generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics)
      .ShouldNotContain(diagnostic => diagnostic.Id == "TWE002" || diagnostic.Id == "TWE003" || diagnostic.Id == "TWE007");

    return Task.CompletedTask;
  }
}
