#region Purpose
// Run the Aspire AppHost (replaces Run.ps1), optionally on a named launch profile
#endregion
#region Design
// Launches the AppHost via the first-party Aspire CLI (`aspire run`), the modern
// interactive-development entry point that handles build/restore, the dashboard, and
// graceful Ctrl+C shutdown. Uses full interactive passthrough and points at the AppHost
// explicitly with --apphost so discovery is deterministic. Handler stores Ct and RepoRoot as
// fields so private methods are zero-parameter.
//
// --launch-profile / -lp forwards to `aspire run --launch-profile`. Argument building, profile
// validation and the version guard live in services/aspire-run.cs (the `aspire --version` probe
// in services/aspire-cli.cs, shared with dev db nuke) so dev-cli-tests gate them without
// launching Aspire. With the option, dev run reads the AppHost's launchSettings.json and rejects
// an unknown name with the declared list. Every dev run refuses a CLI below
// AspireRun.MinimumRunVersion (17.0) with the update command: since Aspire 17 (task 498) the
// AppHost takes DCP and the dashboard from the Aspire CLI bundle (ASPIRE013). Every dev run also
// warns when the installed CLI is older than <AspireVersion> in Directory.Packages.props and
// prints `dotnet tool update -g Aspire.Cli`.
//
// Environment precedence: dev run still sets ASPNETCORE_ENVIRONMENT=Development on the aspire
// process (legacy Run.ps1 parity), but the selected launch profile's `environmentVariables`
// win over that inherited value. Verified with Aspire CLI 13.6.0 against a throwaway AppHost:
// parent ASPNETCORE_ENVIRONMENT=Development + profile Staging → AppHost saw Staging; with no
// -lp the first profile applies the same way. The inherited value only matters for a profile
// that does not set ASPNETCORE_ENVIRONMENT (both https and http set Development today).
//
// Before launch, warn when the host chat target (AI:Endpoint, AI:Model, AI:ApiKey) is not
// complete in the environment (AI__Endpoint, AI__Model, AI__ApiKey) or web-server user secrets.
// A key without endpoint or model says web-server will not start (it fails ValidateOnStart); no key
// says Ask shows the command. The warning prints the setup command only — never the secret value, and never
// `dotnet user-secrets list` stdout (that stream holds every secret). A failed or timed-out
// list is still a warning. dev run starts either way.
// UserSecretsListTimeout bounds the list with a linked token: the builder has no
// WithTimeout. That cancellation is the timeout warning unless dev run was cancelled.
// WarnIfAiKeyMissingAsync returns when web is absent: that app has no Ctrl-K Ask.
#endregion

namespace DevCli.Commands;

[NuruRoute("run", Description = "Run the Aspire AppHost (Development environment)")]
internal sealed class RunCommand : ICommand<Unit>
{
  [Option("launch-profile", "lp", Description = "AppHost launch profile from launchSettings.json (e.g. https, http; default: first profile). Requires Aspire CLI 17.0+")]
  public string? LaunchProfile { get; set; }

