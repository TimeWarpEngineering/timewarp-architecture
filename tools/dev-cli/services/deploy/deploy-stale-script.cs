#region Purpose
// Detects a published migration script older than the source migrations, and words the warning
// and the unattended refusal.
#endregion

#region Design
// Stale script (task 341): "Up to date" is only true relative to the published script, which may come from an
// older `dev publish`. Before the plan, the verb compares the migration ids in the source (file names in the
// AppHost's sibling apps' platform/postgres/migrations folders — FindSourceMigrationFolders, not one hard-coded
// app; none means no postgres, so the check is skipped) with the ids in the script's __EFMigrationsHistory
// inserts (EF's stable idempotent-script output). Source ids the script lacks print StaleScriptWarning before
// the prompt; --yes then REFUSES unless --allow-stale, so an unattended run never silently applies an old
// script; and the report says "relative to the published script". aca: the bundle is a compiled binary whose
// migration list is not readable without EF internals, but the same publish writes web-migrations.sql beside it
// (PublishAsMigrationScript runs for every target), so the check reads that script; with no script beside the
// bundle it says the check is unavailable and skips it.
#endregion

namespace DevCli.Services;

internal static partial class DeployStaleScript
{
  internal static readonly string SourceMigrationsSubpath = Path.Combine("platform", "postgres", "migrations");

  internal const string RelativeToPublishedScript = "relative to the published script";

  internal static string[] FindSourceMigrationFolders(string appHostProject, string repoRoot)
  {
    string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(repoRoot));
    for (DirectoryInfo? directoryInfo = new FileInfo(Path.GetFullPath(appHostProject)).Directory;
      directoryInfo?.FullName.StartsWith(root, StringComparison.Ordinal) == true;
      directoryInfo = directoryInfo.Parent)
    {
      string[] folders =
      [
        .. directoryInfo.EnumerateDirectories()
          .Select(directoryInfo => Path.Combine(directoryInfo.FullName, SourceMigrationsSubpath))
          .Where(Directory.Exists)
          .Order(StringComparer.Ordinal),
      ];
      if (folders.Length > 0) return folders;
    }

    return [];
  }

  internal static string[] ParseSourceMigrationIds(IEnumerable<string> fileNames) =>
  [
    .. fileNames
      .Select(name => SourceMigrationFilePattern().Match(Path.GetFileName(name)))
      .Where(match => match.Success)
      .Select(match => match.Groups[1].Value)
      .Distinct(StringComparer.Ordinal)
      .Order(StringComparer.Ordinal),
  ];

  internal static string[] ParseScriptMigrationIds(string script) =>
  [
    .. ScriptHistoryInsertPattern().Matches(script)
      .Select(match => match.Groups[1].Value)
      .Distinct(StringComparer.Ordinal)
      .Order(StringComparer.Ordinal),
  ];

  internal static string[] MigrationsMissingFromScript(IEnumerable<string> sourceIds, IEnumerable<string> scriptIds)
  {
    HashSet<string> published = new(scriptIds, StringComparer.Ordinal);
    return [.. sourceIds.Where(id => !published.Contains(id)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
  }

  internal static string StaleScriptWarning(DeployTarget deployTarget, IReadOnlyList<string> missing) =>
    $"⚠ Published script is stale: source has {missing.Count} migration(s) the script does not\n"
    + $"  ({string.Join(", ", missing)}). Run `dev publish {deployTarget.Name}` first,\n"
    + "  then redeploy so the app and schema match.";

  internal static bool RefuseStaleUnattended(bool stale, bool yes, bool allowStale) => stale && yes && !allowStale;

  internal static string StaleUnattendedRefusal(DeployTarget deployTarget) =>
    $"Not migrating: the published script is stale and --yes was passed. Run `dev publish {deployTarget.Name}` and redeploy, "
    + "or pass --allow-stale to apply the old script anyway.";

  internal const string BundleStaleCheckUnavailable =
    "Stale check not available for the bundle: no web-migrations.sql beside it to read its migration ids from; skipped.";

  internal static string[] QualifyRelativeToPublishedScript(IReadOnlyList<string> lines) =>
  [
    .. lines.Select(line =>
      line.StartsWith("Up to date:", StringComparison.Ordinal) ? $"Up to date {RelativeToPublishedScript}:{line["Up to date:".Length..]}"
      : line.StartsWith("Applied ", StringComparison.Ordinal) && line.EndsWith(" migration(s):", StringComparison.Ordinal)
        ? $"{line[..^1]} {RelativeToPublishedScript}:"
      : line),
  ];

  [System.Text.RegularExpressions.GeneratedRegex(@"^(\d+_[A-Za-z0-9_]+)\.cs$")]
  private static partial System.Text.RegularExpressions.Regex SourceMigrationFilePattern();

  [System.Text.RegularExpressions.GeneratedRegex(@"INSERT\s+INTO\s+""__EFMigrationsHistory""\s*\(\s*""MigrationId""\s*,\s*""ProductVersion""\s*\)\s*VALUES\s*\(\s*'([^']+)'")]
  private static partial System.Text.RegularExpressions.Regex ScriptHistoryInsertPattern();
}
