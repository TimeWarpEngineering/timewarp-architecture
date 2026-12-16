#region Purpose
// The template repository's own `dev workflow` paths: the path-gated classify outputs (with the
// master Packages-* decision and the attestation check), the generated-files check, and the
// platform pin check.
#endregion
#region Design
// Template-only (task 530). .template.config/template.json excludes this file from generated apps,
// and WorkflowCommand reaches it only inside templateRepository regions. The generated app's
// workflow keeps clean -> build -> test -> publish all and a classify that writes ci alone.
//
// Release mode is WorkflowTemplateRelease (workflow-template-release.cs), and the master pack,
// pack-only, and carry-forward are WorkflowTemplatePackages (workflow-template-packages.cs), both
// task 533. The packable set is IPackableProjectService (ArchitecturePackableProjectService): no
// project list here.
//
// Classify writes these outputs:
//   ci        PullRequestBuildClassifier.RequiresBuild (TimeWarp.Nuru.DevCli) with this repo's
//             additions in .timewarp/dev.jsonc pullRequestBuild, over the same changed paths. A
//             push applies the pull request rule to its own diff (DecideAsync builds for every
//             event but pull_request), so a skills-only push skips ci-group as a skills-only pull
//             request does. An unreadable dev.jsonc on a push builds.
//   skill     WorkflowPathClasses.IsSkillPath over the changed paths (gates skill-lint).
//   template  WorkflowPathClasses.IsTemplatePath over the changed paths (gates template-smoke).
//   ci_legs   WorkflowPathClasses.ClassifyCiLegs (task 534): the JSON list of ci-group matrix legs.
//             ci (fast) always; ci (integration) and ci (publish) unless a pull request changed
//             only fast-only dev CLI paths and non-build paths. Every other event runs every leg.
//   ci_marker true only when ci is on and every leg runs: workflow.yml uploads the ci green-key
//             marker only then, so a pull request that skipped a leg cannot let the master push
//             skip ci-group. The writer passed to GreenKey.OutputLines counts ci only then too.
//   packages, pack, carry_run, pack_check  ReleasePackages.OutputLines (services/release-packages.cs):
//             whether this run publishes Packages-*, whether pack-only runs (ci-group off), the
//             earlier run pack-only carries forward (WorkflowTemplatePackages.FindCarryRunAsync), and
//             whether ci (publish) packs and verifies the 12 packages (a staging run, or a diff with a
//             WorkflowPathClasses.IsPackageSetPath path; task 618).
// Attestation: classify verifies the ganda-audit note on HEAD's tree once per run (RunAttestationAsync,
// the DevCli AttestationVerifyRunner). Mode: --attestation, then dev.jsonc attestation.mode, else warn.
// Warn prints an advisory; require fails classify, so ci fails. Release mode calls the same method
// with require as the default.
// Green key (services/green-key.cs, services/green-key-ledger.cs): classify then turns off each of
// ci, skill, and template whose gate already passed on this tree, and writes green_key and
// green_key_writer (a candidate with a key and a gate left on) for workflow.yml's green-key job,
// which uploads the markers.
// A pull request takes the classifier's base...head diff (the job checks out full history). A push
// fetches its before and after commits when missing (--depth=1 only on a shallow checkout, so a
// local full clone never turns shallow) and diffs their trees. Any diff that cannot be read
// (new branch, force push, failed fetch, local run) turns every job on.
//
// Generated files: `dev regenerate-generated` rewrites the feature filename grammar outputs, the
// ingress prefix golden and the class-model golden, and goldens/ingress, goldens/domain-model plus
// the four grammar outputs must show no diff and no untracked file. A hand-edited output, or a
// grammar JSON, contract or class-model change that skipped regenerate, fails here.
#endregion

namespace DevCli.Commands;

internal sealed class WorkflowTemplateRepository
{
  private const string BuildConfigFile = ".timewarp/dev.jsonc";
  private const string IngressGoldenDirectory = "goldens/ingress";

  private readonly ITerminal Terminal;
  private readonly string RepoRoot;
  private readonly CancellationToken CancellationToken;

  public WorkflowTemplateRepository(ITerminal terminal, string repoRoot, CancellationToken cancellationToken)
  {
    Terminal = terminal;
    RepoRoot = repoRoot;
    CancellationToken = cancellationToken;
  }

