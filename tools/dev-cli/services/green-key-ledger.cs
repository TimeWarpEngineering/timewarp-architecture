#region Purpose
// Runs the green-key ledger for `dev workflow --phase classify`: computes the key, reads the force
// trailer, and looks up each needed gate's marker with `gh api`.
#endregion

#region Design
// The rules are services/green-key.cs (GreenKey); this file only gathers facts from git, dotnet, gh,
// the event payload, and the runner. Lookup lists artifacts by exact name (one `gh api` call per gate
// the path rules turned on), which needs `actions: read` and GH_TOKEN on the classify job. A run:
// step has no ACTIONS_RUNTIME_TOKEN, so this never writes an artifact: the workflow's green-key job
// uploads markers after the gated jobs pass, keyed by the green_key output this run writes.
// Any failure (no key, gh missing or refused) is logged and reads as a miss, so the gate runs: a
// ledger problem can cost a rebuild but never skips one. Every line starts with green-key-v1 and
// also goes to GITHUB_STEP_SUMMARY.
// The template pack ships this file and green-key.cs to generated apps (task 531): an app's workflow
// has the ci gate only, so the skill and template gates are a templateRepository region.
// The force trailer is read from the pull request head, not the synthetic merge commit.
#endregion

namespace DevCli.Services;

internal static class GreenKeyLedger
{
  private const string ArtifactJq = ".artifacts[] | {id,expired,created_at,run_id:.workflow_run.id,head_sha:.workflow_run.head_sha}";

  internal static async Task<GreenKeyObservation> ObserveAsync(
    ITerminal terminal,
    string repoRoot,
    WorkflowJobs pathWorkflowJobs,
    CancellationToken cancellationToken)
  {
    string runId = Environment.GetEnvironmentVariable("GITHUB_RUN_ID") ?? "local";
    try
    {
      return await ObserveCoreAsync(terminal, repoRoot, pathWorkflowJobs, runId, cancellationToken);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or Win32Exception)
    {
      Log(terminal, $"{GreenKey.FormatId} error={OneLine(exception.Message)} run={runId}. Every gate runs.");
      return GreenKeyObservation.NoneGreenKeyObservation;
    }
  }

  private static async Task<GreenKeyObservation> ObserveCoreAsync(
    ITerminal terminal,
    string repoRoot,
    WorkflowJobs pathWorkflowJobs,
    string runId,
    CancellationToken cancellationToken)
  {
    string? eventPath = Environment.GetEnvironmentVariable("GITHUB_EVENT_PATH");
    string? eventJson = File.Exists(eventPath) ? await File.ReadAllTextAsync(eventPath, cancellationToken) : null;
    string? repository = Environment.GetEnvironmentVariable("GITHUB_REPOSITORY");
    GreenKeyEventClass greenKeyEventClass = GreenKey.ClassifyEvent(
      Environment.GetEnvironmentVariable("GITHUB_EVENT_NAME"),
      repository,
      GreenKey.ReadPullRequestHead(eventJson, "repo"));

    CommandOutput listedCommandOutput = await Git(repoRoot, "ls-tree", "-r", "HEAD").CaptureAsync(cancellationToken);
    if (!listedCommandOutput.Success)
    {
      Log(terminal, $"{GreenKey.FormatId} error=git-ls-tree-failed run={runId}. Every gate runs.");
      return GreenKeyObservation.NoneGreenKeyObservation;
    }

    IReadOnlyList<GreenKeyEntry> tree = GreenKey.ParseLsTree(listedCommandOutput.Stdout);
    string sdk = await SdkVersionAsync(cancellationToken);
    string runner = GreenKey.RunnerDescription(
      Environment.GetEnvironmentVariable("GREEN_KEY_RUNNER_IMAGE"),
      Environment.GetEnvironmentVariable("RUNNER_ENVIRONMENT"),
      Environment.GetEnvironmentVariable("ImageOS"),
      Environment.GetEnvironmentVariable("ImageVersion"),
      await DpkgStatusHashAsync(cancellationToken));
    string key = GreenKey.Hash(GreenKey.Manifest(sdk, runner, tree));

    string head = GreenKey.ReadPullRequestHead(eventJson, "sha") ?? "HEAD";
    CommandOutput trailersCommandOutput = await Git(repoRoot, "log", "-1", $"--format=%(trailers:key={GreenKey.ForceTrailerKey},valueonly)", head).CaptureAsync(cancellationToken);
    bool force = trailersCommandOutput.Success && GreenKey.IsForceFullRun(trailersCommandOutput.Stdout);

    Log(terminal, $"{GreenKey.FormatId} event={greenKeyEventClass.Reason} candidate={Bool(greenKeyEventClass.Candidate)} force={Bool(force)} key={key} run={runId}");
    Log(terminal, $"{GreenKey.FormatId} sdk={sdk} runner={runner} tree={tree.Count}");

    List<string> hits = [];
    if (greenKeyEventClass.Candidate && !force && !string.IsNullOrWhiteSpace(repository))
    {
      (string Gate, bool Needed)[] gates =
      [
        (GreenKey.GateCi, pathWorkflowJobs.Ci),
#if templateRepository
        (GreenKey.GateSkill, pathWorkflowJobs.Skill),
        (GreenKey.GateTemplate, pathWorkflowJobs.Template),
#endif
      ];
      foreach ((string gate, bool needed) in gates)
      {
        if (!needed)
        {
          Log(terminal, $"{GreenKey.FormatId} gate={gate} lookup=not-needed");
          continue;
        }

        (string lookup, GreenKeyMarker? greenKeyMarker) = await FindAsync(repository, GreenKey.ArtifactName(gate, key), cancellationToken);
        if (greenKeyMarker is null)
        {
          Log(terminal, $"{GreenKey.FormatId} gate={gate} lookup={lookup} earlier=miss. {gate} runs.");
          continue;
        }

        hits.Add(gate);
        Log(terminal, $"{GreenKey.FormatId} gate={gate} lookup={lookup} earlier=hit trusted-run={greenKeyMarker.RunId} trusted-commit={greenKeyMarker.Commit}. {gate} skips; add the trailer `{GreenKey.ForceTrailerKey}: {GreenKey.ForceTrailerValue}` to run it.");
      }
    }

    return new GreenKeyObservation(key, greenKeyEventClass.Candidate, hits);
  }

