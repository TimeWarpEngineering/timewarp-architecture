#region Purpose
// Template smoke: dotnet new generation, SmokeOneAsync orchestration and process environment.
#endregion
#region Design
// SmokeOneAsync is the shared generate -> package-id assert -> callback -> restore -> build path;
// smoke-only package-mode / local-feed setup and publish-only pin/git/nuget.org steps stay as
// AfterGenerateAsync callbacks on the commands. Process calls stay Amuru wrappers of the real tools
// (dotnet new / restore / build).
// generateEnvironment, when set, replaces environment for the dotnet new call only (task 564: the
// smoke's template hive is DOTNET_CLI_HOME for dotnet new, not for restore or build).
#endregion

namespace DevCli.Services;

internal sealed class TemplateSmokeGeneration
{
  private readonly ITerminal Terminal;
  private readonly string RepoRoot;
  private readonly TemplateSmokePlatformPins TemplateSmokePlatformPins;

  public TemplateSmokeGeneration(ITerminal terminal, string repoRoot, TemplateSmokePlatformPins templateSmokePlatformPins)
  {
    Terminal = terminal;
    RepoRoot = repoRoot;
    TemplateSmokePlatformPins = templateSmokePlatformPins;
  }

  public async Task<string?> GenerateAsync(
    string name,
    string workDir,
    string[] extraArgs,
    string templateShortName,
    CancellationToken cancellationToken,
    IReadOnlyDictionary<string, string>? environment = null)
  {
    string outputDir = Path.Combine(workDir, name);
    Terminal.WriteLine($"\n── Generate {name} ──".Cyan());

    DotNetNewBuilder generateDotNetNewBuilder = DotNet.New(templateShortName)
      .WithName(name)
      .WithOutput(outputDir)
      .WithForce()
      .WithTemplateArgs(extraArgs)
      .WithWorkingDirectory(RepoRoot)
      .WithNoValidation();
    generateDotNetNewBuilder = ApplyCommandEnvironment(generateDotNetNewBuilder, environment);

    CommandOutput generateCommandOutput = await generateDotNetNewBuilder.CaptureAsync(cancellationToken);

    if (!generateCommandOutput.Success)
    {
      Terminal.WriteErrorLine(generateCommandOutput.Combined);
      Terminal.WriteErrorLine($"dotnet new failed for {name}!".Red());
      return null;
    }

    Terminal.WriteLine(generateCommandOutput.Combined);
    return outputDir;
  }

  public async Task<bool> SmokeOneAsync(
    string name,
    string workDir,
    string[] extraArgs,
    string templateShortName,
    CancellationToken cancellationToken,
    Func<string, Task<bool>>? afterGenerateAsync = null,
    string? restoreNarration = null,
    IReadOnlyDictionary<string, string>? environment = null,
    IReadOnlyDictionary<string, string>? generateEnvironment = null)
  {
    string? outputDir = await GenerateAsync(name, workDir, extraArgs, templateShortName, cancellationToken, generateEnvironment ?? environment);
    if (outputDir is null)
      return false;

    if (!TemplateSmokePlatformPins.AssertPackageIdsNotRewritten(name, outputDir))
      return false;

    if (afterGenerateAsync is not null && !await afterGenerateAsync(outputDir))
      return false;

    string? solution = Directory
      .GetFiles(outputDir, "*.slnx", SearchOption.TopDirectoryOnly)
      .Concat(Directory.GetFiles(outputDir, "*.sln", SearchOption.TopDirectoryOnly))
      .FirstOrDefault();

    if (solution is null)
    {
      Terminal.WriteErrorLine($"No solution file found under {outputDir}.".Red());
      return false;
    }

    Terminal.WriteLine($"Restoring {solution}{restoreNarration}...");

    DotNetRestoreBuilder dotNetRestoreBuilder = DotNet.Restore()
      .WithProject(solution)
      .WithWorkingDirectory(outputDir)
      .WithNoValidation();
    dotNetRestoreBuilder = ApplyCommandEnvironment(dotNetRestoreBuilder, environment);

    int restoreExit = await dotNetRestoreBuilder.RunAsync(cancellationToken);
    if (restoreExit != 0)
    {
      Terminal.WriteErrorLine($"Restore failed for {name}!".Red());
      return false;
    }

    Terminal.WriteLine($"Building {solution} (Release)...");
    DotNetBuildBuilder dotNetBuildBuilder = DotNet.Build()
      .WithProject(solution)
      .WithConfiguration("Release")
      .WithNoRestore()
      .WithWorkingDirectory(outputDir)
      .WithNoValidation();
    dotNetBuildBuilder = ApplyCommandEnvironment(dotNetBuildBuilder, environment);

    int buildExit = await dotNetBuildBuilder.RunAsync(cancellationToken);
    if (buildExit != 0)
    {
      Terminal.WriteErrorLine($"Build failed for {name}!".Red());
      return false;
    }

    Terminal.WriteLine($"{name} OK".Green());
    return true;
  }

  private static TBuilder ApplyCommandEnvironment<TBuilder>(
    TBuilder builder,
    IReadOnlyDictionary<string, string>? environment)
    where TBuilder : ICommandBuilder<TBuilder>
  {
    if (environment is null)
      return builder;

    foreach ((string key, string value) in environment)
      builder = builder.WithEnvironmentVariable(key, value);

    return builder;
  }
}
