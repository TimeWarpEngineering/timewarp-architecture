#region Purpose
// Run the test suite
#endregion
#region Design
// Executes dotnet test for every csproj under tests/ (not the .slnx — generated apps exclude
// feature-flagged test trees from disk, so globbing keeps the same semantics).
// Handler stores Ct and RepoRoot as fields so private methods are zero-parameter.
// Output (task 570, rules in services/build-output.cs): every build step's and test run's output
// goes to the full log (DevLog, artifacts/dev-logs/test.log) on pass and fail. The terminal gets a
// start line and a result line per run, the failure blocks of a failed run, the error lines of a
// failed build step, a summary table, and the verdict line last (uncolored, counts are test runs).
// --verbose prints each run's whole output as well; --quiet names the default. On GitHub Actions a
// failed run prints the whole log inside a collapsed group (DevLog.ShowsFullLogOnFailure).
//
// Task 145-007: all suite-shaped projects are Jaribu Microsoft.Testing.Platform. On .NET 11,
// `dotnet test <csproj-path>` / `--project` fail for MTP ("Testing with VSTest target is no longer
// supported"). Always run bare `dotnet test -c Release` with cwd = project directory, which
// picks up the project-local global.json test.runner. Root global.json must NOT set a runner
// (co-located runfiles and other tooling still use the default VSTest path when needed).
// Task 330: the base is resolved ONCE here (InProcTestPorts, compiled in from timewarp-testing:
// TIMEWARP_TEST_PORT_BASE if set, else derived from this checkout's root).
// Task 370: projects run in parallel, at most --max-parallel at once (default: CPU count) and at
// most --max-integration integration-group projects at once. Each worker owns one port base from
// TestParallelism.PortBases (the resolved base first) and exports it to its child `dotnet test`,
// so a suite and anything it spawns agree on one port set and concurrent suites never share one.
// Task 372: projects that boot an Aspire AppHost (TestParallelism.BootsAppHost) share one exclusive
// lane, so at most one runs at a time; the rest stay parallel with them.
// Task 365 / 370: a serial build phase runs first (DotNetTestArguments): the Release solution build
// unless --no-build, then each selected out-of-solution project. Every `dotnet test` is
// --no-build --no-restore, so concurrent tests never race on shared obj/ and bin/ folders.
// Task 366: --group <fast|playwright|integration> runs one convention-derived group (TestGroups)
// so CI runs the groups as parallel jobs. With --group, any project that matches no group or
// several fails the run before a test starts.
// Task 516: --project narrows the run to named projects (TestProjectSelection), after --group when
// both are given, and the build phase then builds only those (DotNetTestArguments.BuildPlan).
// --filter-class / --filter-method reach every selected project's MTP run (PlatformArguments), so a
// targeted run never needs raw `dotnet test` from the repo root. A project where the filter selects
// no test fails (MTP exit code 8, zero tests ran), which catches a mistyped filter; with several
// projects the run says so up front, so pair a filter with --project.
// Task 523: file arguments (`dev test <file…>`, TestFileSelection) run a runfile through
// `dotnet run --file`, and a csproj test file as its project filtered to each class it declares,
// one `dotnet test --filter-class` per class. They run one at a time on the resolved port base. A
// file picks its own project and classes, so --group, --project, and --filter-class are refused;
// --filter-method is refused with a runfile, which takes no MTP options.
#endregion

namespace DevCli.Commands;

[NuruRoute("test", Description = "Run the test suite")]
internal sealed class TestCommand : ICommand<Unit>
{
  [Parameter(IsCatchAll = true, Description = "Test files to run: a csproj test file runs its project filtered to the classes it declares; a JARIBU_MULTI runfile runs with dotnet run --file")]
  public string[] Files { get; set; } = [];

  [Option("quiet", "q", Description = "Print only run results, failures, and the verdict (the default)")]
  public bool Quiet { get; set; }

  [Option("verbose", "v", Description = "Print each test run's whole output (it is saved to the log either way)")]
  public bool Verbose { get; set; }

  [Option("no-build", Description = "Skip the Release solution build (the caller just ran it)")]
  public bool NoBuild { get; set; }

  [Option("group", "g", Description = "Run one test group: fast, playwright, or integration (default: all)")]
  public string? Group { get; set; }

  [Option("max-parallel", "j", Description = "Test projects running at once (default: CPU count, capped by port slots)")]
  public int? MaxParallel { get; set; }

  [Option("max-integration", Description = "Integration-group projects running at once (default: 3; Docker and host heavy)")]
  public int? MaxIntegration { get; set; }

