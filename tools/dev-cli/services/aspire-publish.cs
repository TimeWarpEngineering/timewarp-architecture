#region Purpose
// Shared `dev publish` pipeline: `aspire publish` one or more AppHost publish targets, then gate the
// outputs with their aspire-tests production-safety suites in one test run.
#endregion

#region Design
// The AppHost can publish only one compute environment per model, so each target is its own
// `aspire publish` call with the target passed through as `-- --Publish:Target=<name>`.
//   1. `aspire publish --apphost <csproj> --output-path <dir> --non-interactive -- --Publish:Target=<name>`
//      per target — the real CLI path an operator uses, so a publish-pipeline error fails here. Each
//      output directory is wiped first so a stale file can never pass the check.
//   2. ONE aspire-tests `dotnet test` (task 367) with every target's <OutputEnvironmentVariable>
//      pointing at its directory, so the facts inspect exactly the files the CLI wrote instead of their
//      own in-proc publish. One run builds and starts the test host once instead of once per target.
//      The rules live once, in the test suite; this runner only points it at the CLI output.
//      The filter comes from AspirePublishTargets; -c Release and --no-build are DotNet.Test() options.
// helm lint is opportunistic: GitHub's ubuntu runners ship Helm, so CI always lints; a machine
// without helm on PATH skips the lint with a notice rather than failing, because the safety suite
// (not the linter) is the gate. It runs after the safety suite passes, as before task 367.
// Runtime neutrality (task 277): `aspire publish` only writes files — no image build, no deploy —
// and nothing here calls a container CLI or a cluster.
// The Aspire CLI must be at least 17.0 (refused below that): since Aspire 17 (task 498) the AppHost
// build takes DCP and the dashboard from the CLI bundle. A CLI older than <AspireVersion>
// in Directory.Packages.props warns, with `dotnet tool update -g Aspire.Cli`, and publish continues.
// PublishAndCheckAsync and PublishFilesAsync both check. dev deploy migrate skips the aspire
// preflight, so PublishFilesAsync is the check on that path. dev deploy already warned in
// preflight, so that call passes warnWhenOlder: false.
// Generated output is never committed: artifacts/ is git-ignored, and CI checks it without uploading it.
// Task 393: `dev deploy` and a `dev deploy migrate` whose artifact is missing call PublishFilesAsync,
// which is this pipeline's aspire publish only. The safety suite stays on `dev publish`.
// PublishFilesAsync copies its environment argument onto the aspire process for values the AppHost
// reads while publishing, the passkey host and Entra parameters. The AppHost publishes
// a secret reference for the client secret and never publishes its value as a default.
#endregion

namespace DevCli.Services;

internal static class AspirePublish
{
  internal const string SafetySuiteDirectory = "tests/container-apps/aspire/aspire-tests";
  private static readonly Version MinimumCliVersion = new(17, 0);

  internal static async Task<IReadOnlyList<string>?> PublishAndCheckAsync(
    ITerminal terminal,
    IReadOnlyList<AspirePublishTarget> targets,
    bool noBuild,
    CancellationToken cancellationToken)
  {
    string? repoRoot = Git.FindRoot();
    if (repoRoot is null)
    {
      return Fail(terminal, "Error: could not find repository root.");
    }

    if (!AppFeatures.RequireMigrationHistory(terminal, repoRoot)) return null;

    string command = $"dev publish {(targets.Count == 1 ? targets[0].Name : "all")}";
    AspireCli.AspireCliVersionReport aspireCliVersionReport = await AspireCli.ValidateVersionAsync(
      repoRoot, MinimumCliVersion, command, cancellationToken);
    string? versionError = aspireCliVersionReport.BlockingError(enforceMinimum: true);
    if (versionError is not null)
    {
      return Fail(terminal, $"Error: {versionError}");
    }

    if (aspireCliVersionReport.Warning is not null)
    {
      terminal.WriteLine(aspireCliVersionReport.Warning.Yellow());
    }

    List<string> outputDirectories = [];
    foreach (AspirePublishTarget aspirePublishTarget in targets)
    {
      string outputDirectory = Path.Combine(repoRoot, aspirePublishTarget.OutputDirectory);
      if (!await PublishAsync(terminal, repoRoot, aspirePublishTarget, outputDirectory, cancellationToken))
      {
        return null;
      }

      outputDirectories.Add(outputDirectory);
    }

    string names = string.Join(", ", targets.Select(aspirePublishTarget => aspirePublishTarget.Name));
    terminal.WriteLine($"\nChecking {names} output for production safety...");
    DotNetTestBuilder checkDotNetTestBuilder = DotNet.Test()
      .WithConfiguration("Release")
      .WithArguments(AspirePublishTargets.SafetySuiteFilterArguments(targets))
      .WithWorkingDirectory(Path.Combine(repoRoot, SafetySuiteDirectory))
      .WithNoValidation();
    if (noBuild)
    {
      checkDotNetTestBuilder = checkDotNetTestBuilder.WithNoBuild().WithNoRestore();
    }

    for (int index = 0; index < targets.Count; index++)
    {
      checkDotNetTestBuilder = checkDotNetTestBuilder.WithEnvironmentVariable(targets[index].OutputEnvironmentVariable, outputDirectories[index]);
    }

    int checkExitCode = await checkDotNetTestBuilder.RunAsync(cancellationToken);

    return checkExitCode == 0
      ? outputDirectories
      : Fail(terminal, $"{names} publish output failed the production-safety checks.");
  }

