#region Purpose
// Exercises IngressRoutePrefixGenerator: the enabled/disabled gate and the TWA0017/TWA0018/TWA0019
// diagnostics. Each contract set is compiled into its own named metadata assembly.
#endregion

#region Design
// Should_Emit_Empty_All_When_Enabled_With_No_Participating_Contracts: A contracts assembly with no [ApiEndpoint] api routes — enabled still emits, with an empty All, so the AppHost foreach compiles in every flag combo.
// Should_Report_TWA0018_For_NonDerivable_Prefixes: Bare "api" (no top-level segment) and a parameterized second segment cannot be collapsed to a top-level ingress prefix.
// Should_Report_TWA0019_When_Configured_Assembly_Not_Found: a typo in the configured assembly
// name matches nothing, so every carve-out would silently vanish. The diagnostic must fire, and All still emits empty.
// Should_Report_TWA0019_When_Configured_Assembly_Is_Unmarked: the assembly is referenced and listed
// but lacks the embedded marker, so discovery skips it and All would silently empty. Marker absence
// fires the same diagnostic as a typo.
// Should_Report_TWA0017_When_Web_Prefix_Shadows_Foreign_Contract: a web route whose prefix equals
// an api route would let the web catch-all capture requests meant for Api.Server.
// Should_Report_TWA0017_For_Reserved_Grpc_Prefix: a web route whose first segment is the reserved
// grpc prefix would be captured ahead of the grpc backend.
#endregion

namespace TimeWarp.Architecture.SourceGenerator.Tests;

using static TimeWarp.Architecture.SourceGenerator.Tests.IngressRoutePrefixGeneratorTestFixture;