  [Option("project", "p", Description = "Run only these test projects: exact name or a unique substring of the name or path (repeatable, comma-separated)")]
  public string[] Project { get; set; } = [];

  [Option("filter-class", Description = "Run only test classes whose full name contains this substring (Jaribu MTP)")]
  public string? FilterClass { get; set; }

  [Option("filter-method", Description = "Run only test methods whose name contains this substring (Jaribu MTP)")]
  public string? FilterMethod { get; set; }

  internal sealed class Handler : IRequestHandler<TestCommand, Unit>
  {
    private readonly ITerminal Terminal;
    private readonly Lock OutputLock = new();
    private TestCommand TestCommand = null!;
    private CancellationToken CancellationToken;
    private string RepoRoot = null!;
    private HashSet<string> SolutionProjects = [];
    private DevLog DevLog = null!;
    private ProjectResult[] Results = [];

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public async ValueTask<Unit> Handle(TestCommand command, CancellationToken ct)
    {
      TestCommand = command;
      CancellationToken = ct;

      var stopwatch = Stopwatch.StartNew();

      if (!FindRepoRoot()) return Unit.Value;
      DevLog = new DevLog(BuildOutput.LogPath(RepoRoot, "test"));

      bool passed = await TestAsync();
      if (!passed && Environment.ExitCode == 0) Environment.ExitCode = 1;
      if (!passed && DevLog.ShowsFullLogOnFailure(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")))
        Terminal.WriteLine($"::group::Full log {DevLog.Path}\n{DevLog.Read()}\n::endgroup::");

      Terminal.WriteLine(BuildOutput.TestVerdict(
        passed, Results.Count(projectResult => projectResult.Passed), Results.Count(projectResult => !projectResult.Passed), stopwatch.Elapsed, DevLog.Path));
      return Unit.Value;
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

    private async Task<bool> TestAsync()
    {
      if (TestCommand.Files.Length > 0) return await TestFilesAsync();

      string[] projects = DotNetTestArguments.TestProjects(Path.Combine(RepoRoot, "tests"));

      if (TestCommand.Group is not null)
      {
        string[]? grouped = SelectGroup(projects);
        if (grouped is null) return false;
        projects = grouped;
      }

      string[] projectNames = TestProjectSelection.Names(TestCommand.Project);
      if (projectNames.Length > 0)
      {
        TestProjectSelectionResult testProjectSelectionResult = TestProjectSelection.Select(projects, RepoRoot, projectNames);
        if (testProjectSelectionResult.Error is not null)
        {
          Terminal.WriteErrorLine(testProjectSelectionResult.Error.Red());
          Environment.ExitCode = 1;
          return false;
        }

        projects = testProjectSelectionResult.Projects;
        Terminal.WriteLine($"Test projects: {string.Join(", ", projects.Select(Path.GetFileNameWithoutExtension))}");
      }

      (int basePort, InProcTestPorts.BaseSource baseSource) = ResolvePortBase();

      int slotLimit = TestParallelism.SlotLimit(basePort, baseSource);
      int maxParallel = TestCommand.MaxParallel ?? TestParallelism.DefaultMaxParallel(Environment.ProcessorCount, slotLimit);
      int maxIntegration = TestCommand.MaxIntegration ?? TestParallelism.DefaultIntegrationMaxParallel;
      if (maxParallel < 1 || maxParallel > slotLimit || maxIntegration < 1)
      {
        Terminal.WriteErrorLine(
          $"--max-parallel must be 1..{slotLimit} (one port base each) and --max-integration at least 1.".Red());
        Environment.ExitCode = 1;
        return false;
      }

      string solutionFile = Path.Combine(RepoRoot, "timewarp-architecture.slnx");
      SolutionProjects = DotNetTestArguments.SolutionProjects(await File.ReadAllTextAsync(solutionFile, CancellationToken), RepoRoot);
      TestBuildPlan testBuildPlan = DotNetTestArguments.BuildPlan(projects, SolutionProjects, TestCommand.NoBuild, projectNames.Length > 0);
      if (!await BuildAsync(solutionFile, testBuildPlan)) return false;

      int[] portBases = TestParallelism.PortBases(basePort, baseSource, maxParallel);
      HashSet<string> appHostSuites = [.. projects
        .Where(p => TestParallelism.BootsAppHost(p, path => File.Exists(path) ? File.ReadAllText(path) : null))];
      Terminal.WriteLine(
        $"Running {projects.Length} test projects, up to {maxParallel} at once " +
        $"(integration: {maxIntegration}); port bases {string.Join(", ", portBases)}");
      if (appHostSuites.Count > 0)
        Terminal.WriteLine($"AppHost suites run one at a time: {string.Join(", ", appHostSuites.Select(Path.GetFileNameWithoutExtension))}");

      if (projects.Length > 1 && (TestCommand.FilterClass is not null || TestCommand.FilterMethod is not null))
        Terminal.WriteLine("Filters apply to every selected project; a project where they match no test fails (zero tests ran). Narrow with --project.".Yellow());

      ProjectResult[] results = await RunAllAsync(projects, appHostSuites, portBases, maxIntegration);
      return Finish(results);
    }

    private bool Finish(ProjectResult[] results)
    {
      Results = results;
      if (results.Length > 0) WriteSummary(results);

      if (results.Any(projectResult => !projectResult.Passed))
      {
        Environment.ExitCode = 1;
        return false;
      }

      return true;
    }

    private (int BasePort, InProcTestPorts.BaseSource Source) ResolvePortBase()
    {
      string? overrideValue = Environment.GetEnvironmentVariable(InProcTestPorts.EnvironmentVariableName);
      string? checkoutRoot = InProcTestPorts.FindCheckoutRoot([RepoRoot]);
      (int basePort, InProcTestPorts.BaseSource baseSource) = InProcTestPorts.ResolveBase(overrideValue, checkoutRoot);
      Terminal.WriteLine($"In-proc test ports: {InProcTestPorts.Describe(basePort, baseSource, checkoutRoot)}");
      return (basePort, baseSource);
    }

    private async Task<bool> TestFilesAsync()
    {
      string? refused = TestCommand.Group is not null ? "--group"
        : TestCommand.Project.Length > 0 ? "--project"
        : TestCommand.FilterClass is not null ? "--filter-class"
        : null;
      if (refused is not null)
        return Fail($"Test file arguments choose the project and the classes; drop {refused}.");

      TestFileSelectionResult testFileSelectionResult = TestFileSelection.Select(
        TestCommand.Files,
        Environment.CurrentDirectory,
        RepoRoot,
        DotNetTestArguments.TestProjects(Path.Combine(RepoRoot, "tests")),
        path => File.Exists(path) ? File.ReadAllText(path) : null,
        ProjectSources);
      if (testFileSelectionResult.Errors.Length > 0)
        return Fail(string.Join(Environment.NewLine, testFileSelectionResult.Errors));
      if (TestCommand.FilterMethod is not null && testFileSelectionResult.Runfiles.Length > 0)
        return Fail("--filter-method does not reach a runfile (dotnet run --file takes no MTP options); drop it or pass only csproj test files.");

      int portBase = ResolvePortBase().BasePort;
      string[] projects = [.. testFileSelectionResult.ProjectRuns.Select(testFileProjectRun => testFileProjectRun.Project)];
      if (projects.Length > 0)
      {
        string solutionFile = Path.Combine(RepoRoot, "timewarp-architecture.slnx");
        SolutionProjects = DotNetTestArguments.SolutionProjects(await File.ReadAllTextAsync(solutionFile, CancellationToken), RepoRoot);
        if (!await BuildAsync(solutionFile, DotNetTestArguments.BuildPlan(projects, SolutionProjects, TestCommand.NoBuild, selectedByName: true)))
          return false;
      }

      List<ProjectResult> results = [];
      foreach (TestFileProjectRun testFileProjectRun in testFileSelectionResult.ProjectRuns)
      {
        foreach (string filterClass in testFileProjectRun.ClassFilters)
          results.Add(await RunOneAsync(testFileProjectRun.Project, GroupOf(testFileProjectRun.Project), portBase, filterClass));
      }

      foreach (string runfile in testFileSelectionResult.Runfiles)
        results.Add(await RunFileAsync(runfile, portBase));

      return Finish([.. results]);
    }

    private bool Fail(string message)
    {
      Terminal.WriteErrorLine(message.Red());
      Environment.ExitCode = 1;
      return false;
    }

    private static IEnumerable<string> ProjectSources(string projectDirectory)
    {
      string obj = $"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}";
      string bin = $"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}";
      return Directory
        .EnumerateFiles(projectDirectory, "*.cs", SearchOption.AllDirectories)
        .Where(file => !file.Contains(obj, StringComparison.Ordinal) && !file.Contains(bin, StringComparison.Ordinal))
        .Select(File.ReadAllText);
    }

    private async Task<ProjectResult> RunFileAsync(string runfile, int portBase)
    {
      string name = Path.GetRelativePath(RepoRoot, runfile).Replace('\\', '/');
      Terminal.WriteLine($"Started  {name} (dotnet run --file, port base {portBase})");
      var stopwatch = Stopwatch.StartNew();
      CommandOutput commandOutput = await DotNet.Run()
        .WithTarget(RunTarget.File(runfile))
        .WithWorkingDirectory(RepoRoot)
        .WithEnvironmentVariable(InProcTestPorts.EnvironmentVariableName, portBase.ToString(CultureInfo.InvariantCulture))
        .WithNoValidation()
        .CaptureAsync(CancellationToken);
      ProjectResult projectResult = new(name, "runfile", commandOutput.Success, stopwatch.Elapsed, portBase);
      WriteProjectOutput(projectResult, commandOutput);
      return projectResult;
    }

    private async Task<bool> BuildAsync(string solutionFile, TestBuildPlan testBuildPlan)
    {
      if (testBuildPlan.Solution)
      {
        Terminal.WriteLine($"\nBuilding {Path.GetFileName(solutionFile)} (Release)...");
        CommandResult buildCommandResult = DotNet.Build()
          .WithProject(solutionFile)
          .WithConfiguration("Release")
          .WithNoValidation()
          .Build();
        if (!await BuildStepAsync(buildCommandResult, Path.GetFileName(solutionFile))) return false;
      }

      foreach (string project in testBuildPlan.Projects)
      {
        string reason = SolutionProjects.Contains(Path.GetFullPath(project)) ? "selected" : "not in the solution";
        Terminal.WriteLine($"Building {Path.GetFileNameWithoutExtension(project)} ({reason}, Release)...");
        CommandResult commandResult = DotNet.Build()
          .WithConfiguration("Release")
          .WithWorkingDirectory(ProjectDirectory(project))
          .WithNoValidation()
          .Build();
        if (!await BuildStepAsync(commandResult, Path.GetFileNameWithoutExtension(project))) return false;
      }

      return true;
    }

    private async Task<bool> BuildStepAsync(CommandResult buildCommandResult, string name)
    {
      CommandOutput resultCommandOutput = await buildCommandResult.CaptureAsync(CancellationToken);
      DevLog.Append(buildCommandResult.ToCommandString(), resultCommandOutput.Combined);
      if (resultCommandOutput.Success) return true;

      foreach (string line in BuildOutput.FailedStepLines(resultCommandOutput.Combined)) Terminal.WriteErrorLine(line);
      Terminal.WriteErrorLine($"Build failed: {name}".Red());
      Environment.ExitCode = 1;
      return false;
    }

    private async Task<ProjectResult[]> RunAllAsync(string[] projects, HashSet<string> appHostSuites, int[] portBases, int maxIntegration)
    {
      List<(string Project, string Group, bool BootsAppHost)> pending = [.. TestParallelism.Order(
        projects.Select(p => (p, GroupOf(p), appHostSuites.Contains(p))))];
      Queue<int> freeBases = new(portBases);
      Dictionary<string, int> runningPerGroup = [];
      bool appHostRunning = false;
      Dictionary<Task<ProjectResult>, (int PortBase, string Group, bool BootsAppHost)> running = [];
      List<ProjectResult> results = [];

      while (pending.Count > 0 || running.Count > 0)
      {
        while (freeBases.Count > 0)
        {
          int next = pending.FindIndex(p =>
            (!p.BootsAppHost || !appHostRunning)
            && (TestParallelism.GroupCap(p.Group, maxIntegration) is not int cap
              || runningPerGroup.GetValueOrDefault(p.Group) < cap));
          if (next < 0) break;

          (string project, string group, bool bootsAppHost) = pending[next];
          pending.RemoveAt(next);
          int portBase = freeBases.Dequeue();
          runningPerGroup[group] = runningPerGroup.GetValueOrDefault(group) + 1;
          appHostRunning |= bootsAppHost;
          running[RunOneAsync(project, group, portBase)] = (portBase, group, bootsAppHost);
        }

        Task<ProjectResult> finished = await Task.WhenAny(running.Keys);
        (int finishedBase, string finishedGroup, bool finishedAppHost) = running[finished];
        running.Remove(finished);
        freeBases.Enqueue(finishedBase);
        runningPerGroup[finishedGroup]--;
        if (finishedAppHost) appHostRunning = false;
        results.Add(await finished);
      }

      return [.. results];
    }

    private async Task<ProjectResult> RunOneAsync(string project, string group, int portBase, string? filterClass = null)
    {
      string name = Path.GetFileNameWithoutExtension(project) + (filterClass is null ? "" : $" [{filterClass}]");
      lock (OutputLock) Terminal.WriteLine($"Started  {name} (port base {portBase})");
      var stopwatch = Stopwatch.StartNew();
      CommandOutput commandOutput = await BuildTestCommand(project, portBase, filterClass ?? TestCommand.FilterClass).CaptureAsync(CancellationToken);
      ProjectResult projectResult = new(name, group, commandOutput.Success, stopwatch.Elapsed, portBase);
      WriteProjectOutput(projectResult, commandOutput);
      return projectResult;
    }

    private void WriteProjectOutput(ProjectResult projectResult, CommandOutput commandOutput)
    {
      DevLog.Append($"{projectResult.Name}: {(projectResult.Passed ? "passed" : "FAILED")}", commandOutput.Combined);
      lock (OutputLock)
      {
        string verdict = projectResult.Passed ? "passed".Green() : "FAILED".Red();
        Terminal.WriteLine($"===== {projectResult.Name}: {verdict} in {FormatDuration(projectResult.Duration)} =====");
        if (TestCommand.Verbose)
          Terminal.WriteLine(commandOutput.Combined);
        else if (!projectResult.Passed)
          Terminal.WriteErrorLine(string.Join(Environment.NewLine, BuildOutput.FailureLines(commandOutput.Combined)));
      }
    }

    private void WriteSummary(ProjectResult[] results)
    {
      int nameWidth = Math.Max("Project".Length, results.Max(projectResult => projectResult.Name.Length));
      int groupWidth = Math.Max("Group".Length, results.Max(projectResult => projectResult.Group.Length));
      Terminal.WriteLine($"\n{"Project".PadRight(nameWidth)}  {"Group".PadRight(groupWidth)}  Result  Duration  Port base");
      foreach (ProjectResult projectResult in results.OrderBy(projectResult => projectResult.Name, StringComparer.Ordinal))
      {
        string verdict = projectResult.Passed ? "passed".Green() : "FAILED".Red();
        Terminal.WriteLine(
          $"{projectResult.Name.PadRight(nameWidth)}  {projectResult.Group.PadRight(groupWidth)}  {verdict}  {FormatDuration(projectResult.Duration),8}  {projectResult.PortBase}");
      }

    }

    private static string FormatDuration(TimeSpan duration) =>
      duration.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture) + "s";

    private string GroupOf(string project)
    {
      string[] groups = TestGroups.GroupsOf(Path.GetRelativePath(RepoRoot, project));
      return groups.Length == 1 ? groups[0] : TestGroups.Fast;
    }

    private string[]? SelectGroup(string[] projects)
    {
      if (!TestGroups.IsGroup(TestCommand.Group!))
      {
        Terminal.WriteErrorLine($"Unknown test group '{TestCommand.Group}'. Groups: {string.Join(", ", TestGroups.Names)}".Red());
        Environment.ExitCode = 1;
        return null;
      }

      List<string> selected = [];
      bool wellFormed = true;
      foreach (string project in projects)
      {
        string relative = Path.GetRelativePath(RepoRoot, project);
        string[] groups = TestGroups.GroupsOf(relative);
        if (groups.Length != 1)
        {
          Terminal.WriteErrorLine($"{relative} must belong to exactly one test group; it matches [{string.Join(", ", groups)}]. See TestGroups.".Red());
          wellFormed = false;
        }
        else if (groups[0] == TestCommand.Group)
        {
          selected.Add(project);
        }
      }

      if (!wellFormed)
      {
        Environment.ExitCode = 1;
        return null;
      }

      Terminal.WriteLine($"Test group '{TestCommand.Group}': {selected.Count} of {projects.Length} projects");
      return [.. selected];
    }

    private CommandResult BuildTestCommand(string project, int portBase, string? filterClass)
    {
      return DotNet.Test()
        .WithConfiguration("Release")
        .WithNoBuild()
        .WithNoRestore()
        .WithArguments(DotNetTestArguments.PlatformArguments(CoverageDirectory(project), filterClass, TestCommand.FilterMethod))
        .WithWorkingDirectory(ProjectDirectory(project))
        .WithEnvironmentVariable(InProcTestPorts.EnvironmentVariableName, portBase.ToString(CultureInfo.InvariantCulture))
        .WithNoValidation()
        .Build();
    }

    private static string CoverageDirectory(string project) =>
      Path.Combine(FindRepoRootOrThrow(), DotNetTestArguments.CoverageRoot, Path.GetFileNameWithoutExtension(project));

    private static string FindRepoRootOrThrow() =>
      Git.FindRoot() ?? throw new InvalidOperationException("Could not find repository root.");

    private static string ProjectDirectory(string project) =>
      Path.GetDirectoryName(project)
        ?? throw new InvalidOperationException($"No directory for project path: {project}");

    private sealed record ProjectResult(string Name, string Group, bool Passed, TimeSpan Duration, int PortBase);
  }
}
