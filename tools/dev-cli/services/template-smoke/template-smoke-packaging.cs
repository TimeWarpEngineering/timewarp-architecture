#region Purpose
// Packs platform packages and the template into the smoke feed, installs it, writes the local NuGet.config.
#endregion
#region Design
// Smoke-only setup: pack platform packages + template at 2.0.0-smoke into artifacts/template-smoke/packages,
// install the template, and give each generated app a NuGet.config mapping platform packages to the
// local feed (TimeWarp.Contracts still restores from nuget.org). Work dir: artifacts/template-smoke/.
// Prefer `dotnet run tools/dev-cli/dev.cs -- template-smoke` (or re-self-install) over a stale AOT
// `./bin/dev`; CI always uses the runfile path. Process calls are Amuru wrappers of dotnet.
// InstallTemplateAsync takes exclude fragments from the props SSOT. It uninstalls
// first so an older identity does not win, and ignores a missing-template failure.
// Task 564: install and uninstall run with DOTNET_CLI_HOME at the run's template hive
// (TemplateHiveEnvironment), so a smoke in another worktree cannot swap the installed template.
// WriteLocalNuGetConfig writes an absolute feed path so restore works from any directory.
// Packing restores the monorepo through the user cache; the platform packages are project
// references there, so packing writes no 2.0.0-smoke entry. The generated apps restore into the
// run's own folder (TemplateSmokePackageCache).
#endregion

namespace DevCli.Services;

using static DevCli.Services.TemplateSmokeMatrix;

internal sealed class TemplateSmokePackaging
{
  private readonly ITerminal Terminal;
  private readonly string RepoRoot;
  private readonly string PackagesDir;
  private readonly string WorkDir;
  private readonly TemplateSmokeArchitectureSuffixes TemplateSmokeArchitectureSuffixes;
  private readonly string TemplateHiveDir;

  public TemplateSmokePackaging(ITerminal terminal, string repoRoot, string packagesDir, string workDir, string templateHiveDir, TemplateSmokeArchitectureSuffixes templateSmokeArchitectureSuffixes)
  {
    TemplateHiveDir = templateHiveDir;
    Terminal = terminal;
    RepoRoot = repoRoot;
    PackagesDir = packagesDir;
    WorkDir = workDir;
    TemplateSmokeArchitectureSuffixes = templateSmokeArchitectureSuffixes;
  }

  public IReadOnlyDictionary<string, string> TemplateHiveEnvironment =>
    new Dictionary<string, string>(StringComparer.Ordinal) { ["DOTNET_CLI_HOME"] = TemplateHiveDir };

  public async Task<bool> PackPlatformPackagesAsync(CancellationToken cancellationToken)
  {
    if (Directory.Exists(PackagesDir))
      Directory.Delete(PackagesDir, recursive: true);
    Directory.CreateDirectory(PackagesDir);

    Terminal.WriteLine($"Packing platform packages @ {SmokePackageVersion} → {PackagesDir}...");
    foreach (string relativeProject in PlatformPackageProjects)
    {
      string project = Path.Combine(RepoRoot, relativeProject);
      Terminal.WriteLine($"  {relativeProject}");
      int exitCode = await DotNet.Pack(project)
        .WithConfiguration("Release")
        .WithOutput(PackagesDir)
        .WithProperty("Version", SmokePackageVersion)
        .WithProperty("PackageVersion", SmokePackageVersion)
        .WithNoValidation()
        .RunAsync(cancellationToken);

      if (exitCode != 0)
      {
        Terminal.WriteErrorLine($"Pack failed for {relativeProject}!".Red());
        Environment.ExitCode = exitCode;
        return false;
      }
    }

    return true;
  }

  public async Task<bool> PackTemplateAsync(CancellationToken cancellationToken)
  {
    if (Directory.Exists(WorkDir))
      Directory.Delete(WorkDir, recursive: true);
    Directory.CreateDirectory(WorkDir);

    string project = Path.Combine(RepoRoot, TemplateProject);
    Terminal.WriteLine($"Packing template → {PackagesDir}...");

    int exitCode = await DotNet.Pack(project)
      .WithConfiguration("Release")
      .WithOutput(PackagesDir)
      .WithNoValidation()
      .RunAsync(cancellationToken);

    if (exitCode != 0)
    {
      Terminal.WriteErrorLine("Template pack failed!".Red());
      Environment.ExitCode = exitCode;
      return false;
    }

    return true;
  }