  public async Task ClassifyAsync(PullRequestBuildDecision pullRequestBuildDecision, string? attestationMode)
  {
    IReadOnlyList<string>? changed = await ReadChangedPathsAsync(pullRequestBuildDecision);
    if (changed is null)
    {
      Terminal.WriteLine("Changed paths unknown. Every path-gated job runs.");
    }
    else
    {
      Terminal.WriteLine($"Changed paths ({changed.Count}):");
      foreach (string path in changed) Terminal.WriteLine($"  {path}");
    }

    (bool configRead, PullRequestBuildConfig? pullRequestBuildConfig) = changed is null ? (true, null) : await ReadBuildConfigAsync();
    WorkflowJobs pathWorkflowJobs = WorkflowPathClasses.Classify(
      changed,
      paths => !configRead || PullRequestBuildClassifier.RequiresBuild(paths, pullRequestBuildConfig));
    bool pullRequest = Environment.GetEnvironmentVariable("GITHUB_EVENT_NAME") == PullRequestBuildClassifier.PullRequestEventName;
    CiLegs ciLegs = WorkflowPathClasses.ClassifyCiLegs(
      changed,
      pullRequest,
      paths => !configRead || PullRequestBuildClassifier.RequiresBuild(paths, pullRequestBuildConfig));
    GreenKeyObservation greenKeyObservation = await GreenKeyLedger.ObserveAsync(Terminal, RepoRoot, pathWorkflowJobs, CancellationToken);
    WorkflowJobs workflowJobs = GreenKey.ApplyHits(pathWorkflowJobs, greenKeyObservation.HitGates);
    if (workflowJobs.Ci && !ciLegs.Full) Terminal.WriteLine($"ci-group legs: {string.Join(", ", ciLegs.Names)} (no ci green-key marker).");

    bool stages = ReleasePackages.StagesPackages(Environment.GetEnvironmentVariable("GITHUB_EVENT_NAME"), Environment.GetEnvironmentVariable("GITHUB_REF"));
    long? carryRun = stages && !workflowJobs.Ci ? await WorkflowTemplatePackages.FindCarryRunAsync(Terminal, RepoRoot, greenKeyObservation.Key, CancellationToken) : null;

    string? mode = attestationMode ?? await ReadAttestationModeAsync();
    if (!await RunAttestationAsync(Terminal, RepoRoot, mode, AttestationConfigResolver.DefaultPrAttestationMode, CancellationToken))
    {
      Terminal.WriteErrorLine("\nPipeline FAILED — attestation required (mode=require) and not valid".Red());
      Environment.ExitCode = 1;
      return;
    }

    await WorkflowCommand.WriteOutputsAsync(
      Terminal,
      [
        $"ci={WorkflowCommand.Bool(workflowJobs.Ci)}",
        $"skill={WorkflowCommand.Bool(workflowJobs.Skill)}",
        $"template={WorkflowCommand.Bool(workflowJobs.Template)}",
        .. ciLegs.OutputLines(workflowJobs.Ci),
        .. GreenKey.OutputLines(greenKeyObservation, workflowJobs with { Ci = workflowJobs.Ci && ciLegs.Full }),
        .. ReleasePackages.OutputLines(stages, workflowJobs.Ci, carryRun, WorkflowPathClasses.ChecksPackageSet(changed)),
      ],
      CancellationToken);
  }

  internal static async Task<bool> RunAttestationAsync(ITerminal terminal, string repoRoot, string? rawMode, AttestationMode whenUnsetAttestationMode, CancellationToken cancellationToken)
  {
    AttestationModeResolution attestationModeResolution = AttestationConfigResolver.ResolveMode(rawMode);
    AttestationMode attestationMode = AttestationConfigResolver.EffectiveMode(attestationModeResolution, whenUnsetAttestationMode);
    if (attestationModeResolution.UnrecognizedValue is not null)
    {
      terminal.WriteLine($"Warning: unrecognized attestation mode '{attestationModeResolution.UnrecognizedValue}', treated as {whenUnsetAttestationMode.ToString().ToLowerInvariant()}. Valid: off, warn, require.".Yellow());
    }

    if (attestationMode == AttestationMode.Off)
    {
      terminal.WriteLine("Attestation skipped (mode=off).");
      return true;
    }

    AttestationVerifyOutcome attestationVerifyOutcome;
    try
    {
      attestationVerifyOutcome = await AttestationVerifyRunner.VerifyAsync(repoRoot, "HEAD", keyOverride: null, cancellationToken);
    }
    catch (InvalidOperationException invalidOperationException)
    {
      terminal.WriteErrorLine(invalidOperationException.Message.Red());
      return attestationMode != AttestationMode.Require;
    }

    string message = AttestationVerifyRunner.Describe(attestationVerifyOutcome);
    if (attestationVerifyOutcome.AttestationVerificationStatus == AttestationVerificationStatus.Valid)
    {
      terminal.WriteLine(message.Green());
      return true;
    }

    if (attestationMode == AttestationMode.Require)
    {
      terminal.WriteErrorLine($"Attestation required (mode=require): {message}".Red());
      return false;
    }

    terminal.WriteLine($"Attestation advisory (mode=warn, not enforced): {message}".Yellow());
    terminal.WriteLine("Set attestation.mode to require in .timewarp/dev.jsonc, or pass --attestation require, to enforce it.".Yellow());
    return true;
  }

