#region Purpose
// Template smoke: the generated app ships the dev CLI without its template-only parts, and the CLI
// builds, lists the app's commands, and runs `dev build` there.
#endregion
#region Design
// Task 530. AssertDevCliShipped runs right after generation (no restore): the CLI files and the
// root files it reads exist; every tools/ path that template.json excludes unconditionally is
// absent (the list is read from .template.config/template.json, never copied here); `dev db` is
// present exactly when postgres and web are both on; and no templateRepository directive survived
// generation under tools/ or .tools/.
// RunGeneratedCliAsync runs after the generated solution builds, through the runfile path a fresh
// clone uses (`dotnet run tools/dev-cli/dev.cs`), so it needs no AOT publish. It git-inits the app
// first through GitNewRepo (task 574): the CLI finds its root with Git.FindRoot, and without a .git
// the walk would reach this repository's root above artifacts/template-smoke. `--capabilities` (Nuru's JSON endpoint list; the
// --help table truncates names; a building run prints its warnings first, and a colored warning can
// leave an ANSI sequence on the JSON line) must list every app command and none of the template-only ones
// (TemplateOnlyCommands, which includes check-version and release, the TimeWarp.Nuru.DevCli
// endpoints the CLI's Directory.Build.props removes). A command is the first word of an endpoint
// pattern, so `db update` counts as db. Before `dev build`, one numbered kanban task is added.
// The generated inventory checks a task id's shape and does not require the template repository's
// task folders. Then `dev build` must exit 0.
#endregion

namespace DevCli.Services;

internal sealed class TemplateSmokeDevCli
{
  internal const string DevCliRunfile = BuildOutput.DevCliRunfile;

  private static readonly string[] ShippedFiles =
  [
    "tools/Directory.Build.props",
    "tools/dev-cli/Directory.Build.props",
    DevCliRunfile,
    "tools/dev-cli/global-usings.cs",
    ".tools/timewarp/dev-cli/dev.jsonc",
    ".envrc",
  ];

  private static readonly string[] DbFiles = ["tools/dev-cli/endpoints/db-group.cs", ".config/dotnet-tools.json"];

  private static readonly string[] AppCommands =
    ["build", "check-analyzer-exceptions", "test", "run", "publish", "deploy", "open", "deprovision", "entra", "workflow", "clean", "self-install"];

  private static readonly string[] TemplateOnlyCommands =
  [
    "template-smoke",
    "template-install",
    "template-publish-smoke",
    "check-client-names",
    "lint-skills",
    "verify-samples",
    "regenerate-generated",
    "check-version",
    "release",
  ];

  private static readonly string[] DbCommands = ["db", "db-update"];

  private static readonly string[] ScannedRoots = ["tools", ".tools"];

  private static readonly string[] TemplateDirectiveForms =
    ["#if templateRepository", "#if (templateRepository)", "#if (!templateRepository)"];

  private readonly ITerminal Terminal;
  private readonly string RepoRoot;

  public TemplateSmokeDevCli(ITerminal terminal, string repoRoot)
  {
    Terminal = terminal;
    RepoRoot = repoRoot;
  }

