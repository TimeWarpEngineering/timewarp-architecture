#region Purpose
// Post-publish gate: install the published template from nuget.org, generate, pin-assert, restore+build.
#endregion
#region Design
// Complements `dev template-smoke` (branch-local packs at 2.0.0-smoke). This command never packs —
// it waits for nuget.org flatcontainer availability of the release version, installs
// TimeWarp.Architecture@{version} into an isolated DOTNET_CLI_HOME, generates apps whose names
// ≠ sourceName (so rewrite bugs surface), asserts CPM platform pins == release version, then
// restore+build against nuget.org ONLY (app-local NuGet.config with <clear/>).
//
// Shared rewrite asserts, props SSOT suffix derivation, pin matching, monorepo namespace pre-scan,
// and generate/restore/build skeleton live in the types TemplateSmokeHarness composes (task 131-003 / F-007). This
// command owns publish-only orchestration: flatcontainer wait, registration-index install retry,
// pin self-check, nuget.org-only config, git init for Build.Tasks metadata.
//
// Wired as a required step after a real push in `dev workflow` release mode. Pack-only runs
// (no API key) skip the gate. Failure sets Environment.ExitCode nonzero and blocks the release.
// Isolation roots: artifacts/template-publish-smoke/{cli-home,nuget-packages,work}, under a
// root = true .editorconfig (task 583) so package contentFiles do not pick up the repo rules.
// git init + empty commit before build (task 124): TimeWarp.Build.Tasks git-metadata needs a
// real HEAD; init alone still warns on empty repos. Both go through GitNewRepo (task 574), which
// clears an inherited git environment and refuses a target that is already a repo.
//
// Two independent availability waits (task 130): flatcontainer (WaitForFlatcontainerAsync) gates
// restore-path packages this repo publishes. TimeWarp.Contracts is a nuget.org dependency of
// TimeWarp.Foundation.Contracts and is absent from RequiredPublishedPackageIds. The wait is a
// one-shot poll-then-proceed.
// FlatcontainerWaitBudget is 90 minutes. The deadline and the "budget N min" line both read that
// span, so the printed budget cannot disagree with the deadline. Poll delay starts at 5 seconds,
// doubles, and caps at FlatcontainerPollDelayCap (1 minute) so the longer window still notices
// soon after the packages appear. `dotnet new install` resolves through nuget.org's
// search/registration index instead, which lags flatcontainer, so
// InstallPublishedTemplateAsync retries the install itself with the same bounded-backoff shape —
// the install call IS the availability probe for the index it uses, no second endpoint to model.
// InstallRetryBudget stays 15 minutes and starts only after flatcontainer is satisfied.
//
// Monorepo namespace-literal pre-scan runs before network wait (same gate as template-smoke) so
// the publish path cannot pass what smoke would fail on sourceName-rewritable literals.
// InstallPublishedTemplateAsync uses the @ package separator and uninstalls first
// so an older template identity does not win.
#endregion

namespace DevCli.Commands;

[NuruRoute("template-publish-smoke", Description = "Post-publish gate: generate published template against real nuget.org and build")]
internal sealed class TemplatePublishSmokeCommand : ICommand<Unit>
{
  private const string TemplatePackageId = "TimeWarp.Architecture";
  private const string TemplateShortName = "timewarp-architecture";

  private static readonly TimeSpan FlatcontainerWaitBudget = TimeSpan.FromMinutes(90);

  private static readonly TimeSpan FlatcontainerPollDelayCap = TimeSpan.FromMinutes(1);

  private static readonly TimeSpan InstallRetryBudget = TimeSpan.FromMinutes(15);

  private static readonly string[] RequiredPublishedPackageIds =
  [
    "TimeWarp.Architecture",
    "TimeWarp.Architecture.Analyzers",
    "TimeWarp.Architecture.Generators",
    "TimeWarp.Architecture.Attributes",
    "TimeWarp.Foundation.Domain",
    "TimeWarp.Foundation.Contracts",
    "TimeWarp.Foundation.Application",
    "TimeWarp.Foundation.Infrastructure",
    "TimeWarp.Foundation.Server",
    "TimeWarp.Modules",
    "TimeWarp.Identity",
    "TimeWarp.Mail",
    "TimeWarp.Mail.Inbound",
  ];

  private static readonly (string Name, string[] ExtraArgs)[] SmokeMatrix =
  [
    ("PublishSmokeDefault", []),
    ("PublishSmokeNoPostgres", ["--postgres", "false"]),
  ];

  [Option("version", "v", Description = "Published version to validate (default: source/Directory.Build.props <Version>)")]
  public string? Version { get; set; }