  public async Task<bool> VerifyGeneratedFilesAsync()
  {
    if (!await WorkflowCommand.RunStepAsync(Terminal, "Regenerate generated files", new RegenerateGeneratedCommand.Handler(Terminal).Handle(new RegenerateGeneratedCommand(), CancellationToken))) return false;

    string[] paths = [IngressGoldenDirectory, GeneratedDomainModels.GoldenRelativeDirectory, .. FeatureFilenameGrammarGenerator.OutputRelativePaths];
    CommandOutput diffCommandOutput = await GitCommand(["diff", "--exit-code", "--", .. paths]).PassthroughAsync(CancellationToken);
    CommandOutput statusCommandOutput = await GitCommand(["status", "--porcelain", "--", .. paths]).CaptureAsync(CancellationToken);
    if (diffCommandOutput.Success && statusCommandOutput.Success && string.IsNullOrWhiteSpace(statusCommandOutput.Stdout)) return true;

    Terminal.WriteErrorLine($"Generated files changed after regenerate-generated ({string.Join(", ", paths)}). Run `dev regenerate-generated` and commit the result.".Red());
    if (!string.IsNullOrWhiteSpace(statusCommandOutput.Stdout)) Terminal.WriteErrorLine(statusCommandOutput.Stdout);
    Terminal.WriteErrorLine("\nPipeline FAILED — Generated files check failed".Red());
    Environment.ExitCode = 1;
    return false;
  }

  public bool VerifyPlatformPins()
  {
    if (PlatformPinRules.Report(Terminal, Path.Combine(RepoRoot, PlatformPinRules.PackagesPropsFileName), PropsVersionReader.Read(RepoRoot))) return true;

    Terminal.WriteErrorLine("\nPipeline FAILED — Platform pins check failed".Red());
    Environment.ExitCode = 1;
    return false;
  }

  private async Task<string?> ReadAttestationModeAsync()
  {
    string path = Path.Combine(RepoRoot, BuildConfigFile);
    if (!File.Exists(path)) return null;

    try
    {
      return RepoConfigService.Parse(await File.ReadAllTextAsync(path, CancellationToken)).AttestationConfig?.Mode;
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
    {
      Terminal.WriteErrorLine($"{BuildConfigFile} could not be read ({exception.Message}). Attestation uses its default.");
      return null;
    }
  }

  private async Task<(bool Read, PullRequestBuildConfig? Config)> ReadBuildConfigAsync()
  {
    string path = Path.Combine(RepoRoot, BuildConfigFile);
    if (!File.Exists(path)) return (true, null);

    try
    {
      return (true, RepoConfigService.Parse(await File.ReadAllTextAsync(path, CancellationToken)).PullRequestBuildConfig);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
    {
      Terminal.WriteErrorLine($"{BuildConfigFile} could not be read ({exception.Message}). ci runs.");
      return (false, null);
    }
  }

  private async Task<IReadOnlyList<string>?> ReadChangedPathsAsync(PullRequestBuildDecision pullRequestBuildDecision)
  {
    string? eventName = Environment.GetEnvironmentVariable("GITHUB_EVENT_NAME");
    if (eventName == PullRequestBuildClassifier.PullRequestEventName)
    {
      return !pullRequestBuildDecision.RequiresBuild || pullRequestBuildDecision.ChangedPaths.Count > 0 ? pullRequestBuildDecision.ChangedPaths : null;
    }

    if (eventName != "push") return null;

    string? eventPath = Environment.GetEnvironmentVariable("GITHUB_EVENT_PATH");
    string? json = File.Exists(eventPath) ? await File.ReadAllTextAsync(eventPath, CancellationToken) : null;
    if (!WorkflowPathClasses.TryReadPushShas(json, out string before, out string after)) return null;

    if (!await HasCommitsAsync(before, after))
    {
      CommandOutput shallowCommandOutput = await GitCommand("rev-parse", "--is-shallow-repository").CaptureAsync(CancellationToken);
      string[] fetch = shallowCommandOutput.Stdout.Trim() == "true"
        ? ["fetch", "--no-tags", "--depth=1", "origin", before, after]
        : ["fetch", "--no-tags", "origin", before, after];
      if (!(await GitCommand(fetch).CaptureAsync(CancellationToken)).Success) return null;
    }

    CommandOutput diffCommandOutput = await GitCommand("diff", "--name-only", before, after).CaptureAsync(CancellationToken);
    if (!diffCommandOutput.Success) return null;

    return diffCommandOutput.Stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
  }

  private async Task<bool> HasCommitsAsync(params string[] shas)
  {
    foreach (string sha in shas)
    {
      if (!(await GitCommand("cat-file", "-e", sha + "^{commit}").CaptureAsync(CancellationToken)).Success) return false;
    }

    return true;
  }

  private ShellBuilder GitCommand(params string[] arguments) =>
    Shell.Builder("git").WithArguments(arguments).WithWorkingDirectory(RepoRoot).WithNoValidation();
}
