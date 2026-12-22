#region Purpose
// Tests for TWA0015/TWA0016 feature filename grammar and path-normalization scoping.
#endregion

#region Design
// Given_Layer_Project_Features_Path_IsSilent: Must not flag files still under a layer project's own features/ folder, and must not be fooled by a bare "web-server/" substring in an unrelated path.
// Should_Keep_Grammar_Registry_In_Sync: Family list must stay in sync with FeatureFilenameGrammarGenerator.Families (tools/dev-cli/services/feature-filename-grammar-generator.cs, run by `dev regenerate-generated`). yarp is a single-project family (no concern trees) and is intentionally excluded (127 precedent).
// Json_Cs_And_Props_Have_No_Drift: Registered-unrouted layers get a layer item with NO Project metadata, and — the whole point — NO Compile ItemGroup at all (they must not claim a layer project's build).
// Json_Cs_And_Props_Have_No_Drift: Membership targets must not re-hand-list layer globs; they consume the generated props and define both tree roots + membership scan both.
// Given_Platform_Handler_Server_IsSilent: TWA0015 and TWA0016 are features-tree-only. A platform
// handler-server file would false-positive, reading handler as application, on an ASP.NET
// AuthenticationHandler. The membership guard still requires a layer suffix on platform/.
// Json_Cs_And_Props_Have_No_Drift: a function registers only against a routed layer. A function
// pointed at an unrouted layer would name an archetype whose layer compiles nowhere.
// Json_Cs_And_Props_Have_No_Drift: a shared layer (task 584, "sharedLayers") is in the analyzer's
// Layers set, gets a layer item with Projects metadata and its globs inside each target layer's
// Compile group, and never gets a {family}-{shared} project condition of its own.
#endregion

namespace FeatureFilenameGrammarAnalyzer_;