  public bool AssertDevCliShipped(string outputDir, bool dbExpected)
  {
    if (Directory.Exists(Path.Combine(outputDir, DbEf.MigrationsDirectory)))
    {
      Terminal.WriteErrorLine("Generated app inherited the template migrations.".Red());
      return false;
    }

    bool ok = true;
    foreach (string relative in ShippedFiles)
    {
      if (!File.Exists(Path.Combine(outputDir, relative)))
      {
        Terminal.WriteErrorLine($"Generated app is missing {relative}: the template pack must ship the dev CLI (task 530).".Red());
        ok = false;
      }
    }

    if (File.Exists(Path.Combine(outputDir, ".timewarp/dev.jsonc")))
    {
      Terminal.WriteErrorLine("Generated app contains a legacy .timewarp/dev.jsonc copy.".Red());
      ok = false;
    }

    string[]? excluded = ReadUnconditionalToolExcludes();
    if (excluded is null) return false;

    foreach (string pattern in excluded)
    {
      string relative = pattern.EndsWith("/**", StringComparison.Ordinal) ? pattern[..^3] : pattern;
      string path = Path.Combine(outputDir, relative);
      if (File.Exists(path) || Directory.Exists(path))
      {
        Terminal.WriteErrorLine($"Generated app contains {relative}, which template.json excludes as template-only.".Red());
        ok = false;
      }
    }

    foreach (string relative in DbFiles)
    {
      bool shipped = File.Exists(Path.Combine(outputDir, relative));
      if (shipped == dbExpected) continue;
      Terminal.WriteErrorLine(
        $"Generated app {(shipped ? "contains" : "is missing")} {relative}. Expected only with postgres and web.".Red());
      ok = false;
    }

    foreach (string root in ScannedRoots.Select(root => Path.Combine(outputDir, root)).Where(Directory.Exists))
    {
      foreach (string file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
      {
        string text = File.ReadAllText(file);
        if (TemplateDirectiveForms.Any(form => text.Contains(form, StringComparison.Ordinal)))
        {
          Terminal.WriteErrorLine($"Generated {Path.GetRelativePath(outputDir, file)} still holds a templateRepository directive.".Red());
          ok = false;
        }
      }
    }

    if (ok) Terminal.WriteLine("Generated app ships the dev CLI without its template-only files.");
    return ok;
  }

  public async Task<bool> RunGeneratedCliAsync(string outputDir, bool dbExpected, CancellationToken cancellationToken)
  {
    if (!Directory.Exists(Path.Combine(outputDir, ".git")))
    {
      string? initFailure = await GitNewRepo.InitAsync(outputDir, initialBranch: null, cancellationToken);
      if (initFailure is not null)
      {
        Terminal.WriteErrorLine(initFailure.Red());
        return false;
      }
    }

    Terminal.WriteLine($"Running the generated dev CLI: dotnet run {DevCliRunfile} -- --capabilities...");
    CommandOutput capabilitiesCommandOutput = await DevCli(outputDir, "--capabilities").CaptureAsync(cancellationToken);
    HashSet<string>? listed = capabilitiesCommandOutput.Success ? ListedCommands(capabilitiesCommandOutput.Stdout) : null;
    if (listed is null)
    {
      Terminal.WriteErrorLine(capabilitiesCommandOutput.Combined);
      Terminal.WriteErrorLine($"Generated dev CLI did not build, run, or print its capabilities (exit {capabilitiesCommandOutput.ExitCode}).".Red());
      return false;
    }

    string[] expected = dbExpected ? [.. AppCommands, "db"] : AppCommands;
    string[] missing = [.. expected.Where(command => !listed.Contains(command))];
    string[] unexpected = [.. TemplateOnlyCommands.Where(listed.Contains)];
    if (!dbExpected) unexpected = [.. unexpected, .. DbCommands.Where(listed.Contains)];

    if (missing.Length > 0 || unexpected.Length > 0)
    {
      Terminal.WriteErrorLine($"Listed: {string.Join(", ", listed.Order(StringComparer.Ordinal))}");
      if (missing.Length > 0)
        Terminal.WriteErrorLine($"Generated dev CLI is missing: {string.Join(", ", missing)}.".Red());
      if (unexpected.Length > 0)
        Terminal.WriteErrorLine($"Generated dev CLI lists template-only or flag-off commands: {string.Join(", ", unexpected)}.".Red());
      return false;
    }

    if (dbExpected && !await InitializeDatabaseAsync(outputDir, cancellationToken)) return false;

    AddNumberedKanbanTask(outputDir);
    Terminal.WriteLine("Added kanban/to-do/001-first-app-task before the generated dev build.");
    Terminal.WriteLine("Running the generated dev CLI: dev build...");
    CommandOutput buildCommandOutput = await DevCli(outputDir, "build").CaptureAsync(cancellationToken);
    if (!buildCommandOutput.Success)
    {
      Terminal.WriteErrorLine(buildCommandOutput.Combined);
      Terminal.WriteErrorLine($"Generated `dev build` failed (exit {buildCommandOutput.ExitCode}).".Red());
      return false;
    }

    Terminal.WriteLine("Generated dev CLI lists the app commands and `dev build` passed.".Green());
    return true;
  }

  private async Task<bool> InitializeDatabaseAsync(string outputDir, CancellationToken cancellationToken)
  {
    string directory = Path.Combine(outputDir, DbEf.MigrationsDirectory);
    string context = Path.Combine(outputDir, "source/container-apps/web/platform/postgres/postgres-db-context-infrastructure.cs");
    bool exerciseChange = Path.GetFileName(outputDir) == "SmokeDefault";
    string original = File.ReadAllText(context);
    if (exerciseChange)
    {
      File.WriteAllText(context, original.Replace("    modelBuilder.Entity<Role>().HasData(",
        "    modelBuilder.Ignore<ProtectedSecret>();\n    modelBuilder.Entity<Role>().HasData(", StringComparison.Ordinal));
    }

    try
    {
      if (!await RunDatabaseCommandAsync("init")) return false;
      string[] files = Directory.GetFiles(directory, "*.cs");
      if (files.Length != 3 || !File.Exists(Path.Combine(directory, DbEf.SnapshotFileName))
        || files.Any(file => File.ReadAllText(file).Contains("protected_secrets", StringComparison.Ordinal) == exerciseChange))
      {
        Terminal.WriteErrorLine("Initial migration, designer or snapshot does not match the generated model.".Red());
        return false;
      }

      string[] contents = [.. files.Select(File.ReadAllText)];
      if (!await RunDatabaseCommandAsync("init") || Directory.GetFiles(directory, "*.cs").Length != files.Length
        || !contents.SequenceEqual(files.Select(File.ReadAllText)))
      {
        Terminal.WriteErrorLine("Repeated initialization changed migration history.".Red());
        return false;
      }
    }
    finally
    {
      if (exerciseChange) File.WriteAllText(context, original);
    }

    if (!exerciseChange) return true;
    if (!await RunDatabaseCommandAsync("add-migration", "RestoreSecrets")) return false;
    string delta = File.ReadAllText(Directory.GetFiles(directory, "*_RestoreSecrets.cs").Single());
    return delta.Contains("protected_secrets", StringComparison.Ordinal)
      && !delta.Contains("role_permissions", StringComparison.Ordinal)
      && File.ReadAllText(Path.Combine(directory, DbEf.SnapshotFileName)).Contains("protected_secrets", StringComparison.Ordinal);

    async Task<bool> RunDatabaseCommandAsync(params string[] arguments)
    {
      CommandOutput commandOutput = await DevCli(outputDir, ["db", .. arguments]).CaptureAsync(cancellationToken);
      if (!commandOutput.Success) Terminal.WriteErrorLine(commandOutput.Combined);
      return commandOutput.Success;
    }
  }

  private static void AddNumberedKanbanTask(string outputDir)
  {
    string taskDirectory = Path.Combine(outputDir, "kanban", "to-do", "001-first-app-task");
    Directory.CreateDirectory(taskDirectory);
    File.WriteAllText(Path.Combine(taskDirectory, "task.md"), "# First app task\n");
  }

  internal static HashSet<string>? ListedCommands(string stdout)
  {
    int start = IndexOfCapabilitiesJson(stdout);
    if (start < 0) return null;

    try
    {
      using var jsonDocument = JsonDocument.Parse(stdout[start..]);
      return
      [
        .. jsonDocument.RootElement.GetProperty("endpoints").EnumerateArray()
          .Select(endpoint => (endpoint.GetProperty("pattern").GetString() ?? "").Trim())
          .Select(pattern => pattern.Split(' ', 2)[0])
          .Where(command => command.Length > 0),
      ];
    }
    catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException)
    {
      return null;
    }
  }

