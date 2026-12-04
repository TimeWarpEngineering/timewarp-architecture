#region Purpose
// Shared resource names, published-output paths and summary text for `dev open` and
// `dev deploy migrate` (reach and migrate a deployment `dev deploy` made), per deploy target.
#endregion

#region Design
// Pure helpers (no Amuru/Terminal) so tests/tools/dev-cli-tests Compile-include them and gate both
// verbs without a cluster, a container runtime or Azure (task 287). The process half is the two
// command handlers plus services/aspire-deploy-preflight.cs (shared with `dev deploy`).
//
// The former single DeployOperate class is split by responsibility, all in services/deploy/:
// DeployOperate (names, published output, summary), DeployKubernetes, DeployCompose, DeployAca,
// DeployMigrationHistory, DeployStaleScript and DeployBrowserChoice.
//
// Wrap the tool, never its internals (070-006 / 284): every value comes from the deploy configuration
// (Parameters:* resolved exactly as `dev deploy` resolves them — AspireDeployParameters.ResolveParameters), the
// published output under artifacts/aspire-output/<target>, or a documented CLI (kubectl, az, the
// container runtime's `compose ls`). The resource names below are the AppHost's (constants.cs:
// YarpResourceName, PostgresResourceName, PostgresDatabaseResourceName) and Aspire's published names
// derived from them (statefulset/postgres-statefulset); dev-cli-tests reads constants.cs so the copies
// cannot drift.
//
// Missing published output (task 393): `dev deploy migrate` publishes that target (`aspire publish`
// into artifacts/aspire-output/<target>) and continues, instead of refusing. The line still names
// `dev publish <target>`. The production-safety suite stays on `dev publish`; this publish only
// writes the files the migration runs.
#endregion

namespace DevCli.Services;

internal static class DeployOperate
{
  internal const string IngressResourceName = "ingress";

  internal const string WebServerResourceName = "web-server";
  internal const string PostgresResourceName = "postgres";
  internal const string PostgresDatabaseName = "postgres-db";
  internal const string PostgresStatefulSet = "statefulset/postgres-statefulset";
  internal const string IngressPortParameter = "ingress-port";
  internal const string IngressPortVariable = "INGRESS_PORT";

  internal const string MigrationScript = "efmigrations/web-migrations.sql";
  internal const string MigrationBundle = "efmigrations/web-migrations";

  internal static string PublishedOutputDirectory(DeployTarget deployTarget) => $"artifacts/aspire-output/{deployTarget.Name}";

  internal static string MigrationArtifact(DeployTarget deployTarget) =>
    AspireDeploy.UsesMigrationBundle(deployTarget) ? MigrationBundle : MigrationScript;

  internal static string MissingPublishedOutputMessage(DeployTarget deployTarget, string path) =>
    DeployPipeline.WillPublishMissingMigrations(deployTarget, path);

  internal static string BuildPipedCommandDisplay(string script, string executable, IReadOnlyList<string> arguments) =>
    $"Get-Content -Raw {PwshQuote(script)} | {executable} {string.Join(' ', arguments.Select(PwshQuote))}";

  internal static string PwshQuote(string argument) =>
    argument.Length > 0 && argument.All(c => char.IsLetterOrDigit(c) || c is '-' or '_' or '.' or '/' or ':' or '=')
      ? argument
      : $"'{argument.Replace("'", "''", StringComparison.Ordinal)}'";

  internal const string MigrateConfirmationRefusal =
    "Not migrating: no confirmation. Re-run with --yes to migrate non-interactively, or from a terminal to answer the prompt.";

  internal const string MigrateDeclined = "Not migrating: declined at the prompt. Nothing was run.";

  internal static string BuildMigrateSummary(DeployTarget deployTarget, string ran, string against, int exitCode) =>
    exitCode == 0
      ? $"dev deploy migrate: applied {ran} to {deployTarget.Name} ({against})."
      : $"dev deploy migrate: {ran} against {deployTarget.Name} ({against}) failed (exit {exitCode}).";
}
