#region Purpose
// Template smoke: co-located test, Jaribu aggregator and generated test-suite assertions.
#endregion
#region Design
// Task 135: AssertCoLocatedTestFilesSurviveGeneration (tier 1, cheap) + AssertCoLocatedTestFilesRunAsync
// (tier 2, authoritative `dotnet run`) regression-test the co-located Jaribu runfile JARIBU_MULTI
// template-safety escape (cnd:noEmit) for generated apps - the ordinary solution build never touches
// these files (they compile into no layer project by design), so without this pair the gate would be
// silently blind to a regression here.
// Task 528: AssertFamilyTestArtifacts (tier 1) checks FamilyTestArtifacts - flag-owned test projects
// and files absent when a family is excluded, present when it is not.
// Task 136 / 226 / 228: AssertJaribuFamilyAggregatorsAsync (tier 3) bare `dotnet test -c Release`
// from each family aggregator project dir. Gate is exit 0, failed == 0, total > 0, and
// total == succeeded + skipped. Unparsable MTP summary fails (silent zero-discovery).
// Tiers 2-3 set TIMEWARP_TEST_PORT_BASE so generated-app in-proc hosts do not collide with
// monorepo `dev test` (task 245). Task 330: the value is InProcTestPorts' derived base for the
// generated app's own path (what its tests would pick unset), bumped one slot if it equals this
// checkout's base. The old fixed 17000 collided when two worktrees ran template-smoke at once.
// Aggregators are not in .slnx, so the solution build is also blind to multi-mode compile.
// Task 375: AssertGeneratedAppTestSuitesAsync runs every other generated test project (aspire-tests,
// integration, Playwright, pure suites) under the tier-3 gate. Opt-in (`--app-tests`): the suites
// need Docker and minutes per variant, so CI runs them nightly, not per PR.
// AssertCoLocatedTestFilesSurviveGeneration fails when a flag-off family's file shipped.
// AssertJaribuFamilyAggregatorsAsync fails when a flag-off aggregator directory shipped,
// because that project would reference family projects the template removed.
#endregion

namespace DevCli.Services;

using static DevCli.Services.TemplateSmokeTestTables;

internal sealed class TemplateSmokeTestRuns
{
  private readonly ITerminal Terminal;
  private readonly string RepoRoot;

  public TemplateSmokeTestRuns(ITerminal terminal, string repoRoot)
  {
    Terminal = terminal;
    RepoRoot = repoRoot;
  }

  public bool AssertCoLocatedTestFilesSurviveGeneration(string outputDir, IReadOnlyCollection<string> excludedFamilies)
  {
    bool ok = true;

    foreach ((string family, string relativePath) in CoLocatedTestFiles)
    {
      string generatedPath = Path.Combine(outputDir, relativePath.Replace('/', Path.DirectorySeparatorChar));

      if (excludedFamilies.Contains(family))
      {
        if (File.Exists(generatedPath))
        {
          Terminal.WriteErrorLine(
            $"{relativePath}: shipped despite --{family} false — template family exclude no longer covers it.".Red());
          ok = false;
        }

        continue;
      }

      if (!File.Exists(generatedPath))
      {
        Terminal.WriteErrorLine($"Co-located test file missing after generation: {relativePath}".Red());
        ok = false;
        continue;
      }

      string text = File.ReadAllText(generatedPath).Replace("\r\n", "\n", StringComparison.Ordinal);
      foreach (string guardLine in JaribuMultiGuardLines)
      {
        if (!text.Contains(guardLine, StringComparison.Ordinal))
        {
          Terminal.WriteErrorLine(
            $"{relativePath}: generated output lost '{guardLine}' — JARIBU_MULTI template-safety guard did not survive dotnet-new generation (M1 regression).".Red());
          ok = false;
        }
      }
    }

    if (ok)
      Terminal.WriteLine("Co-located Jaribu JARIBU_MULTI guard survived generation (tier 1).");

    return ok;
  }

  public bool AssertFamilyTestArtifacts(string outputDir, IReadOnlyCollection<string> excludedFamilies)
  {
    bool ok = true;

    foreach ((string[] requiredFamilies, string relativePath) in FamilyTestArtifacts)
    {
      string generatedPath = Path.Combine(outputDir, relativePath.Replace('/', Path.DirectorySeparatorChar));
      bool exists = File.Exists(generatedPath) || Directory.Exists(generatedPath);
      string[] missingRequiredFamilies = [.. requiredFamilies.Where(excludedFamilies.Contains)];

      if (missingRequiredFamilies.Length > 0 && exists)
      {
        string flags = string.Join(", ", missingRequiredFamilies.Select(family => $"--{family} false"));
        Terminal.WriteErrorLine(
          $"{relativePath}: generated despite {flags} — template family exclude no longer covers it.".Red());
        ok = false;
      }
      else if (missingRequiredFamilies.Length == 0 && !exists)
      {
        Terminal.WriteErrorLine(
          $"Family test artifact missing after generation: {relativePath} (renamed? update FamilyTestArtifacts).".Red());
        ok = false;
      }
    }

    if (ok)
      Terminal.WriteLine("Flag-owned test artifacts match the excluded families (tier 1).");

    return ok;
  }