internal class IngressRoutePrefixGenerator_Diagnostics_Tests
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<IngressRoutePrefixGenerator_Diagnostics_Tests>();

  public static Task Should_Not_Generate_When_Disabled()
  {
    MetadataReference webMetadataReference = GeneratorTestHarness.CompileContractAssembly(WebContracts, "web-contracts");

    var options = new Dictionary<string, string> { ["IngressWebContractAssemblies"] = "web-contracts" };
    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.RunIngress(new[] { webMetadataReference }, options);

    generatorDriverRunResult.Results.Sum(generatorRunResult => generatorRunResult.GeneratedSources.Length).ShouldBe(0);

    return Task.CompletedTask;
  }

  public static Task Should_Emit_Empty_All_When_Enabled_With_No_Participating_Contracts()
  {
    const string noRoutes = """
      namespace Test.Web.Empty;
      public static class Nothing { }
      """;
    MetadataReference webMetadataReference = GeneratorTestHarness.CompileContractAssembly(noRoutes, "web-contracts");

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.RunIngress(new[] { webMetadataReference }, EnabledForWebContracts());

    string generated = GeneratedSource(generatorDriverRunResult);
    generated.ShouldContain("public static class WebServerApiRoutePrefixes");
    generated.ShouldContain("ImmutableArray<string>.Empty");

    return Task.CompletedTask;
  }

  public static Task Should_Report_TWA0019_When_Configured_Assembly_Not_Found()
  {
    MetadataReference webMetadataReference = GeneratorTestHarness.CompileContractAssembly(WebContracts, "web-contracts");

    Dictionary<string, string> options = new()
    {
      ["EnableIngressRouteGeneration"] = "true",
      ["IngressWebContractAssemblies"] = "web-contractz",
    };
    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.RunIngress(new[] { webMetadataReference }, options);

    generatorDriverRunResult.Diagnostics.ShouldContain(diagnostic => diagnostic.Id == "TWA0019");
    string generated = GeneratedSource(generatorDriverRunResult);
    generated.ShouldContain("public static class WebServerApiRoutePrefixes");
    generated.ShouldContain("ImmutableArray<string>.Empty");

    return Task.CompletedTask;
  }

  public static Task Should_Report_TWA0019_When_Configured_Assembly_Is_Unmarked()
  {
    MetadataReference unmarkedMetadataReference = GeneratorTestHarness.CompileContractAssembly(
      WebContracts,
      "web-contracts",
      stampMarker: false);

    Dictionary<string, string> options = new()
    {
      ["EnableIngressRouteGeneration"] = "true",
      ["IngressWebContractAssemblies"] = "web-contracts",
    };
    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.RunIngress(new[] { unmarkedMetadataReference }, options);

    generatorDriverRunResult.Diagnostics.ShouldContain(diagnostic => diagnostic.Id == "TWA0019");
    string generated = GeneratedSource(generatorDriverRunResult);
    generated.ShouldContain("public static class WebServerApiRoutePrefixes");
    generated.ShouldContain("ImmutableArray<string>.Empty");

    return Task.CompletedTask;
  }

  public static Task Should_Report_TWA0017_When_Web_Prefix_Shadows_Foreign_Contract()
  {
    const string webCollides = """
      using TimeWarp.Architecture;
      using TimeWarp.Architecture.Attributes;

      namespace Test.Web.Features;

      [ApiEndpoint]
      public static partial class GetWeather
      {
          [ApiRoute("api/weatherforecast", HttpVerb.Get)]
          public sealed partial class Query { }
          public sealed class Response { }
      }
      """;
    const string apiContracts = """
      using TimeWarp.Architecture;
      using TimeWarp.Architecture.Attributes;

      namespace Test.Api.Features;

      [ApiEndpoint]
      public static partial class GetWeatherForecasts
      {
          [ApiRoute("api/weatherforecast", HttpVerb.Get)]
          public sealed partial class Query { }
          public sealed class Response { }
      }
      """;

    MetadataReference webMetadataReference = GeneratorTestHarness.CompileContractAssembly(webCollides, "web-contracts");
    MetadataReference apiMetadataReference = GeneratorTestHarness.CompileContractAssembly(apiContracts, "api-contracts");

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.RunIngress(new[] { webMetadataReference, apiMetadataReference }, EnabledForWebContracts());

    generatorDriverRunResult.Diagnostics.ShouldContain(diagnostic => diagnostic.Id == "TWA0017");

    return Task.CompletedTask;
  }

  public static Task Should_Report_TWA0017_For_Reserved_Grpc_Prefix()
  {
    const string webGrpc = """
      using TimeWarp.Architecture;
      using TimeWarp.Architecture.Attributes;

      namespace Test.Web.Features;

      [ApiEndpoint]
      public static partial class Grpcish
      {
          [ApiRoute("grpc/reflection", HttpVerb.Post)]
          public sealed partial class Command { }
          public sealed class Response { }
      }
      """;
    MetadataReference webMetadataReference = GeneratorTestHarness.CompileContractAssembly(webGrpc, "web-contracts");

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.RunIngress(new[] { webMetadataReference }, EnabledForWebContracts());

    generatorDriverRunResult.Diagnostics.ShouldContain(diagnostic => diagnostic.Id == "TWA0017");

    return Task.CompletedTask;
  }

  public static Task Should_Report_TWA0018_For_NonDerivable_Prefixes()
  {
    const string nonDerivable = """
      using TimeWarp.Architecture;
      using TimeWarp.Architecture.Attributes;

      namespace Test.Web.Features;

      [ApiEndpoint]
      public static partial class BareApi
      {
          [ApiRoute("api", HttpVerb.Get)]
          public sealed partial class Query { }
          public sealed class Response { }
      }

      [ApiEndpoint]
      public static partial class ParamSecond
      {
          [ApiRoute("api/{tenant}/things", HttpVerb.Get)]
          public sealed partial class Query { }
          public sealed class Response { }
      }
      """;
    MetadataReference webMetadataReference = GeneratorTestHarness.CompileContractAssembly(nonDerivable, "web-contracts");

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.RunIngress(new[] { webMetadataReference }, EnabledForWebContracts());

    generatorDriverRunResult.Diagnostics.Count(diagnostic => diagnostic.Id == "TWA0018").ShouldBe(2);
    string generated = GeneratedSource(generatorDriverRunResult);
    generated.ShouldContain("ImmutableArray<string>.Empty");

    return Task.CompletedTask;
  }
}
