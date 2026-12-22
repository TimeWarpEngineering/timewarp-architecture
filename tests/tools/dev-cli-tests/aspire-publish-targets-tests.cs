#region Purpose
// Pins `dev publish` safety-suite arguments: one aspire-tests run for every target, with a class filter
// that selects exactly the publish safety suites (one class per target).
#endregion

#region Design
// CombinedFilter_Should_SelectExactlyThePublishSafetySuites: Jaribu's --filter-class is one substring of the class FullName, so the combined filter must hit every target's suite and no other aspire-tests class.
#endregion

namespace AspirePublishTargets_;

internal partial class SafetySuiteFilterArguments_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SafetySuiteFilterArguments_Given_>();

  public static Task SingleTarget_Should_FilterOnItsOwnClass()
  {
    AspirePublishTargets.SafetySuiteFilterArguments([AspirePublishTargets.KubernetesAspirePublishTarget])
      .ShouldBe(["--", "--filter-class", "KubernetesPublish_Given_"]);
    return Task.CompletedTask;
  }

  public static Task AllTargets_Should_RunOnceOnTheSharedSuffix()
  {
    AspirePublishTargets.SafetySuiteFilterArguments(AspirePublishTargets.All)
      .ShouldBe(["--", "--filter-class", "Publish_Given_"]);
    return Task.CompletedTask;
  }

  public static Task AllTargets_Should_HaveDistinctOutputsAndVariables()
  {
    AspirePublishTargets.All.Select(aspirePublishTarget => aspirePublishTarget.Name).ShouldBe(["compose", "kubernetes", "aca", "aca-neon"]);
    AspirePublishTargets.All.Select(aspirePublishTarget => aspirePublishTarget.OutputDirectory).ShouldBeUnique();
    AspirePublishTargets.All.Select(aspirePublishTarget => aspirePublishTarget.OutputEnvironmentVariable).ShouldBeUnique();
    return Task.CompletedTask;
  }

  public static Task CombinedFilter_Should_SelectExactlyThePublishSafetySuites()
  {
    string suiteDirectory = Path.Combine(RepoRoot(), "tests", "container-apps", "aspire", "aspire-tests");
    string[] matched =
    [
      .. Directory.EnumerateFiles(suiteDirectory, "*.cs", SearchOption.AllDirectories)
        .SelectMany(file => ClassDeclaration().Matches(File.ReadAllText(file)))
        .Select(match => (Name: match.Groups["name"].Value, IsPartial: match.Groups["partial"].Success))
        .Where(declaration => declaration.Name.Contains(AspirePublishTargets.SafetySuiteClassSuffix, StringComparison.OrdinalIgnoreCase))
        .GroupBy(declaration => declaration.Name, StringComparer.Ordinal)
        .SelectMany(grouping => grouping.All(declaration => declaration.IsPartial) ? grouping.Take(1) : grouping)
        .Select(declaration => declaration.Name)
        .Order(StringComparer.Ordinal),
    ];

    matched.ShouldBe([.. AspirePublishTargets.All.Select(aspirePublishTarget => aspirePublishTarget.SafetySuiteClass).Order(StringComparer.Ordinal)]);
    return Task.CompletedTask;
  }

  [GeneratedRegex(@"(?<partial>\bpartial\s+)?\bclass\s+(?<name>\w+)")]
  private static partial Regex ClassDeclaration();

  private static string RepoRoot()
  {
    DirectoryInfo? directoryInfo = new(AppContext.BaseDirectory);
    while (directoryInfo is not null && !Path.Exists(Path.Combine(directoryInfo.FullName, ".git")))
    {
      directoryInfo = directoryInfo.Parent;
    }

    return directoryInfo.ShouldNotBeNull().FullName;
  }
}
