#region Purpose
// Build all projects in the repository
#endregion
#region Design
// Discovers the repository root dynamically using Git.FindRoot()
// Handler stores Command and Ct as fields so private methods are zero-parameter
// Output (task 570, rules in services/build-output.cs): every step's MSBuild output goes to the
// full log (DevLog, artifacts/dev-logs/build.log) on pass and fail. The terminal gets the step
// lines, the error lines of a failed step, and the verdict line last, uncolored so a `^dev build:`
// pattern matches it. --verbose streams MSBuild live too (RunAndCaptureAsync, so the log is still
// written). Warnings are counted across steps; a green build has none (warnings are errors).
// dev workflow (CI) builds with the defaults: a red CI build prints the error lines, and on
// GitHub Actions the whole log too, inside a collapsed group (DevLog.ShowsFullLogOnFailure).
// In the template repository, before MSBuild, scan tracked files for client names (the same scan
// as dev check-client-names). CI's fast job runs this build. A skills-only PR does not, so dev
// lint-skills runs the scan too. ganda repo audit has no word-list check. The scan is a
// templateRepository region (task 530): a generated app has no name list, so its build skips it.
// Task 594: then, in every app, CssTokenScan fails a tracked source/ stylesheet that reads a
// --twe-* token with no fallback that no tracked stylesheet declares (rules in
// services/css-token-scan.cs). It runs before MSBuild because a CSS miss never fails a compile.
// AnalyzerExceptionInventory then fails an unclassified or stale shipped suppression before
// MSBuild (services/analyzer-exception-inventory.cs). A generated app runs the same check.
// Task 526: after the .slnx, build each tests/ project the .slnx does not list (the Jaribu family
// aggregators and timewarp-testing-tests), one at a time like dev test's build phase so shared
// obj/ and bin/ folders never race. They stay out of the .slnx on purpose, but they compile every
// co-located runfile, so a runfile compile error used to pass dev build and fail first in CI.
// Discovery is DotNetTestArguments.TestProjects / UnlistedProjects (a disk glob, not a list), so a
// generated app with a family flagged off builds only what it has. --clean cleans them too.
// Task 535: last, `dotnet build tools/dev-cli/dev.cs -c Release` compiles the dev CLI runfile (not in
// the .slnx). A plain build never runs the NativeAOT link (only `dev self-install` publishes), so it
// takes seconds, and it still runs the AOT and trim analyzers PublishAot=true turns on, with
// warnings as errors. Its output goes to the SDK's runfile artifacts folder, never ./bin/dev, so
// building from the running ./bin/dev is safe. When dev runs as that runfile (CI, template smoke),
// the inputs it just compiled are up to date and MSBuild writes nothing; on Linux a rewrite gets
// a new inode and the running process keeps the old one. --clean cleans the runfile too.
// It is the same step in a generated app: dev.cs ships there with templateRepository stripped.
// SolutionOnly (set by `dev workflow` for its integration and publish legs, task 548; no CLI option)
// stops after the .slnx: ci (fast) runs the full build, so the other legs skip the unlisted projects
// and the dev CLI compile they would only repeat.
#endregion

namespace DevCli.Commands;

[NuruRoute("build", Description = "Build all projects in the repository")]
internal sealed class BuildCommand : ICommand<Unit>
{
  [Option("clean", "c", Description = "Clean before building")]
  public bool Clean { get; set; }

  [Option("verbose", "v", Description = "Stream full MSBuild output while building (it is saved to the log either way)")]
  public bool Verbose { get; set; }

  [Option("quiet", "q", Description = "Print only step lines, errors, and the verdict (the default)")]
  public bool Quiet { get; set; }

  internal sealed class Handler : IRequestHandler<BuildCommand, Unit>
  {
    private readonly ITerminal Terminal;
    private BuildCommand BuildCommand = null!;
    private CancellationToken CancellationToken;
    private string RepoRoot = null!;
    private BuildOutputMode BuildOutputMode;
    private DevLog DevLog = null!;
    private int ErrorCount;
    private int WarningCount;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    internal bool SolutionOnly { get; init; }