  internal sealed class Handler : IRequestHandler<RunCommand, Unit>
  {
    private readonly ITerminal Terminal;
    private CancellationToken CancellationToken;
    private string RepoRoot = null!;
    private string? LaunchProfile;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public async ValueTask<Unit> Handle(RunCommand command, CancellationToken ct)
    {
      CancellationToken = ct;
      LaunchProfile = command.LaunchProfile;

      if (!FindRepoRoot()) return Unit.Value;
      if (LaunchProfile is not null && !ValidateLaunchProfile()) return Unit.Value;
      if (!await CheckCliVersionAsync()) return Unit.Value;

      await WarnIfAiKeyMissingAsync();
      await RunAsync();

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

    private bool ValidateLaunchProfile()
    {
      string launchSettings = Path.Combine(RepoRoot, AspireRun.LaunchSettingsFile);
      if (!File.Exists(launchSettings))
      {
        return Fail($"Error: --launch-profile given but {AspireRun.LaunchSettingsFile} does not exist.");
      }

      string[] profileNames = AspireRun.ReadLaunchProfileNames(File.ReadAllText(launchSettings));
      string? error = AspireRun.ValidateLaunchProfile(LaunchProfile!, profileNames);
      return error is null || Fail($"Error: {error}");
    }

    private async Task<bool> CheckCliVersionAsync()
    {
      AspireCli.AspireCliVersionReport aspireCliVersionReport = await AspireCli.ValidateVersionAsync(
        RepoRoot, AspireRun.MinimumRunVersion, AspireRun.RunRequirement, CancellationToken);
      string? error = aspireCliVersionReport.BlockingError(enforceMinimum: true);
      if (error is not null)
      {
        return Fail($"Error: {error}");
      }

      if (aspireCliVersionReport.Warning is not null)
      {
        Terminal.WriteLine(aspireCliVersionReport.Warning.Yellow());
      }

      return true;
    }

    private bool Fail(string message)
    {
      Terminal.WriteErrorLine(message.Red());
      Environment.ExitCode = 1;
      return false;
    }

    private static readonly TimeSpan UserSecretsListTimeout = TimeSpan.FromSeconds(20);

    private async Task WarnIfAiKeyMissingAsync()
    {
      if (!AppFeatures.IsPresent(RepoRoot, AppFeatures.WebAppFeature)) return;

      try
      {
        string? endpointEnvironmentValue = Environment.GetEnvironmentVariable(AiPreflight.EndpointEnvironmentVariable);
        string? modelEnvironmentValue = Environment.GetEnvironmentVariable(AiPreflight.ModelEnvironmentVariable);
        string? apiKeyEnvironmentValue = Environment.GetEnvironmentVariable(AiPreflight.ApiKeyEnvironmentVariable);
        string project = Path.Combine(RepoRoot, AiPreflight.WebServerProject);
        using var listTimeoutCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken);
        listTimeoutCancellationTokenSource.CancelAfter(UserSecretsListTimeout);
        CommandOutput listCommandOutput = await DotNet.UserSecrets()
          .WithProject(project)
          .WithWorkingDirectory(RepoRoot)
          .List()
          .WithNoValidation()
          .CaptureAsync(listTimeoutCancellationTokenSource.Token);

        string? secretsList = listCommandOutput.Success ? listCommandOutput.Stdout : null;
        if (AiPreflight.IsComplete(endpointEnvironmentValue, modelEnvironmentValue, apiKeyEnvironmentValue, secretsList))
        {
          return;
        }

        IReadOnlyList<string> missingNames = AiPreflight.MissingNames(
          endpointEnvironmentValue,
          modelEnvironmentValue,
          apiKeyEnvironmentValue,
          secretsList);
        Terminal.WriteLine(AiPreflight.WarningLead(listCommandOutput.Success, missingNames).Yellow());
        Terminal.WriteLine(AiPreflight.SetupCommand.Yellow());
      }
      catch (Exception exception) when (exception is not OperationCanceledException || !CancellationToken.IsCancellationRequested)
      {
        Terminal.WriteLine($"{AiPreflight.UnreadableSecretsLead} ({exception.Message})".Yellow());
        Terminal.WriteLine(AiPreflight.SetupCommand.Yellow());
      }
    }

    private async Task RunAsync()
    {
      string project = Path.Combine(RepoRoot, AspireRun.AppHostProject);
      string profileSuffix = LaunchProfile is null ? "" : $" (launch profile '{LaunchProfile}')";

      Terminal.WriteLine($"Running Aspire AppHost from {project}{profileSuffix}...");
      CommandOutput resultCommandOutput = await Shell.Builder("aspire")
        .WithArguments(AspireRun.BuildRunArguments(project, LaunchProfile))
        .WithWorkingDirectory(RepoRoot)
        .WithEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development")
        .WithNoValidation()
        .PassthroughAsync(CancellationToken);

      if (!resultCommandOutput.Success)
      {
        Terminal.WriteErrorLine($"AppHost exited with code {resultCommandOutput.ExitCode}.".Red());
        Environment.ExitCode = resultCommandOutput.ExitCode;
      }
    }
  }
}