  public async Task<bool> InstallTemplateAsync(CancellationToken cancellationToken)
  {
    if (!TemplateSmokeArchitectureSuffixes.TryEnsure(out _))
      return false;

    string? nupkg = Directory
      .GetFiles(PackagesDir, $"{TemplatePackageId}.*.nupkg")
      .Where(p => !p.EndsWith(".snupkg", StringComparison.OrdinalIgnoreCase)
               && !TemplateSmokeArchitectureSuffixes.IsExcludedPlatformNupkgFileName(Path.GetFileName(p)))
      .OrderByDescending(p => p, StringComparer.Ordinal)
      .FirstOrDefault();

    if (nupkg is null)
    {
      Terminal.WriteErrorLine($"No {TemplatePackageId}.*.nupkg found in {PackagesDir}.".Red());
      Environment.ExitCode = 1;
      return false;
    }

    Directory.CreateDirectory(TemplateHiveDir);
    Terminal.WriteLine($"Installing template from {nupkg} (hive {TemplateHiveDir})...");
    CommandOutput uninstallCommandOutput = await DotNet.New()
      .WithWorkingDirectory(RepoRoot)
      .WithEnvironmentVariable("DOTNET_CLI_HOME", TemplateHiveDir)
      .Uninstall(TemplatePackageId)
      .WithNoValidation()
      .CaptureAsync(cancellationToken);
    _ = uninstallCommandOutput;

    CommandOutput resultCommandOutput = await DotNet.New()
      .WithWorkingDirectory(RepoRoot)
      .WithEnvironmentVariable("DOTNET_CLI_HOME", TemplateHiveDir)
      .Install(nupkg)
      .WithNoValidation()
      .CaptureAsync(cancellationToken);

    if (!resultCommandOutput.Success)
    {
      Terminal.WriteErrorLine(resultCommandOutput.Combined);
      Terminal.WriteErrorLine("dotnet new install failed!".Red());
      Environment.ExitCode = resultCommandOutput.ExitCode == 0 ? 1 : resultCommandOutput.ExitCode;
      return false;
    }

    Terminal.WriteLine(resultCommandOutput.Combined);
    return true;
  }

  public void WriteLocalNuGetConfig(string outputDir)
  {
    string feedPath = PackagesDir;
    string configPath = Path.Combine(outputDir, "NuGet.config");
    string xml =
      $"""
      <?xml version="1.0" encoding="utf-8"?>
      <configuration>
        <packageSources>
          <clear />
          <add key="smoke-local" value="{feedPath}" />
          <add key="nuget.org" value="https://api.nuget.org/v3/index.json" protocolVersion="3" />
        </packageSources>
        <packageSourceMapping>
          <packageSource key="smoke-local">
            <package pattern="TimeWarp.Architecture" />
            <package pattern="TimeWarp.Architecture.*" />
            <package pattern="TimeWarp.Foundation.*" />
            <package pattern="TimeWarp.Modules" />
            <package pattern="TimeWarp.Identity" />
            <package pattern="TimeWarp.Mail" />
            <package pattern="TimeWarp.Mail.Inbound" />
            <package pattern="TimeWarp.402" />
          </packageSource>
          <packageSource key="nuget.org">
            <package pattern="*" />
          </packageSource>
        </packageSourceMapping>

      </configuration>
      """;
    File.WriteAllText(configPath, xml);
    Terminal.WriteLine($"Wrote {configPath} (platform packages → smoke-local; TimeWarp.Contracts → nuget.org).");
  }

  public bool AssertRemovedPackageSymbolsGoneFromTemplateConfig()
  {
    string templateJson = Path.Combine(RepoRoot, ".template.config", "template.json");
    if (!File.Exists(templateJson))
    {
      Terminal.WriteErrorLine($"Missing {templateJson}.".Red());
      Environment.ExitCode = 1;
      return false;
    }

    string text = File.ReadAllText(templateJson);
    var hits = RemovedTemplateSymbols
      .Where(symbol => text.Contains(symbol, StringComparison.Ordinal))
      .ToList();

    if (hits.Count > 0)
    {
      Terminal.WriteErrorLine(
        ".template.config/template.json still declares removed package-mode symbols:".Red());
      foreach (string hit in hits)
        Terminal.WriteErrorLine($"  {hit}");
      Environment.ExitCode = 1;
      return false;
    }

    Terminal.WriteLine("Removed package symbols absent from template.json.");
    return true;
  }
}
