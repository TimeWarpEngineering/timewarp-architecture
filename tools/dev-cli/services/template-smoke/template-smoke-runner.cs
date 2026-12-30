#region Purpose
// Orchestrates dev template-smoke: pack, install, per-variant generate/build/test tiers, ingress-port and UserSecretsId checks.
#endregion
#region Design
// Smoke-only orchestration: platform namespace-literal scan, pack platform packages + template at
// 2.0.0-smoke, local feed NuGet.config, CPM pin rewrite, and package-mode checks (no vendored trees /
// removed symbols). Shared rewrite asserts and the generate/restore/build skeleton live in
// the types TemplateSmokeHarness composes (task 131-003 / F-007).
// Task 135: Full smoke runs co-located-Jaribu tiers per matrix entry - tier 1
// (AssertCoLocatedTestFilesSurviveGeneration, inside afterGenerateAsync, before restore/build) and
// tier 2 (AssertCoLocatedTestFilesRunAsync, after the solution build succeeds). Both are necessary:
// the ordinary solution build never compiles these files (they're a registered-unrouted "tests"
// grammar suffix - feature-filename-grammar.json - that claims no layer project's Compile glob by
// design), so without this pair a regression to the JARIBU_MULTI cnd:noEmit escape would ship silently.
// Task 136: tier 3 (AssertJaribuFamilyAggregatorsAsync) after tier 2 - bare `dotnet test -c Release`
// from each generated family aggregator dir; the count discovered per family tracks however many
// co-located Jaribu runfiles exist there at generation time (do not hardcode a tally here - it drifts
// as tests are added). Aggregators are also not in .slnx, so solution build is blind to multi-mode
// compile + MTP discovery.
// Task 240: after the generated solution build, AssertInitializerImportGraphResolves walks
// web.spa.lib.module.js static `_content` imports against the NuGet cache (no server).
// Task 288: every matrix entry asserts the AppHost's committed deploy parameters carry the app's
// kebab name, and a generate-only Contoso.Shop proves the dotted-name -> contoso-shop derivation
// without paying for another restore/build.
// Matrix names have no separators, so the kebab name the loop asserts, name.ToLowerInvariant, is the
// lower-cased name.
// Task 373: a web-off entry skips AssertMockAuthFailClosedSurfaces.
// Task 513: the generate-only Contoso.Shop output also takes a configuration-only rebrand
// (TemplateSmokeBrandSurfaces) and fails on any template brand left in its brand surfaces.
// Task 722: PRs and pushes build SmokeDefault and SmokeNoPostgres with one pack, install and
// package folder. The extra app stops after its solution build to keep the PR gate short.
// Explicit --variant, --matrix and --app-tests runs keep all tiers for each selected app.
// Nightly runs `--matrix --app-tests`. Local default matches the PR gate. Pass --matrix when a change touches
// `#if flag` regions or template.json symbols. --app-tests adds AssertGeneratedAppTestSuitesAsync per
// variant (needs Docker). The loop runs every selected variant even after one fails and reports them
// together, so one nightly names every broken flag.
// Task 528: --variant <name> runs one matrix entry, so a change aimed at one combination is proved
// locally without paying for every variant. An unknown name fails before packing.
// Task 530: every variant asserts the dev CLI shipped. Full smoke runs it from its runfile
// after the solution build: `--help` lists the app commands, then `dev build` passes.
// Task 531: every variant asserts the app's CI workflow and setup-ci shipped (after generate).
// HasFlagOff is true when the extra arguments set that template flag to false.
// Task 564: after packing, RunWithRunPackageFolderAsync points NUGET_PACKAGES at the run's own folder
// (TemplateSmokePackageCache) for every generation, restore, build, and test the run starts, then
// restores the previous values and clears the run's smoke entries, even when a variant fails.
// Stop dotnet tool discovery at SmokeRoot so a generated app cannot inherit the repo's dotnet-ef.
// Task 583: it also writes the root = true .editorconfig boundary at SmokeRoot.
// The template installs into, and generates from, the run's own hive (artifacts/template-smoke/cli-home).
// Task 619, 621: before the CPM pin rewrite to the smoke version, each generated app's platform pins must
// be the literal <Version> from source/Directory.Build.props that the template pack stamped, with no
// version-read property left, so the rewrite cannot hide a missing stamp.
// Task 622: before generating, every template <UserSecretsId> must be in template.json guids. Each
// generation (Contoso.Shop and every variant) must have UserSecretsId values that are not the
// template's (TemplateSmokeUserSecretsIds), and the run fails when two generations share one.
#endregion

