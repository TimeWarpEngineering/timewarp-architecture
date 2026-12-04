#region Purpose
// Runs the `aspire --version` probe and applies the shared AspireRun.ValidateCliVersion guard.
#endregion

#region Design
// The process half of the version guard (Amuru), kept apart from aspire-run.cs so that file stays
// pure for dev-cli-tests. One `aspire --version` probe feeds the hard minimum and the comparison
// against Directory.Packages.props <AspireVersion>. A missing property is a refusal: without it
// the lag check would pass in silence. A value that is present but not a version is named.
// A caller that does not enforce the hard minimum still surfaces the lag warning.
#endregion

namespace DevCli.Services;

internal static class AspireCli
{
  internal readonly record struct AspireCliVersionReport(string? MinimumError, string? Warning, string? RepoVersionError)
  {
    internal string? BlockingError(bool enforceMinimum) =>
      RepoVersionError ?? (enforceMinimum ? MinimumError : null);
  }

  internal static async Task<AspireCliVersionReport> ValidateVersionAsync(
    string repoRoot,
    Version minimumVersion,
    string requirement,
    CancellationToken cancellationToken)
  {
    Version? repoVersion = AspireRun.ReadRepoAspireVersion(repoRoot);
    if (repoVersion is null)
    {
      return new(null, null, AspireRun.ReadRepoAspireVersionError(repoRoot));
    }

    CommandOutput versionCommandOutput = await Shell.Builder("aspire")
      .WithArguments("--version")
      .WithWorkingDirectory(repoRoot)
      .WithNoValidation()
      .CaptureAsync(cancellationToken)
      .ConfigureAwait(false);

    if (!versionCommandOutput.Success)
    {
      return new($"`aspire --version` failed (exit {versionCommandOutput.ExitCode}). {AspireRun.UpdateHint}", null, null);
    }

    AspireRun.CliVersionAssessment cliVersionAssessment = AspireRun.AssessCliVersion(
      versionCommandOutput.Stdout, minimumVersion, requirement, repoVersion);
    return new(cliVersionAssessment.Error, cliVersionAssessment.Warning, null);
  }
}
