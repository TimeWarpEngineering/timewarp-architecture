#region Purpose
// The AppHost publish targets `dev publish` knows, and the pure `dotnet test` arguments that run their
// aspire-tests production-safety suites.
#endregion

#region Design
// Kept free of Amuru/Terminal so tests/tools/dev-cli-tests can Compile-include this file.
// Each target names its Publish:Target, its output directory, its safety-suite class and the
// variable that points that suite at the CLI output (tasks 070-003 / 070-004 / 070-007).
// Task 367: `dev publish all` checks every target's output in ONE aspire-tests run instead of one run each.
// Task 317 adds aca-neon to that list.
// Jaribu's --filter-class takes exactly one substring of the class FullName, so the combined run
// filters on SafetySuiteClassSuffix, which every target's class must end with (dev-cli-tests pin
// it). A single target keeps its own class filter. --no-build is for a caller that just ran the
// Release solution build (`dev workflow`); aspire-tests is listed in the .slnx, so the build
// produced its Release output and the run skips build and restore.
#endregion

namespace DevCli.Services;

internal sealed record AspirePublishTarget(
  string Name,
  string OutputDirectory,
  string SafetySuiteClass,
  string OutputEnvironmentVariable);

internal static class AspirePublishTargets
{
  internal const string SafetySuiteClassSuffix = "Publish_Given_";

  internal static readonly AspirePublishTarget ComposeAspirePublishTarget = new(
    Name: "compose",
    OutputDirectory: "artifacts/aspire-output/compose",
    SafetySuiteClass: "ComposePublish_Given_",
    OutputEnvironmentVariable: "TIMEWARP_COMPOSE_OUTPUT");

  internal static readonly AspirePublishTarget KubernetesAspirePublishTarget = new(
    Name: "kubernetes",
    OutputDirectory: "artifacts/aspire-output/kubernetes",
    SafetySuiteClass: "KubernetesPublish_Given_",
    OutputEnvironmentVariable: "TIMEWARP_HELM_OUTPUT");

  internal static readonly AspirePublishTarget AcaAspirePublishTarget = new(
    Name: "aca",
    OutputDirectory: "artifacts/aspire-output/aca",
    SafetySuiteClass: "AcaPublish_Given_",
    OutputEnvironmentVariable: "TIMEWARP_ACA_OUTPUT");

  internal static readonly AspirePublishTarget AcaNeonAspirePublishTarget = new(
    Name: "aca-neon",
    OutputDirectory: "artifacts/aspire-output/aca-neon",
    SafetySuiteClass: "AcaNeonPublish_Given_",
    OutputEnvironmentVariable: "TIMEWARP_ACA_NEON_OUTPUT");

  internal static readonly AspirePublishTarget[] All = [ComposeAspirePublishTarget, KubernetesAspirePublishTarget, AcaAspirePublishTarget, AcaNeonAspirePublishTarget];

  internal static string[] SafetySuiteFilterArguments(IReadOnlyList<AspirePublishTarget> targets)
  {
    string filter = targets.Count == 1 ? targets[0].SafetySuiteClass : SafetySuiteClassSuffix;
    return ["--", "--filter-class", filter];
  }
}
