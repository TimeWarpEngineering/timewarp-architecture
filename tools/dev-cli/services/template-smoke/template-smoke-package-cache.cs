#region Purpose
// Gives one template-smoke run its own NuGet packages folder, with the user cache as a read-only fallback.
#endregion
#region Design
// Task 564: the smoke packs platform packages at the fixed version 2.0.0-smoke. Restoring them
// through the user-wide cache let two smokes in two worktrees rewrite each other's extracted
// packages mid-build. RunFolder is <smoke root>/nuget-packages, so each worktree has its own, and
// the variants of one run share it.
// ProcessEnvironment sets NUGET_PACKAGES to the run folder and NUGET_FALLBACK_PACKAGES to the user
// cache. A nuget.org package already in the user cache is read in place; a miss downloads into the
// run folder. Nothing the smoke restores writes the user cache. The runner sets these on its own
// process, so every child (restore, build, runfiles, the generated dev CLI) inherits them.
// Restore reuses an extracted copy of a fixed version, so RemoveVersionEntries clears <id>/<version>
// from the run folder before the first generation (fresh platform bits) and after the last (CI
// caches that folder). It also clears that version from the user cache: smokes before task 564
// wrote there, and a fallback folder would serve those stale copies.
// Task 583: RunFolder sits inside the monorepo, so Roslyn walked up from package contentFiles
// restored there to the repo root .editorconfig, whose id-level severities beat the package-content
// globalconfig and failed the generated dev CLI. WriteEditorConfigBoundary writes a root = true
// .editorconfig at the smoke root, so those files see no repo rules, as they would in ~/.nuget/packages.
// Kept free of Amuru/Terminal so tests/tools/dev-cli-tests can Compile-include this file.
#endregion

namespace DevCli.Services;

internal static class TemplateSmokePackageCache
{
  public const string PackagesVariable = "NUGET_PACKAGES";
  public const string FallbackPackagesVariable = "NUGET_FALLBACK_PACKAGES";

  public static string RunFolder(string smokeRoot) => Path.Combine(smokeRoot, "nuget-packages");

  public static string UserFolder(string? nugetPackages, string userProfile) =>
    string.IsNullOrWhiteSpace(nugetPackages)
      ? Path.Combine(userProfile, ".nuget", "packages")
      : nugetPackages;

  public static IReadOnlyDictionary<string, string> ProcessEnvironment(string runFolder, string userFolder) =>
    new Dictionary<string, string>(StringComparer.Ordinal)
    {
      [PackagesVariable] = runFolder,
      [FallbackPackagesVariable] = userFolder,
    };

  public static IReadOnlyList<string> PackagesRoots(string? nugetPackages, string? fallbackPackages, string userProfile)
  {
    List<string> roots = [UserFolder(nugetPackages, userProfile)];
    if (!string.IsNullOrWhiteSpace(fallbackPackages))
    {
      roots.AddRange(fallbackPackages.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    return roots;
  }

  public const string EditorConfigBoundaryContent = "root = true\n";

  public static string WriteEditorConfigBoundary(string smokeRoot)
  {
    Directory.CreateDirectory(smokeRoot);
    string path = Path.Combine(smokeRoot, ".editorconfig");
    File.WriteAllText(path, EditorConfigBoundaryContent);
    return path;
  }

  public static IReadOnlyList<string> RemoveVersionEntries(string packagesFolder, string version)
  {
    if (!Directory.Exists(packagesFolder))
      return [];

    List<string> removed = [];
    foreach (string packageDir in Directory.EnumerateDirectories(packagesFolder))
    {
      string versionDir = Path.Combine(packageDir, version);
      if (!Directory.Exists(versionDir))
        continue;

      Directory.Delete(versionDir, recursive: true);
      removed.Add(Path.GetFileName(packageDir));
    }

    return removed;
  }
}
