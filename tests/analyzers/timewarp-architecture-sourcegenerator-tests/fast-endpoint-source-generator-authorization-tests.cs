#region Purpose
// Verifies FastEndpointSourceGenerator carries [EndpointAuthorize] onto the generated endpoint:
// policies, roles, authentication schemes, and the explicit anonymous opt-out.
#endregion

namespace TimeWarp.Architecture.SourceGenerator.Tests;

internal class FastEndpointSourceGenerator_Authorization_Tests
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FastEndpointSourceGenerator_Authorization_Tests>();

  private const string PolicyAuthorizedContract = """
    using TimeWarp.Architecture;
    using TimeWarp.Architecture.Attributes;

    namespace Test.Features.Admin;

    [ApiEndpoint]
    [EndpointTenant]
    [EndpointAuthorize(Policy = "AdminOnly")]
    public static partial class GetAdminStats
    {
        [ApiRoute("api/admin/stats", HttpVerb.Get)]
        public sealed partial class Query { }

        public sealed class Response { }
    }
    """;

  public static Task Should_Emit_Policies_For_EndpointAuthorize_Policy()
  {
    MetadataReference contractMetadataReference = GeneratorTestHarness.CompileContractAssembly(PolicyAuthorizedContract);

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.Run(contractMetadataReference, enabled: true);

    string generatedCode = generatorDriverRunResult.Results
      .SelectMany(generatorRunResult => generatorRunResult.GeneratedSources)
      .Single()
      .SourceText.ToString();

    generatedCode.ShouldContain("Description(d => d.WithMetadata(new TenantEndpointAttribute()));");
    generatedCode.ShouldContain("""Policies("AdminOnly")""");
    generatedCode.ShouldNotContain("AllowAnonymous");
    generatedCode.ShouldNotContain("RequireAuthorization");

    return Task.CompletedTask;
  }

  private const string RolesAuthorizedContract = """
    using TimeWarp.Architecture;
    using TimeWarp.Architecture.Attributes;

    namespace Test.Features.Admin;

    [ApiEndpoint]
    [EndpointAuthorize(Roles = "Admin,Manager")]
    public static partial class GetTeamRoster
    {
        [ApiRoute("api/admin/roster", HttpVerb.Get)]
        public sealed partial class Query { }

        public sealed class Response { }
    }
    """;

  public static Task Should_Emit_Roles_For_EndpointAuthorize_Roles()
  {
    MetadataReference contractMetadataReference = GeneratorTestHarness.CompileContractAssembly(RolesAuthorizedContract);

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.Run(contractMetadataReference, enabled: true);

    string generatedCode = generatorDriverRunResult.Results
      .SelectMany(generatorRunResult => generatorRunResult.GeneratedSources)
      .Single()
      .SourceText.ToString();

    generatedCode.ShouldNotContain("TenantEndpointAttribute");
    generatedCode.ShouldContain("""Roles("Admin", "Manager")""");
    generatedCode.ShouldNotContain("AllowAnonymous");

    return Task.CompletedTask;
  }

  private const string SchemesOnlyContract = """
    using TimeWarp.Architecture;
    using TimeWarp.Architecture.Attributes;

    namespace Test.Features.Agents;

    [ApiEndpoint]
    [EndpointAuthorize(AuthenticationSchemes = "Bearer")]
    public static partial class GetAgentIdentity
    {
        [ApiRoute("api/agents/me", HttpVerb.Get)]
        public sealed partial class Query { }

        public sealed class Response { }
    }
    """;

  public static Task Should_Emit_AuthSchemes_Without_AllowAnonymous()
  {
    MetadataReference contractMetadataReference = GeneratorTestHarness.CompileContractAssembly(SchemesOnlyContract);

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.Run(contractMetadataReference, enabled: true);

    string generatedCode = generatorDriverRunResult.Results
      .SelectMany(generatorRunResult => generatorRunResult.GeneratedSources)
      .Single()
      .SourceText.ToString();

    generatedCode.ShouldContain("""AuthSchemes("Bearer")""");
    generatedCode.ShouldNotContain("AllowAnonymous");
    generatedCode.ShouldNotContain("RequireAuthorization");

    return Task.CompletedTask;
  }

  private const string PolicyAndSchemesContract = """
    using TimeWarp.Architecture;
    using TimeWarp.Architecture.Attributes;

    namespace Test.Features.Admin;

    [ApiEndpoint]
    [EndpointAuthorize(Policy = "CanViewRolesPage", AuthenticationSchemes = "identity-session,mock-identity-session")]
    public static partial class GetRolesForTest
    {
        [ApiRoute("api/admin/roles", HttpVerb.Get)]
        public sealed partial class Query { }

        public sealed class Response { }
    }
    """;

  public static Task Should_Emit_Both_AuthSchemes_And_Policies_When_Both_Set()
  {
    MetadataReference contractMetadataReference = GeneratorTestHarness.CompileContractAssembly(PolicyAndSchemesContract);

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.Run(contractMetadataReference, enabled: true);

    string generatedCode = generatorDriverRunResult.Results
      .SelectMany(generatorRunResult => generatorRunResult.GeneratedSources)
      .Single()
      .SourceText.ToString();

    generatedCode.ShouldContain("""AuthSchemes("identity-session", "mock-identity-session")""");
    generatedCode.ShouldContain("""Policies("CanViewRolesPage")""");
    generatedCode.ShouldNotContain("AllowAnonymous");
    generatedCode.ShouldNotContain("RequireAuthorization");

    return Task.CompletedTask;
  }

  private const string ExplicitAnonymousContract = """
    using TimeWarp.Architecture;
    using TimeWarp.Architecture.Attributes;

    namespace Test.Features.Hello;

    [ApiEndpoint]
    [EndpointAllowAnonymous("Public demo endpoint; no security surface.")]
    public static partial class SayHello
    {
        [ApiRoute("api/hello", HttpVerb.Get)]
        public sealed partial class Query { }

        public sealed class Response { }
    }
    """;

  public static Task Should_Emit_AllowAnonymous_For_EndpointAllowAnonymous()
  {
    MetadataReference contractMetadataReference = GeneratorTestHarness.CompileContractAssembly(ExplicitAnonymousContract);

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.Run(contractMetadataReference, enabled: true);

    string generatedCode = generatorDriverRunResult.Results
      .SelectMany(generatorRunResult => generatorRunResult.GeneratedSources)
      .Single()
      .SourceText.ToString();

    generatedCode.ShouldContain("AllowAnonymous()");
    generatedCode.ShouldContain(
      "Intentionally anonymous. Public demo endpoint; no security surface.");
    generatedCode.ShouldNotContain("ProducesProblem(400");

    return Task.CompletedTask;
  }

  private const string BothMarkersContract = """
    using TimeWarp.Architecture;
    using TimeWarp.Architecture.Attributes;

    namespace Test.Features.Admin;

    [ApiEndpoint]
    [EndpointAuthorize(Policy = "AdminOnly")]
    [EndpointAllowAnonymous("Contradictory marker for this test.")]
    public static partial class GetConflictedStats
    {
        [ApiRoute("api/admin/conflicted-stats", HttpVerb.Get)]
        public sealed partial class Query { }

        public sealed class Response { }
    }
    """;

  public static Task Should_Prefer_EndpointAuthorize_When_Both_Markers_Present()
  {
    MetadataReference contractMetadataReference = GeneratorTestHarness.CompileContractAssembly(BothMarkersContract);

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.Run(contractMetadataReference, enabled: true);

    string generatedCode = generatorDriverRunResult.Results
      .SelectMany(generatorRunResult => generatorRunResult.GeneratedSources)
      .Single()
      .SourceText.ToString();

    generatedCode.ShouldContain("""Policies("AdminOnly")""");
    generatedCode.ShouldNotContain("AllowAnonymous");

    return Task.CompletedTask;
  }

  public static Task Should_Leave_Endpoint_Emission_Unchanged_When_Operation_Is_Present()
  {
    const string source = """
      using TimeWarp.Architecture;
      using TimeWarp.Architecture.Attributes;

      namespace TimeWarp.Contracts
      {
          [System.AttributeUsage(System.AttributeTargets.Class)]
          public sealed class OperationAttribute : System.Attribute
          {
              public OperationAttribute(string name) { }
              public string? Description { get; set; }
          }
      }

      namespace Test.Features.WeatherForecast
      {
          [ApiEndpoint]
          public static partial class GetWeatherForecasts
          {
              [TimeWarp.Contracts.Operation("weather.get", Description = "Forecast")]
              [ApiRoute("api/weatherForecasts", HttpVerb.Get)]
              public sealed partial class Query
              {
                  public int? Days { get; set; }
              }

              public sealed class Response { }
          }
      }
      """;

    MetadataReference contractMetadataReference = GeneratorTestHarness.CompileContractAssembly(source);
    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.Run(contractMetadataReference, enabled: true);
    string generatedCode = generatorDriverRunResult.Results
      .SelectMany(generatorRunResult => generatorRunResult.GeneratedSources)
      .Single()
      .SourceText.ToString();

    generatedCode.ShouldContain("""Get("api/weatherForecasts")""");
    generatedCode.ShouldNotContain("weather.get");
    generatedCode.ShouldNotContain("OperationName");
    return Task.CompletedTask;
  }
}