  private static int IndexOfCapabilitiesJson(string stdout)
  {
    int index = 0;
    while (index < stdout.Length)
    {
      int cursor = index;
      while (cursor < stdout.Length && stdout[cursor] is ' ' or '\t' or '\r') cursor++;
      while (cursor < stdout.Length && stdout[cursor] == '\u001b') cursor = SkipAnsi(stdout, cursor);
      if (cursor < stdout.Length && stdout[cursor] == '{') return cursor;

      int newline = stdout.IndexOf('\n', index, StringComparison.Ordinal);
      if (newline < 0) return -1;
      index = newline + 1;
    }

    return -1;
  }

  private static int SkipAnsi(string text, int index)
  {
    if (index + 1 < text.Length && text[index + 1] == '[')
    {
      index += 2;
      while (index < text.Length && text[index] is not (>= '@' and <= '~')) index++;
      return Math.Min(index + 1, text.Length);
    }

    return index + 1;
  }

  private static DotNetRunBuilder DevCli(string outputDir, params string[] arguments) =>
    DotNet.Run()
      .WithTarget(RunTarget.File(Path.Combine(outputDir, DevCliRunfile)))
      .WithArguments(arguments)
      .WithWorkingDirectory(outputDir)
      .WithNoValidation();

  private string[]? ReadUnconditionalToolExcludes()
  {
    string path = Path.Combine(RepoRoot, ".template.config", "template.json");
    try
    {
      using var jsonDocument = JsonDocument.Parse(File.ReadAllText(path));
      return
      [
        .. jsonDocument.RootElement.GetProperty("sources").EnumerateArray()
          .SelectMany(source => source.GetProperty("modifiers").EnumerateArray())
          .Where(modifier => modifier.GetProperty("condition").GetString() == "(true)")
          .SelectMany(modifier => modifier.GetProperty("exclude").EnumerateArray())
          .Select(entry => entry.GetString() ?? "")
          .Where(entry => entry.StartsWith("tools/", StringComparison.Ordinal)),
      ];
    }
    catch (Exception exception) when (exception is IOException or JsonException or KeyNotFoundException or InvalidOperationException)
    {
      Terminal.WriteErrorLine($"Could not read the tools/ excludes from {path}: {exception.Message}".Red());
      return null;
    }
  }
}