    public async ValueTask<Unit> Handle(BuildCommand command, CancellationToken ct)
    {
      BuildCommand = command;
      CancellationToken = ct;
      BuildOutputMode = BuildOutput.Select(command.Verbose, command.Quiet);
      var stopwatch = Stopwatch.StartNew();

      if (!FindRepoRoot()) return Unit.Value;
      DevLog = new DevLog(BuildOutput.LogPath(RepoRoot, "build"));

      bool passed = await RunStepsAsync();
      if (!passed && Environment.ExitCode == 0) Environment.ExitCode = 1;
      if (!passed && DevLog.ShowsFullLogOnFailure(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")))
      {
        Terminal.WriteLine($"::group::Full log {DevLog.Path}");
        Terminal.WriteLine(DevLog.Read());
        Terminal.WriteLine("::endgroup::");
      }

      Terminal.WriteLine(BuildOutput.BuildVerdict(passed, ErrorCount, WarningCount, stopwatch.Elapsed, DevLog.Path));
      return Unit.Value;
    }

    private async Task<bool> RunStepsAsync()
    {
#if templateRepository
      if (!await ClientNameScan.ReportAsync(
            RepoRoot,
            message => Terminal.WriteLine(message),
            message => Terminal.WriteErrorLine(message.Red()),
            CancellationToken))
      {
        return false;
      }
#endif

      if (!await CssTokenScan.ReportAsync(
            RepoRoot,
            message => Terminal.WriteLine(message),
            message => Terminal.WriteErrorLine(message.Red()),
            CancellationToken))
      {
        return false;
      }

      if (!await AnalyzerExceptionInventory.ReportAsync(
            RepoRoot,
            message => Terminal.WriteLine(message),
            message => Terminal.WriteErrorLine(message.Red()),
            CancellationToken))
      {
        return false;
      }

      return await CleanAsync() && await BuildAsync();
    }

    private bool FindRepoRoot()
    {
      string? root = Git.FindRoot();
      if (root is null)
      {
        Terminal.WriteErrorLine("Error: could not find repository root.");
        Environment.ExitCode = 1;
        return false;
      }

      RepoRoot = root;
      return true;
    }

    private string SolutionFile => Path.Combine(RepoRoot, "timewarp-architecture.slnx");

    private string DevCliRunfile => Path.Combine(RepoRoot, BuildOutput.DevCliRunfile);

    private async Task<bool> CleanAsync()
    {
      if (!BuildCommand.Clean) return true;

      WriteStepLine($"Cleaning {Path.GetFileName(SolutionFile)}...");
      CommandResult commandResult = DotNet.Clean()
        .WithProject(SolutionFile)
        .WithNoValidation()
        .Build();

      if (!await ExecuteAsync(commandResult, $"Clean failed: {Path.GetFileName(SolutionFile)}")) return false;

      foreach (string project in await UnlistedProjectsAsync())
      {
        WriteStepLine($"Cleaning {Path.GetFileNameWithoutExtension(project)} (not in the solution)...");
        CommandResult cleanCommandResult = DotNet.Clean()
          .WithProject(project)
          .WithNoValidation()
          .Build();
        if (!await ExecuteAsync(cleanCommandResult, $"Clean failed: {Path.GetFileNameWithoutExtension(project)}")) return false;
      }

      WriteStepLine($"Cleaning {BuildOutput.DevCliRunfile} (dev CLI runfile)...");
      CommandResult cleanDevCliCommandResult = DotNet.Clean()
        .WithProject(DevCliRunfile)
        .WithConfiguration("Release")
        .WithNoValidation()
        .Build();
      return await ExecuteAsync(cleanDevCliCommandResult, $"Clean failed: {BuildOutput.DevCliRunfile}");
    }

    private async Task<bool> BuildAsync()
    {
      WriteStepLine($"Building {Path.GetFileName(SolutionFile)} (Release)...");
      CommandResult commandResult = DotNet.Build()
        .WithProject(SolutionFile)
        .WithConfiguration("Release")
        .WithNoValidation()
        .Build();

      if (!await ExecuteAsync(commandResult, $"Build failed: {Path.GetFileName(SolutionFile)}")) return false;
      if (SolutionOnly) return true;

      foreach (string project in await UnlistedProjectsAsync())
      {
        WriteStepLine($"Building {Path.GetFileNameWithoutExtension(project)} (not in the solution, Release)...");
        CommandResult buildCommandResult = DotNet.Build()
          .WithConfiguration("Release")
          .WithWorkingDirectory(Path.GetDirectoryName(project)!)
          .WithNoValidation()
          .Build();
        if (!await ExecuteAsync(buildCommandResult, $"Build failed: {Path.GetFileNameWithoutExtension(project)}")) return false;
      }

      WriteStepLine(BuildOutput.DevCliStepText);
      CommandResult devCliCommandResult = DotNet.Build()
        .WithProject(DevCliRunfile)
        .WithConfiguration("Release")
        .WithNoValidation()
        .Build();
      return await ExecuteAsync(devCliCommandResult, $"Build failed: {BuildOutput.DevCliRunfile}");
    }

    private async Task<string[]> UnlistedProjectsAsync()
    {
      HashSet<string> solutionProjects =
        DotNetTestArguments.SolutionProjects(await File.ReadAllTextAsync(SolutionFile, CancellationToken), RepoRoot);
      return DotNetTestArguments.UnlistedProjects(
        DotNetTestArguments.TestProjects(Path.Combine(RepoRoot, "tests")), solutionProjects);
    }

    private void WriteStepLine(string message) =>
      Terminal.WriteLine(BuildOutputMode == BuildOutputMode.Stream ? "\n" + message : message);

    private async Task<bool> ExecuteAsync(CommandResult commandResult, string failureMessage)
    {
      CommandOutput commandOutput = BuildOutputMode == BuildOutputMode.Stream
        ? await commandResult.RunAndCaptureAsync(CancellationToken)
        : await commandResult.CaptureAsync(CancellationToken);
      DevLog.Append(commandResult.ToCommandString(), commandOutput.Combined);
      WarningCount += BuildOutput.WarningLines(commandOutput.Combined).Length;
      if (commandOutput.Success) return true;

      ErrorCount += BuildOutput.ErrorLines(commandOutput.Combined).Length;
      if (BuildOutputMode == BuildOutputMode.Capture)
      {
        foreach (string line in BuildOutput.FailedStepLines(commandOutput.Combined)) Terminal.WriteErrorLine(line);
      }

      Terminal.WriteErrorLine(failureMessage.Red());
      Environment.ExitCode = commandOutput.ExitCode != 0 ? commandOutput.ExitCode : 1;
      return false;
    }
  }
}