  internal static async Task<int> PublishFilesAsync(
    ITerminal terminal,
    string repoRoot,
    DeployTarget deployTarget,
    CancellationToken cancellationToken,
    IReadOnlyDictionary<string, string>? environment = null,
    bool warnWhenOlder = true)
  {
    AspirePublishTarget? aspirePublishTarget = AspirePublishTargets.All.FirstOrDefault(aspirePublishTarget =>
      string.Equals(aspirePublishTarget.Name, deployTarget.Name, StringComparison.OrdinalIgnoreCase));
    if (aspirePublishTarget is null)
    {
      Fail(terminal, $"No aspire publish target named {deployTarget.Name}.");
      return 1;
    }

    AspireCli.AspireCliVersionReport aspireCliVersionReport = await AspireCli.ValidateVersionAsync(
      repoRoot, MinimumCliVersion, $"dev publish {aspirePublishTarget.Name}", cancellationToken);
    string? versionError = aspireCliVersionReport.BlockingError(enforceMinimum: true);
    if (versionError is not null)
    {
      Fail(terminal, $"Error: {versionError}");
      return 1;
    }

    if (warnWhenOlder && aspireCliVersionReport.Warning is not null)
    {
      terminal.WriteLine(aspireCliVersionReport.Warning.Yellow());
    }

    string outputDirectory = Path.Combine(repoRoot, aspirePublishTarget.OutputDirectory);
    bool published = await PublishAsync(terminal, repoRoot, aspirePublishTarget, outputDirectory, cancellationToken, environment);
    if (published)
    {
      return 0;
    }

    return Environment.ExitCode == 0 ? 1 : Environment.ExitCode;
  }

  private static async Task<bool> PublishAsync(
    ITerminal terminal,
    string repoRoot,
    AspirePublishTarget aspirePublishTarget,
    string outputDirectory,
    CancellationToken cancellationToken,
    IReadOnlyDictionary<string, string>? environment = null)
  {
    if (Directory.Exists(outputDirectory))
    {
      Directory.Delete(outputDirectory, recursive: true);
    }

    terminal.WriteLine($"\naspire publish ({aspirePublishTarget.Name}) → {outputDirectory}");
    ShellBuilder publishShellBuilder = Shell.Builder("aspire")
      .WithArguments(
        "publish",
        "--apphost", Path.Combine(repoRoot, AspireRun.AppHostProject),
        "--output-path", outputDirectory,
        "--non-interactive",
        "--",
        $"--Publish:Target={aspirePublishTarget.Name}")
      .WithWorkingDirectory(repoRoot)
      .WithNoValidation();
    if (environment is not null)
    {
      foreach ((string name, string value) in environment)
      {
        publishShellBuilder = publishShellBuilder.WithEnvironmentVariable(name, value);
      }
    }

    int publishExitCode = await publishShellBuilder.RunAsync(cancellationToken);

    if (publishExitCode == 0) return true;

    Fail(terminal, $"aspire publish ({aspirePublishTarget.Name}) failed (exit {publishExitCode}).");
    return false;
  }

  internal static async Task<bool> HelmLintAsync(ITerminal terminal, string chartDirectory, CancellationToken cancellationToken)
  {
    if (!IsOnPath("helm"))
    {
      terminal.WriteLine("\nhelm not found on PATH — skipping helm lint (the safety checks passed).".Yellow());
      return true;
    }

    terminal.WriteLine("\nhelm lint...");
    int lintExitCode = await Shell.Builder("helm")
      .WithArguments("lint", chartDirectory)
      .WithNoValidation()
      .RunAsync(cancellationToken);

    if (lintExitCode == 0) return true;

    Fail(terminal, $"helm lint failed (exit {lintExitCode}).");
    return false;
  }

  internal static IReadOnlyList<string>? Fail(ITerminal terminal, string message)
  {
    terminal.WriteErrorLine(message.Red());
    Environment.ExitCode = 1;
    return null;
  }

  private static bool IsOnPath(string executable) =>
    (Environment.GetEnvironmentVariable("PATH") ?? "")
      .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
      .Any(directory => File.Exists(Path.Combine(directory, executable)) || File.Exists(Path.Combine(directory, executable + ".exe")));
}