internal class Should_Enforce_Feature_Filename_Grammar
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Should_Enforce_Feature_Filename_Grammar>();

  private const string MinimalSource =
    """
    #region Purpose
    // Test fixture for filename-grammar analyzer path tests.
    #endregion

    namespace Test;

    public static class Marker;
    """;

  private static CSharpAnalyzerTest<FeatureFilenameGrammarAnalyzer, RoslynTestVerifier> Test(
    string filePath,
    string source = MinimalSource) =>
    new()
    {
      TestState =
      {
        Sources =
        {
          (filePath, source)
        }
      }
    };

  private static DiagnosticResult Twa0015(string path, string fileName, string function, string requiredLayer) =>
    new DiagnosticResult(id: FeatureFilenameGrammarAnalyzer.PairingMismatchId, DiagnosticSeverity.Warning)
      .WithSpan(path, 5, 1, 5, 10)
      .WithArguments
      (
        fileName,
        function,
        requiredLayer,
        "-endpoint- ⇒ -server, -handler- ⇒ -application"
      );

  private static DiagnosticResult Twa0016(string path, string fileName, string function) =>
    new DiagnosticResult(id: FeatureFilenameGrammarAnalyzer.UnregisteredFunctionId, DiagnosticSeverity.Warning)
      .WithSpan(path, 5, 1, 5, 10)
      .WithArguments
      (
        fileName,
        function,
        "-endpoint-, -handler-"
      );

  public static async Task Given_Handler_On_Application_IsClean()
  {
    await Test("../features/hello/hello-handler-application.cs").RunAsync();
  }

  public static async Task Given_Handler_On_Contracts_Flags_TWA0015_ProjectRelativePath()
  {
    const string path = "../features/hello/hello-handler-contracts.cs";
    CSharpAnalyzerTest<FeatureFilenameGrammarAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(path);
    csharpAnalyzerTest.ExpectedDiagnostics.Add(Twa0015(path, "hello-handler-contracts.cs", "handler", "application"));
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Handler_On_Contracts_Flags_TWA0015_CollapsedTraversalPath()
  {
    const string path = "web-server/../features/hello/hello-handler-contracts.cs";
    CSharpAnalyzerTest<FeatureFilenameGrammarAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(path);
    csharpAnalyzerTest.ExpectedDiagnostics.Add(Twa0015(path, "hello-handler-contracts.cs", "handler", "application"));
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Endpoint_On_Server_IsClean()
  {
    await Test("../features/hello/hello-endpoint-server.cs").RunAsync();
  }

  public static async Task Given_Endpoint_On_Application_Flags_TWA0015()
  {
    const string path = "../features/hello/hello-endpoint-application.cs";
    CSharpAnalyzerTest<FeatureFilenameGrammarAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(path);
    csharpAnalyzerTest.ExpectedDiagnostics.Add
    (
      Twa0015(path, "hello-endpoint-application.cs", "endpoint", "server")
    );
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Contracts_Escape_Form_IsClean()
  {
    await Test("../features/hello/hello-contracts.cs").RunAsync();
  }

  public static async Task Given_MultiHyphen_Escape_Hatch_IsClean()
  {
    await Test("../features/admin/roles/role-store-application.cs").RunAsync();
    await Test("../features/identity/web-authn-payload-decoder-application.cs").RunAsync();
  }

  public static async Task Given_Wrong_Case_Function_Flags_TWA0016()
  {
    const string path = "../features/hello/hello-Handler-application.cs";
    CSharpAnalyzerTest<FeatureFilenameGrammarAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(path);
    csharpAnalyzerTest.ExpectedDiagnostics.Add(Twa0016(path, "hello-Handler-application.cs", "Handler"));
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Layer_Project_Features_Path_IsSilent()
  {
    await Test("web-application/features/hello/hello-handler.cs").RunAsync();
    await Test("/repo/source/container-apps/web/projects/web-server/features/hello/some-helper.cs")
      .RunAsync();
  }

  public static async Task Given_Api_Family_Layer_Project_Features_Path_IsSilent()
  {
    await Test("api-application/features/weather-forecast/weather-forecast-handler.cs").RunAsync();
    await Test("/repo/source/container-apps/api/projects/api-server/features/weather-forecast/some-helper.cs")
      .RunAsync();
  }

  public static async Task Given_Spa_Features_Paths_AreSilent_Even_With_Grammar_Names()
  {
    await Test("features/counter/counter-handler-application.cs").RunAsync();
    await Test("/repo/source/container-apps/web/projects/web-spa/features/counter/counter-handler-application.cs")
      .RunAsync();
  }

  public static async Task Given_Platform_Handler_Server_IsSilent()
  {
    await Test("../platform/identity-host/agent-token-authentication-handler-server.cs").RunAsync();
    await Test("/repo/source/container-apps/web/platform/authorization/permission-requirement-authorization-server.cs")
      .RunAsync();
    await Test("/repo/source/container-apps/api/platform/identity-host/agent-token-authentication-handler-server.cs")
      .RunAsync();
  }

  public static async Task Given_Outside_Features_Tree_IsSilent()
  {
    await Test("services/cookie-browser-session-service.cs").RunAsync();
    await Test("web-server/program.cs").RunAsync();
  }

  public static async Task Given_Absolute_Cohesive_Path_Flags_TWA0015()
  {
    const string path =
      "/home/dev/source/container-apps/web/features/hello/hello-handler-contracts.cs";
    CSharpAnalyzerTest<FeatureFilenameGrammarAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(path);
    csharpAnalyzerTest.ExpectedDiagnostics.Add(Twa0015(path, "hello-handler-contracts.cs", "handler", "application"));
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Absolute_Api_Family_Cohesive_Path_Flags_TWA0015()
  {
    const string path =
      "/home/dev/source/container-apps/api/features/weather-forecast/weather-forecast-handler-contracts.cs";
    CSharpAnalyzerTest<FeatureFilenameGrammarAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(path);
    csharpAnalyzerTest.ExpectedDiagnostics.Add
    (
      Twa0015(path, "weather-forecast-handler-contracts.cs", "handler", "application")
    );
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Api_Family_Relative_Cohesive_Path_IsClean()
  {
    await Test("../features/weather-forecast/get-weather-forecasts/get-weather-forecasts-contracts.cs")
      .RunAsync();
  }

  public static async Task Given_Tests_Escape_Form_IsClean()
  {
    await Test("../features/hello/hello-tests.cs").RunAsync();
    await Test("../features/admin/roles/create-role/create-role-tests.cs").RunAsync();
  }

  public static async Task Given_Model_Escape_Form_IsClean()
  {
    await Test("../features/admin/roles/roles-model.cs").RunAsync();
    await Test("/repo/source/container-apps/web/features/widgets/widgets-model.cs").RunAsync();
  }

  public static async Task Given_Handler_On_Model_Flags_TWA0015()
  {
    const string path = "../features/widgets/widgets-handler-model.cs";
    CSharpAnalyzerTest<FeatureFilenameGrammarAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(path);
    csharpAnalyzerTest.ExpectedDiagnostics.Add(Twa0015(path, "widgets-handler-model.cs", "handler", "application"));
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Handler_On_Tests_Flags_TWA0015()
  {
    const string path = "../features/hello/hello-handler-tests.cs";
    CSharpAnalyzerTest<FeatureFilenameGrammarAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(path);
    csharpAnalyzerTest.ExpectedDiagnostics.Add(Twa0015(path, "hello-handler-tests.cs", "handler", "application"));
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Endpoint_On_Tests_Flags_TWA0015()
  {
    const string path = "../features/hello/hello-endpoint-tests.cs";
    CSharpAnalyzerTest<FeatureFilenameGrammarAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(path);
    csharpAnalyzerTest.ExpectedDiagnostics.Add(Twa0015(path, "hello-endpoint-tests.cs", "endpoint", "server"));
    await csharpAnalyzerTest.RunAsync();
  }
}

internal class Should_Keep_Grammar_Registry_In_Sync
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Should_Keep_Grammar_Registry_In_Sync>();

  private static readonly (string Prefix, string Family)[] Families =
  [
    ("Web", "web"),
    ("Api", "api"),
    ("Grpc", "grpc"),
  ];

  public static Task Json_Cs_And_Props_Have_No_Drift()
  {
    string repoRoot = FindRepoRoot();
    string jsonPath = Path.Combine
    (
      repoRoot,
      "source/analyzers/timewarp-architecture-convention-analyzers/feature-filename-grammar.json"
    );
    string csPath = Path.Combine
    (
      repoRoot,
      "source/analyzers/timewarp-architecture-convention-analyzers/feature-filename-grammar.g.cs"
    );

    File.Exists(jsonPath).ShouldBeTrue($"Missing {jsonPath}");
    File.Exists(csPath).ShouldBeTrue($"Missing {csPath}");

    using System.Text.Json.JsonDocument jsonDocument =
      System.Text.Json.JsonDocument.Parse(File.ReadAllText(jsonPath));
    System.Text.Json.JsonElement root = jsonDocument.RootElement;

    string[] layers = root.GetProperty("layers").EnumerateArray()
      .Select(static e => e.GetString()!)
      .ToArray();
    string[] unroutedLayers = root.TryGetProperty("unroutedLayers", out System.Text.Json.JsonElement unroutedElement)
      ? unroutedElement.EnumerateArray().Select(static e => e.GetString()!).ToArray()
      : [];
    Dictionary<string, string[]> sharedLayers = root.TryGetProperty("sharedLayers", out System.Text.Json.JsonElement sharedElement)
      ? sharedElement.EnumerateObject().ToDictionary
        (
          static jsonProperty => jsonProperty.Name,
          static jsonProperty => jsonProperty.Value.EnumerateArray().Select(static e => e.GetString()!).ToArray()
        )
      : [];
    Dictionary<string, string> functions = root.GetProperty("functions").EnumerateObject()
      .ToDictionary(static jsonProperty => jsonProperty.Name, static jsonProperty => jsonProperty.Value.GetString()!);

    FeatureFilenameGrammar.Layers.Order()
      .ShouldBe(layers.Concat(unroutedLayers).Concat(sharedLayers.Keys).Distinct().Order());
    FeatureFilenameGrammar.FunctionToLayer.Count.ShouldBe(functions.Count);
    foreach (KeyValuePair<string, string> keyValuePair in functions)
    {
      FeatureFilenameGrammar.FunctionToLayer.ContainsKey(keyValuePair.Key).ShouldBeTrue();
      FeatureFilenameGrammar.FunctionToLayer[keyValuePair.Key].ShouldBe(keyValuePair.Value);

      unroutedLayers.ShouldNotContain(keyValuePair.Value);
      sharedLayers.Keys.ShouldNotContain(keyValuePair.Value);
    }

    FeatureFilenameGrammar.Families.OrderBy(static f => f, StringComparer.Ordinal)
      .ShouldBe(Families.Select(static f => f.Family).OrderBy(static f => f, StringComparer.Ordinal));

    foreach ((string prefix, string family) in Families)
    {
      string propsPath = Path.Combine
      (
        repoRoot,
        $"source/container-apps/{family}/msbuild/feature-filename-grammar.g.props"
      );
      File.Exists(propsPath).ShouldBeTrue($"Missing {propsPath}");

      string props = File.ReadAllText(propsPath);
      foreach (string layer in layers)
      {
        props.ShouldContain($"FeatureFilenameGrammarLayer Include=\"{layer}\" Project=\"{family}-{layer}\"");
        props.ShouldContain($"$({prefix}FeatureTreeRoot)/**/*-{layer}.cs");
        props.ShouldContain($"$({prefix}PlatformTreeRoot)/**/*-{layer}.cs");
        props.ShouldContain($"'$(MSBuildProjectName)' == '{family}-{layer}'");
      }

      foreach (string layer in unroutedLayers)
      {
        props.ShouldContain($"FeatureFilenameGrammarLayer Include=\"{layer}\" />");
        props.ShouldNotContain($"FeatureFilenameGrammarLayer Include=\"{layer}\" Project=");
        props.ShouldNotContain($"$({prefix}FeatureTreeRoot)/**/*-{layer}.cs");
        props.ShouldNotContain($"$({prefix}PlatformTreeRoot)/**/*-{layer}.cs");
        props.ShouldNotContain($"'$(MSBuildProjectName)' == '{family}-{layer}'");
      }

      foreach ((string sharedLayer, string[] targets) in sharedLayers)
      {
        string projects = string.Join(";", targets.Select(target => $"{family}-{target}"));
        props.ShouldContain($"FeatureFilenameGrammarLayer Include=\"{sharedLayer}\" Projects=\"{projects}\" />");
        props.ShouldNotContain($"'$(MSBuildProjectName)' == '{family}-{sharedLayer}'");
        System.Text.RegularExpressions.Regex.Count(props, System.Text.RegularExpressions.Regex.Escape($"$({prefix}FeatureTreeRoot)/**/*-{sharedLayer}.cs"))
          .ShouldBe(targets.Length);
      }

      props.ShouldContain("FeatureFilenameLayerSuffixRegex");
      props.ShouldContain($"{prefix}PlatformTreeRoot");
      props.ShouldContain("Link=\"platform\\%(RecursiveDir)%(Filename)%(Extension)\"");

      foreach (KeyValuePair<string, string> pairKeyValuePair in functions)
      {
        props.ShouldContain
        (
          $"FeatureFilenameGrammarFunction Include=\"{pairKeyValuePair.Key}\" Layer=\"{pairKeyValuePair.Value}\""
        );
      }

      string membershipPath = Path.Combine
      (
        repoRoot,
        $"source/container-apps/{family}/msbuild/feature-membership.targets"
      );
      File.Exists(membershipPath).ShouldBeTrue($"Missing {membershipPath}");
      string membership = File.ReadAllText(membershipPath);
      membership.ShouldContain("feature-filename-grammar.g.props");
      membership.ShouldContain("FeatureFilenameLayerSuffixRegex");
      membership.ShouldContain($"{prefix}FeatureTreeRoot");
      membership.ShouldContain($"{prefix}PlatformTreeRoot");
      membership.ShouldContain($"$({prefix}PlatformTreeRoot)/**/*.cs");
      membership.ShouldNotContain("**/*-contracts.cs");
    }

    return Task.CompletedTask;
  }

  private static string FindRepoRoot()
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
}