namespace DevCli.Services;

using static DevCli.Services.TemplateSmokeMatrix;

internal sealed class TemplateSmokeRunner
{
  private readonly ITerminal Terminal;
  private bool Matrix;
  private bool AppTests;
  private CancellationToken CancellationToken;
  private string RepoRoot = null!;
  private string SmokeRoot = null!;
  private string PackagesDir = null!;
  private string WorkDir = null!;
  private string? SourceVersion;
  private TemplateSmokeHarness TemplateSmokeHarness = null!;
  private TemplateSmokePackaging TemplateSmokePackaging = null!;
  private TemplateSmokeGeneratedAppChecks TemplateSmokeGeneratedAppChecks = null!;
  private readonly List<int> IngressPorts = [];
  private readonly List<IReadOnlyList<string>> UserSecretsIdsPerGeneration = [];

  public TemplateSmokeRunner(ITerminal terminal)
  {
    Terminal = terminal;
  }

  public async Task RunAsync(bool matrix, string? variant, bool appTests, CancellationToken cancellationToken)
  {
    Matrix = matrix;
    AppTests = appTests;
    CancellationToken = cancellationToken;

    if (!FindRepoRoot()) return;

    (string Name, string[] ExtraArgs, string[] ExcludedFamilies)[] variants = SelectVariants(variant);
    if (variants.Length == 0)
    {
      Terminal.WriteErrorLine(
        $"Unknown --variant '{variant}'. Known: {string.Join(", ", SmokeMatrix.Select(v => v.Name))}".Red());
      Environment.ExitCode = 1;
      return;
    }

    SourceVersion = PropsVersionReader.Read(RepoRoot);
    SmokeRoot = Path.Combine(RepoRoot, "artifacts", "template-smoke");
    PackagesDir = Path.Combine(SmokeRoot, "packages");
    WorkDir = Path.Combine(SmokeRoot, "work");
    TemplateSmokeHarness = new TemplateSmokeHarness(Terminal, RepoRoot);
    TemplateSmokePackaging = new TemplateSmokePackaging(Terminal, RepoRoot, PackagesDir, WorkDir, Path.Combine(SmokeRoot, "cli-home"), TemplateSmokeHarness.TemplateSmokeArchitectureSuffixes);
    TemplateSmokeGeneratedAppChecks = new TemplateSmokeGeneratedAppChecks(Terminal, TemplateSmokeHarness.TemplateSmokePlatformPins);

    Terminal.WriteLine($"\nTemplate smoke — work root: {SmokeRoot}\n".Cyan());

    if (!TemplateSmokeHarness.TemplateSmokePlatformPins.AssertNoUnsafePlatformNamespaceLiterals()) return;
    if (!TemplateSmokePackaging.AssertRemovedPackageSymbolsGoneFromTemplateConfig()) return;
    if (!await TemplateSmokePackaging.PackPlatformPackagesAsync(CancellationToken)) return;
    if (!await TemplateSmokePackaging.PackTemplateAsync(CancellationToken)) return;
    if (!await TemplateSmokePackaging.InstallTemplateAsync(CancellationToken)) return;

    await RunWithRunPackageFolderAsync(variants, variant);
  }