  private string TemplateSmokeInProcTestPortBase(string outputDir)
  {
    int repoBase = InProcTestPorts.DeriveBase(RepoRoot);
    int smokeBase = InProcTestPorts.DeriveBase(outputDir);
    if (smokeBase == repoBase)
      smokeBase = InProcTestPorts.NextDerivedBase(smokeBase);

    return smokeBase.ToString(System.Globalization.CultureInfo.InvariantCulture);
  }

  public async Task<bool> AssertCoLocatedTestFilesRunAsync(
    string outputDir,
    IReadOnlyCollection<string> excludedFamilies,
    CancellationToken cancellationToken)
  {
    bool ok = true;

    foreach ((string family, string relativePath) in CoLocatedTestFiles)
    {
      if (excludedFamilies.Contains(family))
        continue;

      string generatedPath = Path.Combine(outputDir, relativePath.Replace('/', Path.DirectorySeparatorChar));
      if (!File.Exists(generatedPath))
        continue;

      Terminal.WriteLine($"Running generated co-located test standalone: {relativePath}...");

      CommandOutput resultCommandOutput = await DotNet.Run()
        .WithTarget(RunTarget.File(generatedPath))
        .WithWorkingDirectory(outputDir)
        .WithEnvironmentVariable(InProcTestPorts.EnvironmentVariableName, TemplateSmokeInProcTestPortBase(outputDir))
        .WithNoValidation()
        .CaptureAsync(cancellationToken);

      string plain = JaribuOutputParser.StripAnsi(resultCommandOutput.Combined);
      bool parsed = JaribuOutputParser.TryParseJaribuGrandTotal(plain, out int total, out int passed);

      if (!resultCommandOutput.Success || !parsed || total == 0 || passed != total)
      {
        Terminal.WriteErrorLine(
          $"{relativePath}: generated co-located test did not pass standalone (exit {resultCommandOutput.ExitCode}).".Red());
        Terminal.WriteErrorLine(resultCommandOutput.Combined);
        ok = false;
        continue;
      }

      Terminal.WriteLine($"{relativePath}: {passed}/{total} passed standalone.".Green());
    }

    return ok;
  }

  public async Task<bool> AssertJaribuFamilyAggregatorsAsync(
    string outputDir,
    IReadOnlyCollection<string> excludedFamilies,
    CancellationToken cancellationToken)
  {
    bool ok = true;

    foreach ((string[] requiredFamilies, string relativeProjectDir) in JaribuFamilyAggregators)
    {
      string projectDir = Path.Combine(outputDir, relativeProjectDir.Replace('/', Path.DirectorySeparatorChar));
      string csprojName = Path.GetFileName(relativeProjectDir) + ".csproj";
      string csprojPath = Path.Combine(projectDir, csprojName);

      string[] missingRequiredFamilies = requiredFamilies.Where(excludedFamilies.Contains).ToArray();
      if (missingRequiredFamilies.Length > 0)
      {
        string flags = string.Join(", ", missingRequiredFamilies.Select(family => $"--{family} false"));
        if (Directory.Exists(projectDir))
        {
          Terminal.WriteErrorLine(
            $"{relativeProjectDir}: generated despite {flags} — template family exclude no longer covers it.".Red());
          ok = false;
        }
        else
        {
          Terminal.WriteLine($"{relativeProjectDir}: correctly excluded ({flags}).");
        }

        continue;
      }

      if (!Directory.Exists(projectDir) || !File.Exists(csprojPath))
      {
        Terminal.WriteErrorLine(
          $"Jaribu family aggregator missing after generation: {relativeProjectDir}/{csprojName}".Red());
        ok = false;
        continue;
      }

      Terminal.WriteLine(
        $"Running generated Jaribu aggregator (MTP bare dotnet test): {relativeProjectDir}...");

      CommandOutput resultCommandOutput = await DotNet.Test()
        .WithConfiguration("Release")
        .WithWorkingDirectory(projectDir)
        .WithEnvironmentVariable(InProcTestPorts.EnvironmentVariableName, TemplateSmokeInProcTestPortBase(outputDir))
        .WithNoValidation()
        .CaptureAsync(cancellationToken);

      string plain = JaribuOutputParser.StripAnsi(resultCommandOutput.Combined);
      bool parsed = JaribuAggregatorSummaryGate.TryParseMtpSummary(plain, out MtpSummary mtpSummary);
      AggregatorSummaryDecision aggregatorSummaryDecision = JaribuAggregatorSummaryGate.Decide(
        parsed ? mtpSummary : null);

      if (!resultCommandOutput.Success)
      {
        Terminal.WriteErrorLine(
          $"{relativeProjectDir}: aggregator did not exit 0 (exit {resultCommandOutput.ExitCode}).".Red());
        Terminal.WriteErrorLine(resultCommandOutput.Combined);
        ok = false;
        continue;
      }

      if (!aggregatorSummaryDecision.Passed)
      {
        string parsedBits = parsed
          ? $"parsed total={mtpSummary.Total}, succeeded={mtpSummary.Succeeded}, failed={mtpSummary.Failed}, skipped={mtpSummary.Skipped}"
          : "unparsable summary";
        Terminal.WriteErrorLine(
          $"{relativeProjectDir}: {aggregatorSummaryDecision.Message} (exit {resultCommandOutput.ExitCode}; {parsedBits}).".Red());
        Terminal.WriteErrorLine(resultCommandOutput.Combined);
        ok = false;
        continue;
      }

      Terminal.WriteLine(
        $"{relativeProjectDir}: MTP summary total={mtpSummary.Total} succeeded={mtpSummary.Succeeded} skipped={mtpSummary.Skipped}.");
      Terminal.WriteLine($"{relativeProjectDir}: {mtpSummary.Succeeded}/{mtpSummary.Total} succeeded via MTP.".Green());
    }

    return ok;
  }

