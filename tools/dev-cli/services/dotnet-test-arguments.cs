#region Purpose
// Pure argument construction for each `dotnet test` that `dev test` runs.
#endregion

#region Design
// Kept free of Amuru/Terminal so tests/tools/dev-cli-tests can Compile-include this file. The
// `dotnet build` / `dotnet test` verbs and their typed options (-c Release, --no-build,
// --no-restore) are DotNet.Build() / DotNet.Test() calls in test-command.cs (AMURU0001); this file
// holds only the arguments that follow them.
// Task 370: `dev test` runs projects in parallel, and concurrent `dotnet test` builds would race on
// the obj/ and bin/ folders of projects they share. So nothing builds inside `dotnet test`: a build
// phase runs first, one build at a time, and every `dotnet test` gets --no-build --no-restore.
// Build phase: default `dev test` builds the Release solution (a developer never runs stale
// binaries). `dev test --no-build` skips that for callers that just built the solution in Release
// (`dev workflow`, task 365). Either way, the selected projects under tests/ that the .slnx does not
// list are built one at a time: the Jaribu family aggregators and timewarp-testing-tests. They stay
// out of the .slnx on purpose (the solution build never compiles co-located runfiles).
// Task 487: every `dotnet test` also collects MTP code coverage (CoverageFlags) into
// artifacts/coverage/<project>/coverage.cobertura.xml; CI uploads that folder (ganda audit ci-code-coverage).
// Task 516: `dev test --project` builds only the selected projects (BuildPlan), one at a time, instead
// of the whole solution, so a targeted run stays fast and still never builds inside `dotnet test`.
// --filter-class / --filter-method go after the coverage flags to Jaribu's MTP options, which each
// take one substring (class FullName / method name, ignore-case).
// Task 526: TestProjects (the tests/ glob) and UnlistedProjects (glob minus .slnx) are shared with
// `dev build`, which builds the unlisted projects after the solution so a compile error in a
// co-located runfile fails locally, not first in CI. Globbing disk (not a fixed list) keeps a
// generated app with a family flagged off correct: its aggregator is simply absent.
#endregion

namespace DevCli.Services;

using System.Xml.Linq;

internal static class DotNetTestArguments
{
  internal static HashSet<string> SolutionProjects(string slnxContent, string solutionDirectory)
  {
    return XDocument.Parse(slnxContent)
      .Descendants("Project")
      .Select(project => (string?)project.Attribute("Path"))
      .OfType<string>()
      .Select(path => Path.GetFullPath(Path.Combine(solutionDirectory, path)))
      .ToHashSet(StringComparer.Ordinal);
  }

  internal static string[] TestProjects(string testsDirectory)
  {
    if (!Directory.Exists(testsDirectory)) return [];

    string obj = $"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}";
    string bin = $"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}";
    return [.. Directory
      .GetFiles(testsDirectory, "*.csproj", SearchOption.AllDirectories)
      .Where(project => !project.Contains(obj, StringComparison.Ordinal) && !project.Contains(bin, StringComparison.Ordinal))
      .OrderBy(project => project, StringComparer.Ordinal)];
  }

  internal static string[] UnlistedProjects(IEnumerable<string> projects, HashSet<string> solutionProjects) =>
    [.. projects.Where(project => !solutionProjects.Contains(Path.GetFullPath(project)))];

  internal const string CoverageFlags =
    "--results-directory artifacts/coverage --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml";

  internal const string CoverageRoot = "artifacts/coverage";

  internal static string[] PlatformArguments(string resultsDirectory, string? filterClass = null, string? filterMethod = null)
  {
    List<string> arguments = ["--"];
    string[] flags = CoverageFlags.Split(' ');
    flags[1] = resultsDirectory;
    arguments.AddRange(flags);
    if (!string.IsNullOrWhiteSpace(filterClass)) arguments.AddRange(["--filter-class", filterClass]);
    if (!string.IsNullOrWhiteSpace(filterMethod)) arguments.AddRange(["--filter-method", filterMethod]);
    return [.. arguments];
  }

  internal static TestBuildPlan BuildPlan(IReadOnlyList<string> projects, HashSet<string> solutionProjects, bool noBuild, bool selectedByName)
  {
    bool buildSolution = !noBuild && !selectedByName;
    bool buildEverySelected = !noBuild && selectedByName;
    return new(
      buildSolution,
      [.. projects.Where(project => buildEverySelected || !solutionProjects.Contains(Path.GetFullPath(project)))]);
  }
}

internal sealed record TestBuildPlan(bool Solution, string[] Projects);