  private async Task RunWithRunPackageFolderAsync(
    (string Name, string[] ExtraArgs, string[] ExcludedFamilies)[] variants,
    string? variant)
  {
    string? previousPackages = Environment.GetEnvironmentVariable(TemplateSmokePackageCache.PackagesVariable);
    string? previousFallback = Environment.GetEnvironmentVariable(TemplateSmokePackageCache.FallbackPackagesVariable);
    string userFolder = TemplateSmokePackageCache.UserFolder(
      previousPackages,
      Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
    string runFolder = TemplateSmokePackageCache.RunFolder(SmokeRoot);

    RemoveSmokeEntries(userFolder);
    RemoveSmokeEntries(runFolder);
    Directory.CreateDirectory(runFolder);
    TemplateSmokePackageCache.WriteEditorConfigBoundary(SmokeRoot);
    Directory.CreateDirectory(Path.Combine(SmokeRoot, ".config"));
    File.WriteAllText(Path.Combine(SmokeRoot, ".config/dotnet-tools.json"),
      """{"version":1,"isRoot":true,"tools":{}}""");
    foreach ((string key, string value) in TemplateSmokePackageCache.ProcessEnvironment(runFolder, userFolder))
      Environment.SetEnvironmentVariable(key, value);

    Terminal.WriteLine($"NuGet packages folder: {runFolder} (fallback {userFolder}).");

    try
    {
      await RunVariantsAsync(variants, variant);
    }
    finally
    {
      Environment.SetEnvironmentVariable(TemplateSmokePackageCache.PackagesVariable, previousPackages);
      Environment.SetEnvironmentVariable(TemplateSmokePackageCache.FallbackPackagesVariable, previousFallback);
      RemoveSmokeEntries(runFolder);
    }
  }

  private void RemoveSmokeEntries(string packagesFolder)
  {
    foreach (string packageId in TemplateSmokePackageCache.RemoveVersionEntries(packagesFolder, SmokePackageVersion))
      Terminal.WriteLine($"  removed {packageId}/{SmokePackageVersion} from {packagesFolder}");
  }

  private async Task RunVariantsAsync(
    (string Name, string[] ExtraArgs, string[] ExcludedFamilies)[] variants,
    string? variant)
  {
    if (!await AssertDottedNameKebabsAsync()) return;

    Terminal.WriteLine(
      $"Variants: {string.Join(", ", variants.Select(v => v.Name))}" +
      (Matrix || variant is not null ? "" : " (--matrix adds the remaining flag-off variants and the multi-flag shapes)") +
      (AppTests ? "; generated-app test projects included" : ""));

    List<string> failedVariants = [];
    foreach ((string name, string[] extraArgs, string[] excludedFamilies) in variants)
    {
      bool buildOnly = !Matrix && variant is null && !AppTests && extraArgs.Length > 0;
      if (!await SmokeOneAsync(name, extraArgs, excludedFamilies, buildOnly))
      {
        Terminal.WriteErrorLine($"\nTemplate smoke FAILED — {name}".Red());
        failedVariants.Add(name);
      }
    }

    if (failedVariants.Count > 0)
    {
      Terminal.WriteErrorLine($"\nTemplate smoke FAILED — {string.Join(", ", failedVariants)}".Red());
      Environment.ExitCode = 1;
      return;
    }

    if (!AssertIngressPortsRegenerated()) return;

    if (!AssertUserSecretsIdsDifferPerGeneration()) return;

    Terminal.WriteLine("\nTemplate smoke SUCCEEDED".Green());
  }

  private static bool HasFlagOff(string[] extraArgs, string flag)
  {
    int index = Array.IndexOf(extraArgs, $"--{flag}");
    return index >= 0 && index + 1 < extraArgs.Length && extraArgs[index + 1] == "false";
  }

  private (string Name, string[] ExtraArgs, string[] ExcludedFamilies)[] SelectVariants(string? variant)
  {
    if (variant is not null)
      return [.. SmokeMatrix.Where(entry => string.Equals(entry.Name, variant, StringComparison.OrdinalIgnoreCase))];

    return Matrix ? SmokeMatrix : PullRequestVariants;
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

  private async Task<bool> AssertDottedNameKebabsAsync()
  {
    if (!TemplateSmokeHarness.TemplateSmokeUserSecretsIds.AssertTemplateIdsListed())
    {
      Terminal.WriteErrorLine("\nTemplate smoke FAILED — template UserSecretsId values".Red());
      Environment.ExitCode = 1;
      return false;
    }

    string? outputDir = await TemplateSmokeHarness.TemplateSmokeGeneration.GenerateAsync(DottedSmokeName, WorkDir, [], TemplateShortName, CancellationToken, TemplateSmokePackaging.TemplateHiveEnvironment);
    if (outputDir is not null
      && TemplateSmokeHarness.TemplateSmokeGeneratedContent.AssertDeployParametersUseAppKebabName(outputDir, DottedSmokeKebabName)
      && TemplateSmokeHarness.TemplateSmokeGeneratedContent.AssertSolutionFileNamedForApp(outputDir, DottedSmokeKebabName)
      && RecordIngressPort(outputDir)
      && RecordUserSecretsIds(outputDir)
      && TemplateSmokeHarness.TemplateSmokeBrandSurfaces.AssertRebrandLeavesNoTemplateBrand(outputDir))
    {
      return true;
    }

    Terminal.WriteErrorLine($"\nTemplate smoke FAILED — {DottedSmokeName}".Red());
    Environment.ExitCode = 1;
    return false;
  }

  private bool RecordIngressPort(string outputDir)
  {
    if (TemplateSmokeHarness.TemplateSmokeGeneratedContent.ReadGeneratedIngressPort(outputDir) is not { } port)
      return false;

    IngressPorts.Add(port);
    return true;
  }

  private bool AssertIngressPortsRegenerated()
  {
    if (IngressPorts.Count < 2)
    {
      Terminal.WriteLine($"Generated ingress-ports: {string.Join(", ", IngressPorts)} (fewer than two generations; per-app difference not checked).");
      return true;
    }

    if (IngressPorts.Distinct().Count() > 1)
    {
      Terminal.WriteLine($"Generated ingress-ports differ per app: {string.Join(", ", IngressPorts)}.");
      return true;
    }

    Terminal.WriteErrorLine($"\nTemplate smoke FAILED — all {IngressPorts.Count} generated apps share ingress-port {IngressPorts[0]}".Red());
    Environment.ExitCode = 1;
    return false;
  }

  private bool RecordUserSecretsIds(string outputDir)
  {
    if (TemplateSmokeHarness.TemplateSmokeUserSecretsIds.AssertRegenerated(outputDir) is not { } ids)
      return false;

    UserSecretsIdsPerGeneration.Add(ids);
    return true;
  }

  private bool AssertUserSecretsIdsDifferPerGeneration()
  {
    string[] shared =
    [
      .. UserSecretsIdsPerGeneration
        .SelectMany(ids => ids)
        .GroupBy(id => id, StringComparer.OrdinalIgnoreCase)
        .Where(grouping => grouping.Count() > 1)
        .Select(grouping => grouping.Key),
    ];
    if (shared.Length == 0)
    {
      Terminal.WriteLine($"UserSecretsId values differ across {UserSecretsIdsPerGeneration.Count} generations.");
      return true;
    }

    Terminal.WriteErrorLine($"\nTemplate smoke FAILED — generated apps share UserSecretsId {string.Join(", ", shared)}".Red());
    Environment.ExitCode = 1;
    return false;
  }

  private async Task<bool> SmokeOneAsync(string name, string[] extraArgs, string[] excludedFamilies, bool buildOnly)
  {
    string? outputDirForTier2 = null;
    bool dbExpected = !HasFlagOff(extraArgs, "postgres") && !HasFlagOff(extraArgs, "web");

    bool buildOk = await TemplateSmokeHarness.TemplateSmokeGeneration.SmokeOneAsync(
      name,
      WorkDir,
      extraArgs,
      TemplateShortName,
      CancellationToken,
      afterGenerateAsync: async outputDir =>
      {
        outputDirForTier2 = outputDir;

        if (!TemplateSmokeGeneratedAppChecks.AssertGeneratedAppPackageMode(name, outputDir))
          return false;

        if (!TemplateSmokeHarness.TemplateSmokeGeneratedContent.AssertSkillsShipped(outputDir))
          return false;

        if (!TemplateSmokeHarness.TemplateSmokeGeneratedContent.AssertKanbanSkeletonShipped(outputDir))
          return false;

        if (!TemplateSmokeHarness.TemplateSmokeDevCli.AssertDevCliShipped(outputDir, dbExpected))
          return false;

        if (!TemplateSmokeHarness.TemplateSmokeCiWorkflow.AssertCiWorkflowShipped(outputDir))
          return false;

        if (!TemplateSmokeHarness.TemplateSmokeGeneratedContent.AssertDeployParametersUseAppKebabName(outputDir, name.ToLowerInvariant()))
          return false;

        if (!TemplateSmokeHarness.TemplateSmokeGeneratedContent.AssertSolutionFileNamedForApp(outputDir, name.ToLowerInvariant()))
          return false;

        if (!RecordIngressPort(outputDir))
          return false;

        if (!RecordUserSecretsIds(outputDir))
          return false;

        if (!excludedFamilies.Contains("web") && !TemplateSmokeGeneratedAppChecks.AssertMockAuthFailClosedSurfaces(name, outputDir))
          return false;

        if (!TemplateSmokeHarness.TemplateSmokeTestRuns.AssertCoLocatedTestFilesSurviveGeneration(outputDir, excludedFamilies))
          return false;

        if (!TemplateSmokeHarness.TemplateSmokeTestRuns.AssertFamilyTestArtifacts(outputDir, excludedFamilies))
          return false;

        if (!TemplateSmokeHarness.TemplateSmokePlatformPins.AssertPlatformPinsEqualVersion(outputDir, SourceVersion))
          return false;

        if (!TemplateSmokeHarness.TemplateSmokePlatformPins.AssertAppBuildPropsIsTheApps(outputDir))
          return false;

        if (!await TemplateSmokeHarness.TemplateSmokePlatformPins.AssertPinsIgnoreAppVersionAsync(outputDir, SourceVersion ?? string.Empty, CancellationToken))
          return false;

        if (!TemplateSmokeHarness.TemplateSmokePlatformPins.RewriteCpmPins(outputDir, SmokePackageVersion))
          return false;

        TemplateSmokePackaging.WriteLocalNuGetConfig(outputDir);
        return true;
      },
      restoreNarration: " (local TimeWarp.* feed)",
      generateEnvironment: TemplateSmokePackaging.TemplateHiveEnvironment);

    if (!buildOk || buildOnly)
      return buildOk;

    if (outputDirForTier2 is null)
      return false;

    if (!TemplateSmokeHarness.TemplateSmokeInitializerAssets.AssertInitializerImportGraphResolves(outputDirForTier2))
      return false;

    if (!await TemplateSmokeHarness.TemplateSmokeDevCli.RunGeneratedCliAsync(outputDirForTier2, dbExpected, CancellationToken))
      return false;

    if (!await TemplateSmokeHarness.TemplateSmokeTestRuns.AssertCoLocatedTestFilesRunAsync(outputDirForTier2, excludedFamilies, CancellationToken))
      return false;

    if (!await TemplateSmokeHarness.TemplateSmokeTestRuns.AssertJaribuFamilyAggregatorsAsync(outputDirForTier2, excludedFamilies, CancellationToken))
      return false;

    return !AppTests || await TemplateSmokeHarness.TemplateSmokeTestRuns.AssertGeneratedAppTestSuitesAsync(outputDirForTier2, CancellationToken);
  }
}