  public async Task<bool> AssertGeneratedAppTestSuitesAsync(string outputDir, CancellationToken cancellationToken)
  {
    HashSet<string> aggregatorDirs = [.. JaribuFamilyAggregators
      .Select(aggregator => Path.GetFullPath(Path.Combine(outputDir, aggregator.RelativeProjectDir)))];

    string testsDir = Path.Combine(outputDir, "tests");
    string[] projects = Directory.Exists(testsDir)
      ? [.. Directory
          .GetFiles(testsDir, "*.csproj", SearchOption.AllDirectories)
          .Where(project => !TemplateSmokePaths.IsBinObjOrArtifacts(outputDir, project)
                         && !aggregatorDirs.Contains(Path.GetDirectoryName(Path.GetFullPath(project))!)
                         && !File.ReadAllText(project).Contains("<IsTestProject>false</IsTestProject>", StringComparison.Ordinal))
          .Order(StringComparer.Ordinal)]
      : [];

    if (projects.Length == 0)
    {
      Terminal.WriteErrorLine($"No generated test projects found under {testsDir}.".Red());
      return false;
    }

    List<string> failed = [];
    foreach (string project in projects)
    {
      string projectDir = Path.GetDirectoryName(project)!;
      string relativeProjectDir = Path.GetRelativePath(outputDir, projectDir).Replace('\\', '/');
      Terminal.WriteLine($"Running generated test project (MTP bare dotnet test): {relativeProjectDir}...");

      var stopwatch = System.Diagnostics.Stopwatch.StartNew();
      CommandOutput resultCommandOutput = await DotNet.Test()
        .WithConfiguration("Release")
        .WithWorkingDirectory(projectDir)
        .WithEnvironmentVariable(InProcTestPorts.EnvironmentVariableName, TemplateSmokeInProcTestPortBase(outputDir))
        .WithNoValidation()
        .CaptureAsync(cancellationToken);
      string elapsed = stopwatch.Elapsed.TotalSeconds.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "s";

      string plain = JaribuOutputParser.StripAnsi(resultCommandOutput.Combined);
      bool parsed = JaribuAggregatorSummaryGate.TryParseMtpSummary(plain, out MtpSummary mtpSummary);
      AggregatorSummaryDecision aggregatorSummaryDecision = JaribuAggregatorSummaryGate.Decide(parsed ? mtpSummary : null);

      if (!resultCommandOutput.Success || !aggregatorSummaryDecision.Passed)
      {
        string reason = !resultCommandOutput.Success ? $"exit {resultCommandOutput.ExitCode}" : aggregatorSummaryDecision.Message;
        Terminal.WriteErrorLine($"{relativeProjectDir}: FAILED in {elapsed} ({reason}).".Red());
        Terminal.WriteErrorLine(resultCommandOutput.Combined);
        failed.Add(relativeProjectDir);
        continue;
      }

      Terminal.WriteLine($"{relativeProjectDir}: {mtpSummary.Succeeded}/{mtpSummary.Total} succeeded in {elapsed}.".Green());
    }

    if (failed.Count > 0)
    {
      Terminal.WriteErrorLine(
        $"{failed.Count} of {projects.Length} generated test projects failed: {string.Join(", ", failed)}".Red());
      return false;
    }

    Terminal.WriteLine($"All {projects.Length} generated test projects passed.".Green());
    return true;
  }
}