  private static async Task<(string Lookup, GreenKeyMarker? Marker)> FindAsync(string repository, string name, CancellationToken cancellationToken)
  {
    CommandOutput listedCommandOutput;
    try
    {
      listedCommandOutput = await Gh.Api($"repos/{repository}/actions/artifacts?per_page=100&name={Uri.EscapeDataString(name)}")
        .WithPaginate()
        .WithJq(ArtifactJq)
        .WithNoValidation()
        .CaptureAsync(cancellationToken);
    }
    catch (Win32Exception)
    {
      return ("unavailable", null);
    }

    if (!listedCommandOutput.Success) return ("failed", null);

    return ("ok", GreenKey.SelectMarker(listedCommandOutput.Stdout.Split('\n')));
  }

  private static async Task<string> SdkVersionAsync(CancellationToken cancellationToken)
  {
    try
    {
      CommandOutput versionCommandOutput = await DotNet.WithVersion().WithNoValidation().CaptureAsync(cancellationToken);
      return versionCommandOutput.Success && !string.IsNullOrWhiteSpace(versionCommandOutput.Stdout) ? versionCommandOutput.Stdout.Trim() : "unknown";
    }
    catch (Win32Exception)
    {
      return "unknown";
    }
  }

  private static async Task<string?> DpkgStatusHashAsync(CancellationToken cancellationToken)
  {
    const string statusPath = "/var/lib/dpkg/status";
    if (!File.Exists(statusPath)) return null;

    await using FileStream fileStream = File.OpenRead(statusPath);
    return Convert.ToHexStringLower(await SHA256.HashDataAsync(fileStream, cancellationToken));
  }

  private static ShellBuilder Git(string repoRoot, params string[] arguments) =>
    Shell.Builder("git").WithArguments(arguments).WithWorkingDirectory(repoRoot).WithNoValidation();

  private static void Log(ITerminal terminal, string line)
  {
    terminal.WriteLine(line);
    string? summary = Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY");
    if (!string.IsNullOrWhiteSpace(summary)) File.AppendAllText(summary, $"`{line}`\n\n");
  }

  private static string Bool(bool value) => value ? "true" : "false";

  private static string OneLine(string value) => value.Replace('\r', ' ').Replace('\n', ' ');
}
