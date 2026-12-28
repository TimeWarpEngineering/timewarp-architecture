#region Purpose
// Fail if any test source under tests/ resolves a path into the monorepo's kanban/ folder.
#endregion

#region Design
// Two suites globbed kanban/**/<task>-* for screenshots, so every run rewrote review
// evidence in closed task folders and threw in generated apps (no kanban/). Shots now go through
// PlaywrightScreenshot to test output. This source scan keeps any test from reaching back into
// kanban/. It matches a string literal that starts with kanban as a path segment: "kanban",
// "kanban/..." or "kanban\...". This file holds the pattern and is skipped.
// The four dev CLI files named in IsClassifierTest use kanban paths as Git change lists
// or workflow filter inputs. They never open those paths. Scan all other dev CLI tests.
#endregion

namespace ScreenshotPathGuard_;

[TestTag("Unit")]
internal partial class TestSources_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<TestSources_Should_>();

  public static Task Not_Reference_Kanban_As_A_Path()
  {
    string testsDirectory = FindTestsDirectory();
    string self = Path.Combine(testsDirectory, "container-apps", "web", "web-spa-playwright-tests", "screenshot-path-guard-tests.cs");

    List<string> offenders = [];
    foreach (string file in Directory.EnumerateFiles(testsDirectory, "*.cs", SearchOption.AllDirectories))
    {
      string relative = Path.GetRelativePath(testsDirectory, file);
      if (IsBuildOutput(relative) || IsClassifierTest(relative) || string.Equals(Path.GetFullPath(file), Path.GetFullPath(self), StringComparison.Ordinal))
      {
        continue;
      }

      if (KanbanPathLiteral().IsMatch(File.ReadAllText(file)))
      {
        offenders.Add(relative);
      }
    }

    offenders.ShouldBeEmpty(
      "Tests must not resolve paths into kanban/. Write shots with PlaywrightScreenshot.PathFor. Offenders: "
      + string.Join(", ", offenders));
    return Task.CompletedTask;
  }

  [GeneratedRegex("\"kanban(\"|/|\\\\)", RegexOptions.IgnoreCase)]
  private static partial Regex KanbanPathLiteral();

  private static bool IsClassifierTest(string relativePath) =>
    relativePath.Replace(Path.DirectorySeparatorChar, '/') is
      "tools/dev-cli-tests/green-key-tests.cs" or
      "tools/dev-cli-tests/release-packages-tests.cs" or
      "tools/dev-cli-tests/template-package-paths-tests.cs" or
      "tools/dev-cli-tests/workflow-path-classes-tests.cs";

  private static bool IsBuildOutput(string relativePath)
  {
    string[] segments = relativePath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    return segments.Contains("bin") || segments.Contains("obj");
  }

  private static string FindTestsDirectory()
  {
    DirectoryInfo? directoryInfo = new(AppContext.BaseDirectory);
    while (directoryInfo is not null)
    {
      string tests = Path.Combine(directoryInfo.FullName, "tests");
      if (File.Exists(Path.Combine(directoryInfo.FullName, "source", "Directory.Build.props")) && Directory.Exists(tests))
      {
        return tests;
      }

      directoryInfo = directoryInfo.Parent;
    }

    throw new InvalidOperationException("Could not locate the tests directory from " + AppContext.BaseDirectory);
  }
}
