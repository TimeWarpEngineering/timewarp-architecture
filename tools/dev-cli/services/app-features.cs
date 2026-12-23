#region Purpose
// Which template features (web, yarp, postgres) this checkout has, so a command that needs one
// refuses cleanly in an app generated without it.
#endregion

#region Design
// Task 530. The template pack ships the dev CLI to every generated app, flag-off ones included,
// where `dotnet new` removed a feature's projects. template.json excludes `dev db` from an app
// without postgres or web. The commands below stay, because shared deploy code compiles them in,
// and each checks its feature before any preflight: entra (web: the web-server user secrets),
// open (yarp on compose and kubernetes: the ingress it addresses), deploy (web: its smoke step
// requests web-server paths; then yarp on compose and kubernetes), deploy migrate (postgres: the EF
// migrations). aca and aca-neon need no yarp: without it web-server is the public app (task 527).
// `dev run` skips its web-only AI:ApiKey warning instead of refusing.
// A feature is present when its marker path exists under the repository root. Each marker is a
// path template.json removes with that flag off. This repository has every feature.
// A feature may require another (postgres requires web: the postgres tree lives under the web
// container app, so `--web false` removes it too). Require checks the required feature first, so
// the refusal names the flag that is actually off. app-features-tests pins that every exclude
// covering a marker is conditioned on the feature's own flag or a required one.
// A missing repository root passes: the command then reports it its own way.
// The usings are file-level so tests/tools/dev-cli-tests can Compile-include this file.
#endregion

namespace DevCli.Services;

internal sealed record AppFeature(string Flag, string MarkerPath, AppFeature? RequiresAppFeature = null);

internal static class AppFeatures
{
  internal static readonly AppFeature WebAppFeature =
    new("web", "source/container-apps/web/projects/web-server/web-server.csproj");

  internal static readonly AppFeature YarpAppFeature =
    new("yarp", "source/container-apps/yarp/yarp.csproj");

  internal static readonly AppFeature PostgresAppFeature =
    new("postgres", "source/container-apps/web/platform/postgres/postgres-db-context-infrastructure.cs", WebAppFeature);

  internal const string MigrationsDirectory = "source/container-apps/web/platform/postgres/migrations";
  internal const string SnapshotFileName = "PostgresDbContextModelSnapshot.cs";

  internal static bool HasMigrationHistory(string repoRoot)
  {
    string directory = Path.Combine(repoRoot, MigrationsDirectory);
    return File.Exists(Path.Combine(directory, SnapshotFileName))
      && Directory.EnumerateFiles(directory, "*.cs").Any(path =>
        !path.EndsWith(".Designer.cs", StringComparison.Ordinal) && Path.GetFileName(path) != SnapshotFileName);
  }

  internal static bool RequireMigrationHistory(ITerminal terminal, string repoRoot)
  {
    if (!IsPresent(repoRoot, PostgresAppFeature) || HasMigrationHistory(repoRoot)) return true;

    terminal.WriteErrorLine("PostgreSQL migration history is missing or incomplete. Run `dev db init` before continuing.".Red());
    Environment.ExitCode = 1;
    return false;
  }

  internal static bool IsPresent(string repoRoot, AppFeature appFeature)
  {
    ArgumentNullException.ThrowIfNull(appFeature);
    string path = Path.Combine(repoRoot, appFeature.MarkerPath);
    return File.Exists(path) || Directory.Exists(path);
  }

  internal static AppFeature? FirstMissing(string repoRoot, AppFeature appFeature)
  {
    ArgumentNullException.ThrowIfNull(appFeature);
    AppFeature? requiredAppFeature = appFeature.RequiresAppFeature is null ? null : FirstMissing(repoRoot, appFeature.RequiresAppFeature);
    return requiredAppFeature ?? (IsPresent(repoRoot, appFeature) ? null : appFeature);
  }

  internal static string MissingMessage(string verb, AppFeature appFeature)
  {
    ArgumentNullException.ThrowIfNull(appFeature);
    return $"{verb} needs the {appFeature.Flag} feature. This app has no {appFeature.MarkerPath}: it was generated with --{appFeature.Flag} false.";
  }

  internal static bool Require(ITerminal terminal, string verb, AppFeature appFeature)
  {
    ArgumentNullException.ThrowIfNull(terminal);
    string? root = Git.FindRoot();
    AppFeature? missingAppFeature = root is null ? null : FirstMissing(root, appFeature);
    if (missingAppFeature is null) return true;

    terminal.WriteErrorLine(MissingMessage(verb, missingAppFeature).Red());
    Environment.ExitCode = 1;
    return false;
  }
}