  [Option("skip-wait", Description = "Skip flatcontainer availability wait (packages already known present)")]
  public bool SkipWait { get; set; }

  internal sealed class Handler : IRequestHandler<TemplatePublishSmokeCommand, Unit>
  {
    private readonly ITerminal Terminal;
    private CancellationToken CancellationToken;
    private string RepoRoot = null!;
    private string SmokeRoot = null!;
    private string CliHomeDir = null!;
    private string NugetPackagesDir = null!;
    private string WorkDir = null!;
    private string Version = null!;
    private TemplateSmokeHarness TemplateSmokeHarness = null!;
    private Dictionary<string, string> IsolationEnv = null!;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public async ValueTask<Unit> Handle(TemplatePublishSmokeCommand command, CancellationToken ct)
    {
      CancellationToken = ct;

      if (!FindRepoRoot()) return Unit.Value;

      string? version = command.Version ?? ReadReleaseVersion();
      if (string.IsNullOrWhiteSpace(version))
      {
        Terminal.WriteErrorLine("Error: could not resolve version (pass --version or set source/Directory.Build.props <Version>).".Red());
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      Version = version.Trim();
      SmokeRoot = Path.Combine(RepoRoot, "artifacts", "template-publish-smoke");
      CliHomeDir = Path.Combine(SmokeRoot, "cli-home");
      NugetPackagesDir = Path.Combine(SmokeRoot, "nuget-packages");
      WorkDir = Path.Combine(SmokeRoot, "work");
      TemplateSmokeHarness = new TemplateSmokeHarness(Terminal, RepoRoot);
      IsolationEnv = new Dictionary<string, string>(StringComparer.Ordinal)
      {
        ["DOTNET_CLI_HOME"] = CliHomeDir,
        ["NUGET_PACKAGES"] = NugetPackagesDir,
      };

      Terminal.WriteLine($"\nTemplate publish smoke — version {Version}".Cyan());
      Terminal.WriteLine($"Work root: {SmokeRoot}\n");

      if (!TemplateSmokeHarness.TemplateSmokePlatformPins.AssertNoUnsafePlatformNamespaceLiterals()) return Unit.Value;

      PrepareArtifactDirs();

      if (!AssertPinLogicSelfCheck()) return Unit.Value;

      if (!command.SkipWait)
      {
        if (!await WaitForFlatcontainerAsync()) return Unit.Value;
      }
      else
      {
        Terminal.WriteLine("Skipping flatcontainer wait (--skip-wait).".Yellow());
      }

      if (!await InstallPublishedTemplateAsync()) return Unit.Value;

      foreach ((string name, string[] extraArgs) in SmokeMatrix)
      {
        if (!await SmokeOneAsync(name, extraArgs))
        {
          Terminal.WriteErrorLine($"\nTemplate publish smoke FAILED — {name}".Red());
          Environment.ExitCode = 1;
          return Unit.Value;
        }
      }

      Terminal.WriteLine("\nTemplate publish smoke SUCCEEDED".Green());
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

    private string? ReadReleaseVersion()
    {
      string propsPath = Path.Combine(RepoRoot, "source", "Directory.Build.props");
      if (!File.Exists(propsPath))
        return null;

      var xDocument = XDocument.Load(propsPath);
      XNamespace nsXNamespace = "http://schemas.microsoft.com/developer/msbuild/2003";
      XElement? versionXElement = xDocument.Descendants(nsXNamespace + "Version").FirstOrDefault()
        ?? xDocument.Descendants("Version").FirstOrDefault();
      return versionXElement?.Value?.Trim();
    }

    private void PrepareArtifactDirs()
    {
      if (Directory.Exists(SmokeRoot))
        Directory.Delete(SmokeRoot, recursive: true);

      Directory.CreateDirectory(CliHomeDir);
      Directory.CreateDirectory(NugetPackagesDir);
      Directory.CreateDirectory(WorkDir);
      TemplateSmokePackageCache.WriteEditorConfigBoundary(SmokeRoot);
      Terminal.WriteLine($"Prepared isolation dirs under {SmokeRoot}.");
    }

    private bool AssertPinLogicSelfCheck()
    {
      Terminal.WriteLine("Pin-assert self-check...");

      const string expected = "2.0.0-beta.99";
      string good =
        $"""
        <Project>
          <ItemGroup>
            <PackageVersion Include="$(TwArchitectureAnalyzersPackageId)" Version="{expected}" />
            <PackageVersion Include="$(TwArchitectureGeneratorsPackageId)" Version="{expected}" />
            <PackageVersion Include="$(TwArchitectureAttributesPackageId)" Version="{expected}" />
            <PackageVersion Include="TimeWarp.Foundation.Domain" Version="{expected}" />
            <PackageVersion Include="TimeWarp.Modules" Version="{expected}" />
            <PackageVersion Include="TimeWarp.Identity" Version="{expected}" />
            <PackageVersion Include="TimeWarp.Mail" Version="{expected}" />
            <PackageVersion Include="TimeWarp.Mail.Inbound" Version="{expected}" />
            <PackageVersion Include="SomeOther.Package" Version="1.0.0" />
          </ItemGroup>
        </Project>
        """;

      string stale = good.Replace(expected, "2.0.0-beta.1", StringComparison.Ordinal);
      const string noPlatformPins =
        """
        <Project>
          <ItemGroup>
            <PackageVersion Include="SomeOther.Package" Version="1.0.0" />
          </ItemGroup>
        </Project>
        """;

      if (!PlatformPinRules.TryEvaluatePlatformPins(good, expected, out List<string> goodFailures, out int goodCount)
          || goodCount == 0
          || goodFailures.Count > 0)
      {
        Terminal.WriteErrorLine("Pin-assert self-check failed: correct pins should pass.".Red());
        Environment.ExitCode = 1;
        return false;
      }

      if (PlatformPinRules.TryEvaluatePlatformPins(stale, expected, out _, out _))
      {
        Terminal.WriteErrorLine("Pin-assert self-check failed: stale pins should fail.".Red());
        Environment.ExitCode = 1;
        return false;
      }

      if (PlatformPinRules.TryEvaluatePlatformPins(noPlatformPins, expected, out _, out int emptyCount) || emptyCount != 0)
      {
        Terminal.WriteErrorLine("Pin-assert self-check failed: zero platform pins should hard-fail.".Red());
        Environment.ExitCode = 1;
        return false;
      }

      Terminal.WriteLine("Pin-assert self-check passed.");
      return true;
    }

    private async Task<bool> WaitForFlatcontainerAsync()
    {
      Terminal.WriteLine(
        $"Waiting for nuget.org flatcontainer availability of {Version} (budget {FlatcontainerWaitBudget.TotalMinutes:0} min)...");

      using System.Net.Http.HttpClient httpClient = new();
      httpClient.Timeout = TimeSpan.FromSeconds(30);

      DateTimeOffset deadline = DateTimeOffset.UtcNow + FlatcontainerWaitBudget;
      int delaySeconds = 5;
      int attempt = 0;

      while (true)
      {
        attempt++;
        List<string> missing = [];

        foreach (string packageId in RequiredPublishedPackageIds)
        {
          var nupkgUri = new Uri(FlatcontainerNupkgUrl(packageId, Version));
          try
          {
            using System.Net.Http.HttpResponseMessage httpResponseMessage =
              await httpClient.GetAsync(nupkgUri, System.Net.Http.HttpCompletionOption.ResponseHeadersRead, CancellationToken);
            if (!httpResponseMessage.IsSuccessStatusCode)
              missing.Add(packageId);
          }
          catch (Exception exception) when (exception is not OperationCanceledException)
          {
            missing.Add(packageId);
          }
        }

        if (missing.Count == 0)
        {
          Terminal.WriteLine(
            $"All {RequiredPublishedPackageIds.Length} packages available on flatcontainer (attempt {attempt}).".Green());
          return true;
        }

        if (DateTimeOffset.UtcNow >= deadline)
        {
          Terminal.WriteErrorLine(
            $"Flatcontainer wait timed out after {FlatcontainerWaitBudget.TotalMinutes:0} min. Still missing: {string.Join(", ", missing)}".Red());
          Environment.ExitCode = 1;
          return false;
        }

        Terminal.WriteLine(
          $"  attempt {attempt}: {missing.Count} missing ({string.Join(", ", missing)}) — retry in {delaySeconds}s...");

        try
        {
          await Task.Delay(TimeSpan.FromSeconds(delaySeconds), CancellationToken);
        }
        catch (OperationCanceledException)
        {
          Environment.ExitCode = 1;
          return false;
        }

        delaySeconds = Math.Min(delaySeconds * 2, (int)FlatcontainerPollDelayCap.TotalSeconds);
      }
    }

    private static string FlatcontainerNupkgUrl(string packageId, string version)
    {
      string id = packageId.ToLowerInvariant();
      string ver = version.ToLowerInvariant();
      return $"https://api.nuget.org/v3-flatcontainer/{id}/{ver}/{id}.{ver}.nupkg";
    }

    private async Task<bool> InstallPublishedTemplateAsync()
    {
      string packageRef = $"{TemplatePackageId}@{Version}";
      Terminal.WriteLine($"Installing published template {packageRef} (isolated hive)...");

      CommandOutput uninstallCommandOutput = await DotNet.New()
        .WithWorkingDirectory(RepoRoot)
        .WithEnvironmentVariable("DOTNET_CLI_HOME", CliHomeDir)
        .WithEnvironmentVariable("NUGET_PACKAGES", NugetPackagesDir)
        .Uninstall(TemplatePackageId)
        .WithNoValidation()
        .CaptureAsync(CancellationToken);
      _ = uninstallCommandOutput;

      Terminal.WriteLine(
        $"Installing (template install / registration index, budget {InstallRetryBudget.TotalMinutes:0} min)...");

      DateTimeOffset installDeadline = DateTimeOffset.UtcNow + InstallRetryBudget;
      int installDelaySeconds = 5;
      int installAttempt = 0;

      while (true)
      {
        installAttempt++;

        CommandOutput resultCommandOutput = await DotNet.New()
          .WithWorkingDirectory(RepoRoot)
          .WithEnvironmentVariable("DOTNET_CLI_HOME", CliHomeDir)
          .WithEnvironmentVariable("NUGET_PACKAGES", NugetPackagesDir)
          .Install(packageRef)
          .WithNoValidation()
          .CaptureAsync(CancellationToken);

        if (resultCommandOutput.Success)
        {
          Terminal.WriteLine(resultCommandOutput.Combined);
          Terminal.WriteLine(
            $"Template install (registration index) succeeded (attempt {installAttempt}).".Green());
          return true;
        }

        if (DateTimeOffset.UtcNow >= installDeadline)
        {
          Terminal.WriteErrorLine(resultCommandOutput.Combined);
          Terminal.WriteErrorLine(
            $"Template install (registration index) timed out after {InstallRetryBudget.TotalMinutes:0} min (attempt {installAttempt}).".Red());
          Environment.ExitCode = resultCommandOutput.ExitCode == 0 ? 1 : resultCommandOutput.ExitCode;
          return false;
        }

        Terminal.WriteLine(
          $"  attempt {installAttempt}: template install (registration index) failed — retry in {installDelaySeconds}s...");

        try
        {
          await Task.Delay(TimeSpan.FromSeconds(installDelaySeconds), CancellationToken);
        }
        catch (OperationCanceledException)
        {
          Environment.ExitCode = 1;
          return false;
        }

        installDelaySeconds = Math.Min(installDelaySeconds * 2, 60);
      }
    }

    private Task<bool> SmokeOneAsync(string name, string[] extraArgs) =>
      TemplateSmokeHarness.TemplateSmokeGeneration.SmokeOneAsync(
        name,
        WorkDir,
        extraArgs,
        TemplateShortName,
        CancellationToken,
        afterGenerateAsync: async outputDir =>
        {
          if (!TemplateSmokeHarness.TemplateSmokePlatformPins.AssertPlatformPinsEqualVersion(outputDir, Version))
            return false;

          if (!TemplateSmokeHarness.TemplateSmokeGeneratedContent.AssertSkillsShipped(outputDir))
            return false;

          WriteNugetOrgOnlyConfig(outputDir);

          if (!await GitInitAsync(outputDir))
            return false;

          return true;
        },
        restoreNarration: " (nuget.org only)",
        environment: IsolationEnv);

    private async Task<bool> GitInitAsync(string outputDir)
    {
      string? initFailure = await GitNewRepo.InitAsync(outputDir, initialBranch: null, CancellationToken);
      if (initFailure is not null)
      {
        Terminal.WriteErrorLine(initFailure.Red());
        return false;
      }

      CommandOutput commitCommandOutput = await GitNewRepo.Git(
          outputDir,
          "-c", "user.email=template-publish-smoke@local",
          "-c", "user.name=template-publish-smoke",
          "commit",
          "--allow-empty",
          "-m", "template-publish-smoke")
        .CaptureAsync(CancellationToken);

      if (!commitCommandOutput.Success)
      {
        Terminal.WriteErrorLine(commitCommandOutput.Combined);
        Terminal.WriteErrorLine($"git commit failed in {outputDir}.".Red());
        return false;
      }

      Terminal.WriteLine($"git init + empty commit in {outputDir}.");
      return true;
    }

    private void WriteNugetOrgOnlyConfig(string outputDir)
    {
      string configPath = Path.Combine(outputDir, "NuGet.config");
      const string xml =
        """
        <?xml version="1.0" encoding="utf-8"?>
        <configuration>
          <packageSources>
            <clear />
            <add key="nuget.org" value="https://api.nuget.org/v3/index.json" protocolVersion="3" />
          </packageSources>
        </configuration>
        """;
      File.WriteAllText(configPath, xml);
      Terminal.WriteLine($"Wrote {configPath} (nuget.org only).");
    }
  }
}
