#region Purpose
// Pins the analyzer exception inventory: an unclassified suppression fails, a matching record passes, and a stale or taskless record fails.
#endregion

#region Design
// Evaluate is pure, so the cases pass text files. templateRepository false is a generated app:
// a task id is checked for shape only, a glob owner is not stale, and a baseline file that was not
// scanned is not an obligation. RepoTree_Should_HaveNoProblems reads this checkout, including the
// suppression baseline, and expects the shipped inventory to cover every scanned directive.
// This file is a project test, not a standalone runfile.
#endregion

namespace AnalyzerExceptionInventory_;

internal class Evaluate_Given_
{
  private const string Inventory = AnalyzerExceptionInventory.InventoryRelativePath;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Evaluate_Given_>();

  public static Task UnclassifiedNoWarn_Should_Fail()
  {
    AnalyzerExceptionInventory.Review review = Evaluate(
      ["657"],
      ("Directory.Build.props", "<NoWarn>$(NoWarn);CA9999</NoWarn>"));

    Codes(review).ShouldContain("unclassified");
    return Task.CompletedTask;
  }

  public static Task MatchingRecord_Should_Pass()
  {
    AnalyzerExceptionInventory.Review review = Evaluate(
      ["657"],
      ("Directory.Build.props", """
        <!-- analyzer-exception: CA1014 | deliberate-policy | root | Directory.Build.props | - | - | CLS compliance is not required. -->
        <NoWarn>$(NoWarn);CA1014</NoWarn>
        """));

    review.Problems.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task TemporaryWithoutTask_Should_Fail()
  {
    AnalyzerExceptionInventory.Review review = Evaluate(
      ["657"],
      ("Directory.Build.props", """
        <!-- analyzer-exception: CA1716 | cleanup-debt | root | Directory.Build.props | - | build after removing it from the root list | Reserved keyword names. -->
        <NoWarn>$(NoWarn);CA1716</NoWarn>
        """));

    Codes(review).ShouldContain("task");
    return Task.CompletedTask;
  }

  public static Task DeliberateWithTask_Should_Fail()
  {
    AnalyzerExceptionInventory.Review review = Evaluate(
      ["657"],
      ("Directory.Build.props", """
        <!-- analyzer-exception: CA1014 | deliberate-policy | root | Directory.Build.props | 657 | - | CLS compliance is not required. -->
        <NoWarn>$(NoWarn);CA1014</NoWarn>
        """));

    Codes(review).ShouldContain("deliberate");
    return Task.CompletedTask;
  }

  public static Task Glob_Should_CoverRunfileNoWarn()
  {
    AnalyzerExceptionInventory.Review review = Evaluate(
      ["657"],
      ("source/container-apps/web/features/hello/hello-tests.cs", "#:property NoWarn=$(NoWarn);CA1707"),
      (Inventory, "analyzer-exception: CA1707 | deliberate-policy | runfile | **/*-tests.cs | - | - | Jaribu runfile names use underscores."));

    review.Problems.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task StaleRecord_Should_FailWhenFileOmitsTheId()
  {
    AnalyzerExceptionInventory.Review review = Evaluate(
      ["657"],
      ("source/container-apps/web/a.cs", "class A;"),
      (Inventory, "analyzer-exception: CA1862 | deliberate-policy | one file | source/container-apps/web/a.cs | - | - | The suppression is gone."));

    Codes(review).ShouldContain("stale");
    return Task.CompletedTask;
  }

  public static Task AbsentOwner_Should_NotBeStale()
  {
    AnalyzerExceptionInventory.Review review = Evaluate(
      ["657"],
      (Inventory, "analyzer-exception: CA1862 | deliberate-policy | missing | source/container-apps/web/missing.cs | - | - | No scanned file matches this owner."));

    review.Problems.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task BaselineId_Should_FailWithoutARecord()
  {
    Dictionary<string, IReadOnlyDictionary<string, int>> baseline = new(StringComparer.Ordinal)
    {
      ["source/container-apps/web/a.cs"] = new Dictionary<string, int> { ["BL0013"] = 1 },
    };
    AnalyzerExceptionInventory.Review review = AnalyzerExceptionInventory.Evaluate(
      [new AnalyzerExceptionInventory.TextFile("source/container-apps/web/a.cs", "class A;")],
      baseline,
      new HashSet<string>(StringComparer.Ordinal));

    Codes(review).ShouldContain("unclassified");
    return Task.CompletedTask;
  }

  public static Task MultilineSuppressMessage_Should_BeSeen()
  {
    const string source = "class A\n{\n  [System.Diagnostics.CodeAnalysis.SuppressMessage(\n    \"Design\",\n    \"CA1056:URI-like properties should not be strings\")]\n  public string Url { get; set; }\n}\n";
    AnalyzerExceptionInventory.Review uncoveredReview = Evaluate(["657"], ("source/container-apps/web/a.cs", source));
    Codes(uncoveredReview).ShouldContain("unclassified");

    AnalyzerExceptionInventory.Review coveredReview = Evaluate(
      ["657"],
      ("source/container-apps/web/a.cs", source),
      (Inventory, "analyzer-exception: CA1056 | deliberate-policy | one file | source/container-apps/** | - | - | Framework APIs take strings."));
    coveredReview.Problems.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task QuotedPrefix_Should_NotBeARecord()
  {
    AnalyzerExceptionInventory.Review review = Evaluate(
      ["657"],
      ("source/container-apps/web/a.cs", "const string Prefix = \"analyzer-exception:\";"));

    review.Problems.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task XmlComment_Should_NotInventADirective()
  {
    AnalyzerExceptionInventory.Review review = Evaluate(
      ["657"],
      ("Directory.Build.props", "<!-- <NoWarn>$(NoWarn);CA9999</NoWarn> and #pragma warning disable CA9998 -->"));

    review.Problems.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task AppKanban_Should_AcceptATemplateTaskId()
  {
    AnalyzerExceptionInventory.Review review = Evaluate(
      false,
      ["001"],
      ("Directory.Build.props", """
        <!-- analyzer-exception: CA1716 | cleanup-debt | root | Directory.Build.props | 657 | build after removing CA1716 from the root list | Reserved keyword names. -->
        <NoWarn>$(NoWarn);CA1716</NoWarn>
        """));

    review.Problems.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task TemplateKanban_Should_RejectAnUnknownTaskId()
  {
    AnalyzerExceptionInventory.Review review = Evaluate(
      true,
      ["001"],
      ("Directory.Build.props", """
        <!-- analyzer-exception: CA1716 | cleanup-debt | root | Directory.Build.props | 657 | build after removing CA1716 from the root list | Reserved keyword names. -->
        <NoWarn>$(NoWarn);CA1716</NoWarn>
        """));

    Codes(review).ShouldContain("task");
    return Task.CompletedTask;
  }

  public static Task GlobOwner_Should_NotBeStaleOutsideTheTemplateRepository()
  {
    AnalyzerExceptionInventory.Review templateReview = Evaluate(
      true,
      ["657"],
      ("tests/other-tests.cs", "class T;"),
      (Inventory, "analyzer-exception: CA2100 | deliberate-policy | tests | tests/** | - | - | The SQL name is a Guid minted in the test."));
    Codes(templateReview).ShouldContain("stale");

    AnalyzerExceptionInventory.Review appReview = Evaluate(
      false,
      ["001"],
      ("tests/other-tests.cs", "class T;"),
      (Inventory, "analyzer-exception: CA2100 | deliberate-policy | tests | tests/** | - | - | The SQL name is a Guid minted in the test."));
    appReview.Problems.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task ExactOwner_Should_StayStaleInAGeneratedApp()
  {
    AnalyzerExceptionInventory.Review review = Evaluate(
      false,
      ["001"],
      ("source/container-apps/web/a.cs", "class A;"),
      (Inventory, "analyzer-exception: CA1862 | deliberate-policy | one file | source/container-apps/web/a.cs | - | - | The suppression is gone."));

    Codes(review).ShouldContain("stale");
    return Task.CompletedTask;
  }

  public static Task BaselineAbsentFile_Should_NotBeAnObligation()
  {
    Dictionary<string, IReadOnlyDictionary<string, int>> baseline = new(StringComparer.Ordinal)
    {
      ["source/container-apps/web/projects/web-server/web-server.csproj"] = new Dictionary<string, int> { ["CA1515"] = 1 },
    };
    AnalyzerExceptionInventory.Review review = AnalyzerExceptionInventory.Evaluate(
      [new AnalyzerExceptionInventory.TextFile("source/container-apps/api/a.cs", "class A;")],
      baseline,
      new HashSet<string>(["001"], StringComparer.Ordinal),
      templateRepository: false);

    review.Problems.ShouldBeEmpty();
    review.OutsideBaselineCount.ShouldBe(1);
    return Task.CompletedTask;
  }

  public static Task PropsGlob_Should_NotHideALaterNoWarn()
  {
    AnalyzerExceptionInventory.Review review = Evaluate(
      ["657"],
      ("feature.targets", """
        <Compile Include="$(Root)/**/*.cs" />
        <NoWarn>$(NoWarn);CA9999</NoWarn>
        """));

    Codes(review).ShouldContain("unclassified");
    return Task.CompletedTask;
  }

  public static Task EditorConfigSectionGlob_Should_NotHideALaterSeverity()
  {
    AnalyzerExceptionInventory.Review review = Evaluate(
      ["657"],
      (".editorconfig", """
        [source/migrations/**.cs]
        dotnet_diagnostic.CA9999.severity = none
        """));

    Codes(review).ShouldContain("unclassified");
    return Task.CompletedTask;
  }

  public static Task StringGlob_Should_NotHideALaterPragma()
  {
    const string source = "const string Glob = \"**/*.cs\";\n#pragma warning disable CA9999\nclass A;\n";
    AnalyzerExceptionInventory.Review review = Evaluate(
      ["657"],
      ("source/container-apps/web/a.cs", source));

    Codes(review).ShouldContain("unclassified");
    return Task.CompletedTask;
  }

  public static Task BlockComment_Should_HideAPragma()
  {
    AnalyzerExceptionInventory.Review review = Evaluate(
      ["657"],
      ("source/container-apps/web/a.cs", "/* #pragma warning disable CA9999 */ class A;"));

    review.Problems.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task EmptyTaskSet_Should_SkipTheFolderCheck()
  {
    AnalyzerExceptionInventory.Review review = Evaluate(
      [],
      ("Directory.Build.props", """
        <!-- analyzer-exception: CA1716 | cleanup-debt | root | Directory.Build.props | 999 | build after removing CA1716 from the root list | Reserved keyword names. -->
        <NoWarn>$(NoWarn);CA1716</NoWarn>
        """));

    review.Problems.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task ExcludedLibraries_Should_StayOutsideTheInventory()
  {
    string? root = FindRepoRoot();
    root.ShouldNotBeNull();
    DesignSystemNameGuardGeneration_.ShippingSourceScan.TryReadUnconditionalExcludes(root, out string[] excludes, out string? error)
      .ShouldBeTrue(error);
    foreach (string tree in AnalyzerExceptionInventory.VendoredPlatformRelativeTrees)
    {
      excludes.ShouldContain(tree + "/**");
    }

    foreach (string glob in excludes.Where(path => path.StartsWith("source/libraries/", StringComparison.Ordinal)
      && path.EndsWith("/**", StringComparison.Ordinal)))
    {
      AnalyzerExceptionInventory.IsScanned(glob[..^2] + "example.cs").ShouldBeFalse(glob);
    }

    return Task.CompletedTask;
  }

  public static async Task RepoTree_Should_HaveNoProblems()
  {
    string? root = FindRepoRoot();
    root.ShouldNotBeNull();
    AnalyzerExceptionInventory.Review review = await AnalyzerExceptionInventory.ReviewTreeAsync(root, CancellationToken.None);
    review.Problems.ShouldBeEmpty();
    review.ObligationCount.ShouldBeGreaterThan(0);
    review.RuleCount.ShouldBeGreaterThan(0);
  }

  private static AnalyzerExceptionInventory.Review Evaluate(
    string[] taskIds,
    params (string Path, string Text)[] files) =>
    Evaluate(true, taskIds, files);

  private static AnalyzerExceptionInventory.Review Evaluate(
    bool templateRepository,
    string[] taskIds,
    params (string Path, string Text)[] files)
  {
    List<AnalyzerExceptionInventory.TextFile> textFiles = [];
    foreach ((string path, string text) in files)
    {
      AnalyzerExceptionInventory.TextFile textFile = new(path, text);
      textFiles.Add(textFile);
    }

    return AnalyzerExceptionInventory.Evaluate(
      textFiles,
      null,
      new HashSet<string>(taskIds, StringComparer.Ordinal),
      templateRepository);
  }

  private static List<string> Codes(AnalyzerExceptionInventory.Review review)
  {
    List<string> codes = [];
    foreach (AnalyzerExceptionInventory.Problem problem in review.Problems)
    {
      codes.Add(problem.Code);
    }

    return codes;
  }

  private static string? FindRepoRoot()
  {
    DirectoryInfo? searchDirectoryInfo = new(AppContext.BaseDirectory);
    while (searchDirectoryInfo is not null)
    {
      string inventory = Path.Combine(searchDirectoryInfo.FullName, AnalyzerExceptionInventory.InventoryRelativePath);
      string props = Path.Combine(searchDirectoryInfo.FullName, "Directory.Build.props");
      if (File.Exists(inventory) && File.Exists(props))
      {
        return searchDirectoryInfo.FullName;
      }

      searchDirectoryInfo = searchDirectoryInfo.Parent;
    }

    return null;
  }
}
