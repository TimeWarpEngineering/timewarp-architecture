#region Purpose
// The template repository's release package rules: which projects can ship, and which master runs
// publish a Packages-* artifact and how (task 533).
#endregion
#region Design
// Template-only: .template.config/template.json excludes this file. Pure (no Amuru, no DevCli
// content), so dev-cli-tests Compile-include it.
//
// Packable set. ArchitecturePackableProjectService (services/architecture-packable-project-service.cs)
// asks MSBuild IsPackable and PackageId of CandidateProjectPaths: every *.csproj under source/ (the
// TimeWarp.Nuru.DevCli PackableProjectService scan, minus bin/ and obj/) plus the template pack
// project, which lives outside source/. That is the one list check-version, dev release, the master
// pack, and the release verify and push read. Nothing here names a package id.
//
// Master packages. StagesPackages is true for a push, or a dispatch, on refs/heads/master: that run
// must end with Packages-<run_number>, which `dev release` and the release job's locate-run need. A
// pull request never stages: its synthetic merge commit is not the commit a release promotes, and
// its uploads only use up the org's 500 MB Actions storage. A staging run with ci-group on packs in
// the ci (publish) leg. With ci-group off (a green-key hit, or a skills-only push, whose template
// package still changes), pack-only runs: it carries forward a live Packages-* of an earlier non-PR
// run with this run's green key when classify found one, else it builds and packs this commit.
// pack-only is its own job, so it never writes a green-key-v1-ci marker.
//
// Pack check (task 618). pack_check tells ci (publish) to pack and verify (`--pack`). It is on
// whenever the run stages packages, and on a pull request whose diff touches a package-set path
// (WorkflowPathClasses.ChecksPackageSet). A pull request packs and verifies but uploads nothing: the
// staging upload stays on packages. Without it only a staging run packs, so a pull request that
// splits the version (source/ moved, the template did not) passes and master's pack fails.
#endregion

namespace DevCli.Services;

internal static class ReleasePackages
{
  internal const string TemplateProjectRelativePath = "timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj";

  internal const string PackagesArtifactPrefix = "Packages-";

  internal const string MasterRef = "refs/heads/master";

  internal const string PackagesOutputName = "packages";
  internal const string PackOnlyOutputName = "pack";
  internal const string CarryRunOutputName = "carry_run";
  internal const string PackCheckOutputName = "pack_check";

  internal static IReadOnlyList<string> CandidateProjectPaths(string repoRoot)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(repoRoot);

    List<string> paths = [];
    string sourceDirectory = Path.Combine(repoRoot, "source");
    if (Directory.Exists(sourceDirectory))
    {
      paths.AddRange(Directory.EnumerateFiles(sourceDirectory, "*.csproj", SearchOption.AllDirectories).Where(path => !IsBuildOutputPath(path)));
    }

    string template = Path.GetFullPath(Path.Combine(repoRoot, TemplateProjectRelativePath));
    if (File.Exists(template)) paths.Add(template);

    paths.Sort(StringComparer.Ordinal);
    return paths;
  }

  internal static bool StagesPackages(string? eventName, string? refName) =>
    refName == MasterRef && eventName is "push" or "workflow_dispatch";

  internal static string[] OutputLines(bool stages, bool ciRuns, long? carryRun, bool packageSetChanged)
  {
    bool packOnly = stages && !ciRuns;
    string carry = packOnly && carryRun is > 0 ? carryRun.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : "";
    return
    [
      $"{PackagesOutputName}={Bool(stages)}",
      $"{PackOnlyOutputName}={Bool(packOnly)}",
      $"{CarryRunOutputName}={carry}",
      $"{PackCheckOutputName}={Bool(stages || packageSetChanged)}",
    ];
  }

  internal static long? SelectCarryRun(IEnumerable<CarryCandidate> candidates, long currentRunId)
  {
    ArgumentNullException.ThrowIfNull(candidates);

    return candidates
      .Where(carryCandidate => carryCandidate.RunId != currentRunId && carryCandidate.Event != "pull_request" && carryCandidate.HasLivePackages)
      .OrderByDescending(carryCandidate => carryCandidate.RunId)
      .Select(carryCandidate => (long?)carryCandidate.RunId)
      .FirstOrDefault();
  }

  private static bool IsBuildOutputPath(string path)
  {
    string normalized = path.Replace('\\', '/');
    return normalized.Contains("/bin/", StringComparison.Ordinal) || normalized.Contains("/obj/", StringComparison.Ordinal);
  }

  private static string Bool(bool value) => value ? "true" : "false";
}

internal readonly record struct CarryCandidate(long RunId, string Event, bool HasLivePackages);
