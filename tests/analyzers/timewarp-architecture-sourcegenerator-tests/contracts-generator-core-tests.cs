#region Purpose
// Verifies the contracts generator emits public marker attributes in TimeWarp.Foundation.Features,
// discovers them with ForAttributeWithMetadataName, and still generates route
// members with the correct type mapping plus the two interface implementations.
// Bare `{Name}` tokens keep the full identifier (colon is required before a constraint).
// The partial-class predicate, equatable Target, and one hint per type: AllowMultiple
// same-kind attributes keep the first successful Part only so the merged file compiles.
#endregion

namespace TimeWarp.Architecture.SourceGenerator.Tests;

using static TimeWarp.Architecture.SourceGenerator.Tests.ContractsGeneratorTestFixture;

internal class ContractsGenerator_Core_Tests
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ContractsGenerator_Core_Tests>();

  public static Task Should_Emit_Public_Marker_Attributes_In_Foundation_Namespace()
  {
    string generated = RunAndConcat("TimeWarp.Architecture");

    generated.ShouldContain("namespace TimeWarp.Foundation.Features;");
    generated.ShouldContain("public sealed class ApiRouteAttribute : System.Attribute");
    generated.ShouldContain("public ApiRouteAttribute(string RouteTemplate, global::TimeWarp.Foundation.Features.HttpVerb HttpVerb)");
    generated.ShouldNotContain("AuthApiRequestAttribute");
    generated.ShouldNotContain("OpenDataQueryParametersAttribute");
    generated.ShouldNotContain("internal sealed class ApiRouteAttribute");
    generated.ShouldNotContain("namespace TimeWarp.Architecture");
    return Task.CompletedTask;
  }

  public static Task Should_Ignore_Consumer_RootNamespace_For_Attribute_Emit()
  {
    string generated = RunAndConcat("SmokeDefault");

    generated.ShouldContain("namespace TimeWarp.Foundation.Features;");
    generated.ShouldContain("public sealed class ApiRouteAttribute : System.Attribute");
    generated.ShouldNotContain("namespace SmokeDefault");
    generated.ShouldContain("""public const string RouteTemplate = "api/Roles/{RoleId:min(1)}";""");
    return Task.CompletedTask;
  }

  public static Task Should_Generate_Route_Members_With_Type_Mapping()
  {
    string generated = RunAndConcat("TimeWarp.Architecture");

    generated.ShouldContain("""public const string RouteTemplate = "api/Roles/{RoleId:min(1)}";""");
    generated.ShouldContain("GetHttpVerb() => global::TimeWarp.Foundation.Features.HttpVerb.Get;");
    generated.ShouldContain("""public string GetRoute(int RoleId) => global::System.FormattableString.Invariant($"api/Roles/{RoleId}");""");
    generated.ShouldContain("public string GetRoute() => GetRoute(RoleId);");
    generated.ShouldNotContain("""public string GetRoute() => global::System.FormattableString.Invariant($"api/Roles/{RoleId}");""");
    generated.ShouldContain("public int RoleId { get; set; }");
    return Task.CompletedTask;
  }

  public static Task Should_Not_Emit_Caller_Or_Paging_Members()
  {
    string generated = RunAndConcat("TimeWarp.Architecture");

    generated.ShouldNotContain("IAuthApiRequest");
    generated.ShouldNotContain("UserId");
    generated.ShouldNotContain("GetAuthQueryParameters");
    generated.ShouldNotContain("IOpenDataQueryParameters");
    generated.ShouldNotContain("Top");
    generated.ShouldNotContain("ReturnTotalCount");
    return Task.CompletedTask;
  }

  public static Task Should_Discover_Fully_Qualified_Attribute_Application()
  {
    const string source = """
      namespace Test.Features.Ccc;

      public static partial class GetItem
      {
          [TimeWarp.Foundation.Features.ApiRoute("api/items/{ItemId:guid}", TimeWarp.Foundation.Features.HttpVerb.Get)]
          public sealed partial class Query { }
      }
      """;

    string generated = Run(source);

    generated.ShouldContain("public global::System.Guid ItemId { get; set; }");
    generated.ShouldContain("""public const string RouteTemplate = "api/items/{ItemId:guid}";""");
    return Task.CompletedTask;
  }

  public static Task Should_Ignore_Same_Simple_Name_In_Another_Namespace()
  {
    const string source = """
      namespace Other.Lib
      {
          internal sealed class ApiRouteAttribute : System.Attribute
          {
              public ApiRouteAttribute(string route, int verb) { }
          }
      }

      namespace Test.Features.Ccc
      {
          [Other.Lib.ApiRoute("api/collided/{ItemId}", 1)]
          public sealed partial class Query { }
      }
      """;

    string generated = Run(source);

    generated.ShouldNotContain("public string ItemId { get; set; }");
    generated.ShouldNotContain("GetRoute");
    generated.ShouldContain("public sealed class ApiRouteAttribute : System.Attribute");
    return Task.CompletedTask;
  }

  public static Task Should_Keep_Bare_Param_Names_That_End_With_Type_Like_Letters()
  {
    string[] paramNames = ["LocationId", "Date", "ClientId", "StaffId", "UserId"];
    foreach (string paramName in paramNames)
    {
      string generated = Run(RouteContract($"api/items/{{{paramName}}}"));

      generated.ShouldContain($"public string {paramName} {{ get; set; }}");
      generated.ShouldContain($"public string GetRoute(string {paramName})");
      generated.ShouldContain($"public const string RouteTemplate = \"api/items/{{{paramName}}}\";");
      generated.ShouldNotContain("public e Dat");
      generated.ShouldNotContain("public d LocationI");
    }

    return Task.CompletedTask;
  }

  public static Task Should_Keep_Explicit_Constraints_On_Type_Like_Names()
  {
    string generated = Run(RouteContract("api/ccc/locations/{LocationId:guid}/exports/{Date:datetime}/clients/{ClientId:string}"));

    generated.ShouldContain("public global::System.Guid LocationId { get; set; }");
    generated.ShouldContain("public global::System.DateTime Date { get; set; }");
    generated.ShouldContain("public string ClientId { get; set; }");
    generated.ShouldContain("public string GetRoute(global::System.Guid LocationId, global::System.DateTime Date, string ClientId)");
    generated.ShouldContain("public string GetRoute() => GetRoute(LocationId, Date, ClientId);");
    generated.ShouldContain("""public const string RouteTemplate = "api/ccc/locations/{LocationId:guid}/exports/{Date:datetime}/clients/{ClientId}";""");
    generated.ShouldContain("""public string GetRoute(global::System.Guid LocationId, global::System.DateTime Date, string ClientId) => global::System.FormattableString.Invariant($"api/ccc/locations/{LocationId}/exports/{Date:yyyy-MM-dd}/clients/{ClientId}");""");
    return Task.CompletedTask;
  }

  public static Task Should_Parse_Mixed_Bare_And_Constrained_Params()
  {
    string generated = Run(RouteContract("api/ccc/locations/{LocationId}/exports/{Date}/validate/{ClientId:guid}/{StaffId}/{UserId:string}"));

    generated.ShouldContain("public string LocationId { get; set; }");
    generated.ShouldContain("public string Date { get; set; }");
    generated.ShouldContain("public global::System.Guid ClientId { get; set; }");
    generated.ShouldContain("public string StaffId { get; set; }");
    generated.ShouldContain("public string UserId { get; set; }");
    generated.ShouldContain("public string GetRoute(string LocationId, string Date, global::System.Guid ClientId, string StaffId, string UserId)");
    generated.ShouldContain("public string GetRoute() => GetRoute(LocationId, Date, ClientId, StaffId, UserId);");
    generated.ShouldContain("""public const string RouteTemplate = "api/ccc/locations/{LocationId}/exports/{Date}/validate/{ClientId:guid}/{StaffId}/{UserId}";""");
    generated.ShouldNotContain("public d LocationI");
    generated.ShouldNotContain("public e Dat");
    return Task.CompletedTask;
  }

  public static Task Should_Emit_One_Hint_Per_Type()
  {
    GeneratorDriverRunResult generatorDriverRunResult = RunResult(Source);
    ImmutableArray<string> hintNames = HintNames(generatorDriverRunResult);

    hintNames.Length.ShouldBe(2);
    hintNames.ShouldContain("Test.Features.Admin.Roles.GetRole.Query.g.cs");
    hintNames.ShouldContain("Test.Features.Admin.Roles.GetRoles.Query.g.cs");
    hintNames.Any(static name => name.Contains(".ApiRoute.", StringComparison.Ordinal)).ShouldBeFalse();

    string getRoles = generatorDriverRunResult.Results
      .SelectMany(static generatorRunResult => generatorRunResult.GeneratedSources)
      .Single(static generatedSourceResult => generatedSourceResult.HintName == "Test.Features.Admin.Roles.GetRoles.Query.g.cs")
      .SourceText.ToString();
    getRoles.ShouldContain("""public const string RouteTemplate = "api/Roles";""");
    return Task.CompletedTask;
  }

  public static Task Should_Emit_One_Hint_When_AllowMultiple_ApiRoute()
  {
    const string source = """
      using TimeWarp.Foundation.Features;

      namespace Test.Features.Ccc;

      public static partial class Dual
      {
          [ApiRoute("api/a/{Id}", HttpVerb.Get)]
          [ApiRoute("api/b/{Id}", HttpVerb.Post)]
          public sealed partial class Command { }
      }
      """;

    GeneratorDriverRunResult generatorDriverRunResult = RunResult(source);
    HintNames(generatorDriverRunResult).ShouldBe(["Test.Features.Ccc.Dual.Command.g.cs"]);

    string text = generatorDriverRunResult.Results
      .SelectMany(static generatorRunResult => generatorRunResult.GeneratedSources)
      .Single(static generatedSourceResult => generatedSourceResult.HintName == "Test.Features.Ccc.Dual.Command.g.cs")
      .SourceText.ToString();
    text.ShouldContain("""public const string RouteTemplate = "api/a/{Id}";""");
    text.ShouldContain("GetHttpVerb() => global::TimeWarp.Foundation.Features.HttpVerb.Get;");
    text.ShouldNotContain("api/b/{Id}");
    text.ShouldNotContain("HttpVerb.Post");
    AssertGeneratedCompilesWithoutErrors(source);
    return Task.CompletedTask;
  }

  public static Task Should_Skip_Non_Partial_Class()
  {
    const string source = """
      using TimeWarp.Foundation.Features;

      namespace Test.Features.Ccc;

      public static class GetItem
      {
          [ApiRoute("api/items/{ItemId}", HttpVerb.Get)]
          public sealed class Query { }
      }
      """;

    string generated = Run(source);
    generated.ShouldNotContain("GetRoute");
    generated.ShouldNotContain("public string ItemId");
    generated.ShouldContain("public sealed class ApiRouteAttribute");
    return Task.CompletedTask;
  }

  public static Task Should_Skip_Records_And_Structs()
  {
    string[] sources =
    [
      """
      using TimeWarp.Foundation.Features;

      namespace Test.Features.Ccc;

      [ApiRoute("api/items/{ItemId}", HttpVerb.Get)]
      public sealed partial record Query;
      """,
      """
      using TimeWarp.Foundation.Features;

      namespace Test.Features.Ccc;

      [ApiRoute("api/items/{ItemId}", HttpVerb.Get)]
      public partial struct Query { }
      """
    ];

    foreach (string source in sources)
    {
      string generated = Run(source);
      generated.ShouldNotContain("GetRoute");
      generated.ShouldNotContain("public string ItemId");
    }

    return Task.CompletedTask;
  }

  public static Task Should_Not_Modify_Output_When_Unrelated_Attributed_Class_Is_Added()
  {
    CSharpCompilation csharpCompilation = CreateCompilation(Source);
    GeneratorDriver generatorDriver = CreateDriver(trackSteps: true);
    generatorDriver = generatorDriver.RunGenerators(csharpCompilation);

    csharpCompilation = csharpCompilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText("""
      namespace Unrelated;

      [System.Obsolete]
      public sealed class Other { }
      """));
    generatorDriver = generatorDriver.RunGenerators(csharpCompilation);

    OutputReasons(generatorDriver.GetRunResult()).ShouldNotContain(IncrementalStepRunReason.Modified);
    HintNames(generatorDriver.GetRunResult()).Length.ShouldBe(2);
    return Task.CompletedTask;
  }

  public static Task Should_Not_Modify_Output_When_Only_Trivia_Changes_On_An_Attributed_Class()
  {
    CSharpCompilation csharpCompilation = CreateCompilation(Source);
    GeneratorDriver generatorDriver = CreateDriver(trackSteps: true);
    generatorDriver = generatorDriver.RunGenerators(csharpCompilation);

    SyntaxTree sourceSyntaxTree = csharpCompilation.SyntaxTrees.Single(static syntaxTree => syntaxTree.ToString().Contains("GetRole", StringComparison.Ordinal));
    string trivia = sourceSyntaxTree.ToString().Replace(
      "public sealed partial class Query { }",
      "public sealed partial class Query { /* trivia */ }",
      StringComparison.Ordinal);
    csharpCompilation = csharpCompilation.ReplaceSyntaxTree(sourceSyntaxTree, CSharpSyntaxTree.ParseText(trivia));
    generatorDriver = generatorDriver.RunGenerators(csharpCompilation);

    OutputReasons(generatorDriver.GetRunResult()).ShouldNotContain(IncrementalStepRunReason.Modified);
    return Task.CompletedTask;
  }
}
