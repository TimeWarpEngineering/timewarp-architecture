#region Purpose
// `dev deploy migrate [--target compose|kubernetes|aca|aca-neon] [--yes] [--allow-stale]`: apply the published idempotent EF
// migrations to the database of a deployment `dev deploy` made. Operator-run, never CI.
#endregion

#region Design
// Migrations are explicit in every deployed environment (AppHost Design region); this verb wraps the
// commands the tw-deploy skill lists, per target, and exits with the underlying tool's exit code
// (task 287). Like `dev deploy`, no workflow step or `dev workflow` mode may call it (dev-cli-tests
// NeverAutomated_Given_).
//   1. Preflight (PreflightScope.Migrate): kubernetes — the current kubectl context answers, kind's
//      cluster exists, and the deploy parameters resolve (k8s-namespace names the namespace); aca —
//      `az login` and the subscription with its source; aca-neon — the direct Neon string only, no
//      `az login` and no pooled string. No aspire/helm/registry checks: none of them runs.
//   2. The published artifact (artifacts/aspire-output/<target>/efmigrations/web-migrations.sql, or the
//      web-migrations bundle for aca) must exist. A missing one is published (`aspire publish` for that
//      target) and the verb continues (task 393). A failed publish stops here and names `dev publish`.
//   3. Target specifics, all read-only so far:
//      compose — `<runtime> compose ls --format json` (runtime = ASPIRE_CONTAINER_RUNTIME, else docker;
//      never a hard-coded docker) picks the running project (--project-name, else the one from this
//      checkout, else the only one);
//      kubernetes — `kubectl --context <ctx> exec -i -n <k8s-namespace> statefulset/postgres-statefulset`;
//      aca — resource group (--resource-group, Azure__ResourceGroup, AppHost user secret
//      Azure:ResourceGroup), the one Flexible Server in it, the connection string from the postgres-kv
//      Key Vault secret (never printed; a missing role is refused with the pwsh grant), and the
//      operator's IPv4 (--client-ip, else api.ipify.org).
//      aca-neon — the published bundle with --connection set to the direct Neon string from preflight
//      secrets (never printed). No firewall rule, no Key Vault and no `az postgres`.
//   3a. Stale check (task 341, DeployOperate Design region): source migration ids vs the published script's;
//      missing ones print the warning before the prompt, --yes refuses on them unless --allow-stale, and the
//      report then says "relative to the published script". aca and aca-neon read the script beside the bundle, else skip.
//   4. The plan (the command in pwsh form, the script piped with Get-Content -Raw) is printed and
//      confirmed unless --yes; with stdin redirected and no --yes it refuses.
//   5. compose / kubernetes read __EFMigrationsHistory, pipe the script into psql inside the postgres
//      container (PGPASSWORD from the container's environment; quiet unless --verbose) — stdin is the
//      script, so plain passthrough, not a TTY — and read the history again. aca runs
//      DeployAca.RunAcaBundleAsync: create the operator-migrate firewall rule, run the bundle with
//      --connection (output streamed and captured for the summary), and delete the rule in finally; a failed
//      delete is reported from the finally with the command to run by hand, so it is printed even when
//      Ctrl+C propagates.
//      aca-neon runs only the bundle. The printed command replaces the connection string with the Neon
//      placeholder, not the Key Vault one.
//   6. The report (DeployMigrationHistory.BuildMigrationReport / BuildBundleReport: applied ids, "Up to date", or
//      where it failed), then one summary line: what ran against which target; the exit code is the tool's.
// The script and the bundle are idempotent (only pending migrations apply), so re-running is safe.
#endregion

namespace DevCli.Commands;

[NuruRoute("migrate", Description = "Apply the published idempotent migrations to a deployment's database (asks unless --yes; operator-run, never CI)")]
[NuruRouteExample("deploy migrate", Description = "psql the published script into the running compose stack's postgres")]
[NuruRouteExample("deploy migrate --target kubernetes", Description = "kubectl exec psql in statefulset/postgres-statefulset of the k8s-namespace parameter")]
[NuruRouteExample("deploy migrate --target aca --resource-group my-rg", Description = "Run the bundle through a temporary operator-migrate firewall rule (always deleted)")]
[NuruRouteExample("deploy migrate --target aca-neon", Description = "Run the bundle with the direct Neon connection string (no firewall rule)")]
[NuruRouteExample("deploy migrate --target kubernetes --yes", Description = "Migrate without prompting")]
[NuruRouteExample("deploy migrate --target kubernetes --verbose", Description = "Show psql's full transcript instead of only errors and the summary")]
internal sealed class DeployMigrateCommand : DeployGroup, ICommand<Unit>
{
  [Option("target", "t", Description = "Deploy target: compose | kubernetes | aca | aca-neon (default: compose, the AppHost's Publish:Target default)")]
  public string? Target { get; set; }

  [Option("yes", "y", Description = "Confirm without prompting")]
  public bool Yes { get; set; }

  [Option("allow-stale", Description = "With --yes: apply the published script even when the source has migrations it lacks (default: refuse)")]
  public bool AllowStale { get; set; }

  [Option("project-name", Description = "compose: the Compose project to migrate (default: the running project from this checkout, else the only one)")]
  public string? ProjectName { get; set; }

  [Option("resource-group", "g", Description = "aca: resource group (default: Azure__ResourceGroup, else the AppHost user secret Azure:ResourceGroup)")]
  public string? ResourceGroup { get; set; }

  [Option("verbose", Description = "Show the full transcript: psql's statement tags and NOTICEs (compose/kubernetes), the bundle's --verbose (aca and aca-neon)")]
  public bool Verbose { get; set; }

  [Option("client-ip", Description = "aca: your public IPv4 for the temporary firewall rule (default: what https://api.ipify.org reports)")]
  public string? ClientIp { get; set; }

  internal sealed class Handler : IRequestHandler<DeployMigrateCommand, Unit>
  {
    private const string Verb = "dev deploy migrate";
    private readonly ITerminal Terminal;
    private string BundleOutput = "";
    private bool Stale;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public async ValueTask<Unit> Handle(DeployMigrateCommand command, CancellationToken ct)
    {
      Environment.ExitCode = 0;
      if (!AppFeatures.Require(Terminal, Verb, AppFeatures.PostgresAppFeature)) return Unit.Value;

      DeployPreflight? deployPreflight = await AspireDeployPreflight.RunAsync(Terminal, Verb, command.Target, PreflightScope.MigratePreflightScope, ct);
      if (deployPreflight is null) return Unit.Value;

      string artifact = MigrationArtifactPath(deployPreflight);
      if (!File.Exists(artifact))
      {
        Terminal.WriteLine(DeployOperate.MissingPublishedOutputMessage(deployPreflight.DeployTarget, artifact));
        int publishExit = await AspirePublish.PublishFilesAsync(Terminal, deployPreflight.RepoRoot, deployPreflight.DeployTarget, ct);
        artifact = MigrationArtifactPath(deployPreflight);
        if (publishExit != 0 || !File.Exists(artifact))
        {
          Fail(DeployPipeline.FailureMessage(DeployPipeline.Publish, deployPreflight.DeployTarget, publishExit == 0 ? 1 : publishExit));
          return Unit.Value;
        }
      }

      string script = AspireDeploy.UsesMigrationBundle(deployPreflight.DeployTarget)
        ? Path.Combine(deployPreflight.RepoRoot, DeployOperate.PublishedOutputDirectory(deployPreflight.DeployTarget), DeployOperate.MigrationScript)
        : artifact;
      if (!await CheckStaleAsync(command, deployPreflight, script, ct)) return Unit.Value;

      if (deployPreflight.DeployTarget == AspireDeploy.ContainerAppsDeployTarget)
      {
        await MigrateContainerAppsAsync(command, deployPreflight, artifact, ct);
        return Unit.Value;
      }

      if (deployPreflight.DeployTarget == AspireDeploy.ContainerAppsNeonDeployTarget)
      {
        await MigrateNeonAsync(command, deployPreflight, artifact, ct);
        return Unit.Value;
      }

      string executable;
      string[] arguments;
      string[] historyArguments;
      string against;
      if (deployPreflight.DeployTarget == AspireDeploy.KubernetesDeployTarget)
      {
        string kubernetesNamespace = deployPreflight.Parameters.First(resolvedDeployParameter => resolvedDeployParameter.Name == AspireDeployParameters.KubernetesNamespaceParameter).Value;
        executable = "kubectl";
        arguments = DeployKubernetes.BuildKubectlMigrateArguments(deployPreflight.KubectlContext!, kubernetesNamespace, DeployMigrationHistory.PsqlScriptCommand(command.Verbose));
        historyArguments = DeployKubernetes.BuildKubectlMigrateArguments(deployPreflight.KubectlContext!, kubernetesNamespace, DeployMigrationHistory.PsqlHistoryCommand);
        against = $"context {deployPreflight.KubectlContext}, namespace {kubernetesNamespace}";
      }
      else
      {
        string runtime = AspireDeploy.ContainerRuntime(Environment.GetEnvironmentVariable(AspireDeploy.ContainerRuntimeVariable));
        string[] listArguments = DeployCompose.BuildComposeListArguments();
        CommandOutput? listCommandOutput = await AspireDeployPreflight.ProbeAsync(runtime, listArguments, ct);
        if (listCommandOutput is not { Success: true })
        {
          Fail($"`{runtime} compose ls` failed ({(listCommandOutput is null ? $"{runtime} is not on PATH" : AspireDeployCluster.FirstLine(listCommandOutput.Stderr, $"exit {listCommandOutput.ExitCode}"))}). "
            + $"{AspireDeploy.ContainerRuntimeVariable} selects the runtime; pass the project with --project-name if your runtime has no `compose ls`.");
          return Unit.Value;
        }

        ComposeProjectChoice composeProjectChoice = DeployCompose.ChooseComposeProject(
          DeployCompose.ParseComposeProjects(listCommandOutput.Stdout), command.ProjectName, deployPreflight.RepoRoot, runtime);
        if (composeProjectChoice.ComposeProject is null)
        {
          Fail(composeProjectChoice.Refusal!);
          return Unit.Value;
        }

        executable = runtime;
        arguments = DeployCompose.BuildComposeMigrateArguments(composeProjectChoice.ComposeProject, DeployMigrationHistory.PsqlScriptCommand(command.Verbose));
        historyArguments = DeployCompose.BuildComposeMigrateArguments(composeProjectChoice.ComposeProject, DeployMigrationHistory.PsqlHistoryCommand);
        against = $"Compose project {composeProjectChoice.ComposeProject.Name}";
      }

      Terminal.WriteLine($"{Verb} → {deployPreflight.DeployTarget.Name}");
      Terminal.WriteLine($"  {deployPreflight.Detail}");
      Terminal.WriteLine($"  Script:  {artifact}");
      Terminal.WriteLine($"  Runs:    {DeployOperate.BuildPipedCommandDisplay(artifact, executable, arguments)}");
      if (!Confirmed(command.Yes)) return Unit.Value;

      string[]? before = await ReadMigrationHistoryAsync(executable, historyArguments, deployPreflight.RepoRoot, ct);
      CommandOutput resultCommandOutput = await Shell.Builder(executable)
        .WithArguments(arguments)
        .WithStandardInput(await File.ReadAllTextAsync(artifact, ct))
        .WithWorkingDirectory(deployPreflight.RepoRoot)
        .WithNoValidation()
        .PassthroughAsync(ct);
      string[]? after = await ReadMigrationHistoryAsync(executable, historyArguments, deployPreflight.RepoRoot, ct);

      Report(DeployMigrationHistory.BuildMigrationReport(before, after, resultCommandOutput.ExitCode), resultCommandOutput.ExitCode);
      Summarize(deployPreflight.DeployTarget, $"{Path.GetFileName(artifact)} with psql", against, resultCommandOutput.ExitCode);
      return Unit.Value;
    }

    private async Task MigrateContainerAppsAsync(DeployMigrateCommand deployMigrateCommand, DeployPreflight deployPreflight, string bundle, CancellationToken cancellationToken)
    {
      string subscription = deployPreflight.AzureSubscriptionId!;
      string? environmentGroup = Environment.GetEnvironmentVariable(AspireDeployAzure.AzureResourceGroupVariable);
      ResourceGroupChoice resourceGroupChoice = DeployAca.ChooseResourceGroup(
        deployMigrateCommand.ResourceGroup,
        environmentGroup,
        string.IsNullOrWhiteSpace(deployMigrateCommand.ResourceGroup) && string.IsNullOrWhiteSpace(environmentGroup)
          ? await AspireDeployPreflight.ReadUserSecretAsync(deployPreflight.AppHostProject, DeployAca.AzureResourceGroupConfigurationKey, cancellationToken)
          : null);
      if (resourceGroupChoice.Name is null)
      {
        Fail(DeployAca.NoResourceGroupMessage(Verb, deployPreflight.AppHostProject));
        return;
      }

      string group = resourceGroupChoice.Name;
      CommandOutput? serversCommandOutput = await AspireDeployPreflight.ProbeAsync("az", DeployAca.BuildFlexibleServerListArguments(group, subscription), cancellationToken);
      string[] serverNames = serversCommandOutput?.Success == true
        ? serversCommandOutput.Stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        : [];
      if (serversCommandOutput is not { Success: true })
      {
        Fail($"`az postgres flexible-server list --resource-group {group}` failed ({AspireDeployCluster.FirstLine(serversCommandOutput?.Stderr ?? "", "az is not on PATH or timed out")}).");
        return;
      }

      if (serverNames.Length != 1)
      {
        Fail(DeployAca.NoFlexibleServerMessage(group, serverNames.Length));
        return;
      }

      string server = serverNames[0];
      CommandOutput? vaultsCommandOutput = await AspireDeployPreflight.ProbeAsync("az", DeployAca.BuildKeyVaultListArguments(group, subscription), cancellationToken);
      string? vault = DeployAca.ParseSingleValue(vaultsCommandOutput?.Success == true, vaultsCommandOutput?.Stdout ?? "");
      CommandOutput? secretCommandOutput = vault is null ? null : await AspireDeployPreflight.ProbeAsync("az", DeployAca.BuildConnectionStringArguments(vault, subscription), cancellationToken);
      string? connectionString = DeployAca.ParseSingleValue(secretCommandOutput?.Success == true, secretCommandOutput?.Stdout ?? "");
      if (connectionString is null)
      {
        Fail(DeployAca.ConnectionStringUnreadableMessage(group, vault));
        return;
      }

      string? clientIp = DeployAca.ChooseClientIp(deployMigrateCommand.ClientIp, string.IsNullOrWhiteSpace(deployMigrateCommand.ClientIp) ? await ProbeClientIpAsync(cancellationToken) : null);
      if (clientIp is null)
      {
        Fail(DeployAca.NoClientIpMessage(deployMigrateCommand.ClientIp));
        return;
      }

      ProcessStep createProcessStep = new("az", DeployAca.BuildFirewallRuleCreateArguments(group, server, subscription, clientIp));
      ProcessStep runProcessStep = new(bundle, DeployAca.BuildBundleArguments(connectionString, deployMigrateCommand.Verbose), Capture: true);
      ProcessStep deleteProcessStep = new("az", DeployAca.BuildFirewallRuleDeleteArguments(group, server, subscription));

      Terminal.WriteLine($"{Verb} → aca");
      Terminal.WriteLine($"  {deployPreflight.Detail}");
      Terminal.WriteLine($"  {resourceGroupChoice.Detail}");
      Terminal.WriteLine($"  Server:  {server} (connection string from Key Vault {vault}, not shown)");
      Terminal.WriteLine($"  Bundle:  {bundle}");
      Terminal.WriteLine($"  Firewall rule {DeployAca.FirewallRuleName} for {clientIp} is created for the run and always deleted afterwards.");
      if (!Confirmed(deployMigrateCommand.Yes)) return;

      AcaMigrationResult acaMigrationResult = await DeployAca.RunAcaBundleAsync(
        createProcessStep, runProcessStep, deleteProcessStep, (processStep, cancellationToken) => RunStepAsync(processStep, cancellationToken),
        reason => Terminal.WriteErrorLine(DeployAca.FirewallCleanupFailedMessage(group, server, subscription, reason).Red()),
        cancellationToken);

      Report(DeployMigrationHistory.BuildBundleReport(BundleOutput, acaMigrationResult.ExitCode), acaMigrationResult.ExitCode);
      Summarize(AspireDeploy.ContainerAppsDeployTarget, "the web-migrations bundle", $"server {server} in {group}", acaMigrationResult.ExitCode);
    }

    private async Task MigrateNeonAsync(DeployMigrateCommand deployMigrateCommand, DeployPreflight deployPreflight, string bundle, CancellationToken cancellationToken)
    {
      ResolvedDeployParameter? directResolvedDeployParameter = deployPreflight.Secrets?.FirstOrDefault(secretResolvedDeployParameter =>
        string.Equals(secretResolvedDeployParameter.Name, AspireDeploySecrets.NeonDirectConnectionStringParameter, StringComparison.Ordinal));
      if (directResolvedDeployParameter is null)
      {
        Fail($"Missing the direct Neon connection string ({AspireDeploySecrets.NeonDirectConnectionStringParameter}). "
          + "Set it in the AppHost user secrets or a Parameters__ environment variable, then re-run.");
        return;
      }

      ProcessStep runProcessStep = new(bundle, DeployAca.BuildBundleArguments(directResolvedDeployParameter.Value, deployMigrateCommand.Verbose), Capture: true);

      Terminal.WriteLine($"{Verb} → {AspireDeploy.ContainerAppsNeonDeployTarget.Name}");
      Terminal.WriteLine($"  {deployPreflight.Detail}");
      Terminal.WriteLine("  Connection: direct Neon connection string (not shown; no firewall rule)");
      Terminal.WriteLine($"  Bundle:  {bundle}");
      if (!Confirmed(deployMigrateCommand.Yes)) return;

      int exitCode = await RunStepAsync(runProcessStep, cancellationToken, DeployAca.NeonDirectConnectionPlaceholder);
      Report(DeployMigrationHistory.BuildBundleReport(BundleOutput, exitCode), exitCode);
      Summarize(AspireDeploy.ContainerAppsNeonDeployTarget, "the web-migrations bundle", "the direct Neon connection", exitCode);
    }

    private async Task<int> RunStepAsync(ProcessStep processStep, CancellationToken cancellationToken, string connectionPlaceholder = DeployAca.KeyVaultConnectionPlaceholder)
    {
      Terminal.WriteLine($"\n{processStep.Executable} {string.Join(' ', DeployAca.RedactConnection(processStep.Arguments, connectionPlaceholder).Select(DeployOperate.PwshQuote))}");
      ShellBuilder shellBuilder = Shell.Builder(processStep.Executable)
        .WithArguments([.. processStep.Arguments])
        .WithNoValidation();
      if (!processStep.Capture)
      {
        return (await shellBuilder.PassthroughAsync(cancellationToken)).ExitCode;
      }

      CommandOutput commandOutput = await shellBuilder.RunAndCaptureAsync(cancellationToken);
      BundleOutput = commandOutput.Stdout;
      return commandOutput.ExitCode;
    }

    private static async Task<string[]?> ReadMigrationHistoryAsync(string executable, string[] arguments, string repoRoot, CancellationToken cancellationToken)
    {
      CommandOutput commandOutput = await Shell.Builder(executable)
        .WithArguments(arguments)
        .WithWorkingDirectory(repoRoot)
        .WithTimeout(AspireDeployCluster.ProbeTimeout)
        .WithNoValidation()
        .CaptureAsync(cancellationToken);
      return DeployMigrationHistory.ParseMigrationHistory(commandOutput.ExitCode, commandOutput.Stdout, commandOutput.Stderr);
    }

    private async Task<bool> CheckStaleAsync(DeployMigrateCommand deployMigrateCommand, DeployPreflight deployPreflight, string script, CancellationToken cancellationToken)
    {
      string[] folders = DeployStaleScript.FindSourceMigrationFolders(deployPreflight.AppHostProject, deployPreflight.RepoRoot);
      if (folders.Length == 0) return true;

      if (!File.Exists(script))
      {
        Terminal.WriteLine(DeployStaleScript.BundleStaleCheckUnavailable);
        return true;
      }

      string[] missing = DeployStaleScript.MigrationsMissingFromScript(
        DeployStaleScript.ParseSourceMigrationIds(folders.SelectMany(Directory.EnumerateFiles)),
        DeployStaleScript.ParseScriptMigrationIds(await File.ReadAllTextAsync(script, cancellationToken)));
      if (missing.Length == 0) return true;

      Stale = true;
      Terminal.WriteErrorLine(DeployStaleScript.StaleScriptWarning(deployPreflight.DeployTarget, missing).Yellow());
      if (DeployStaleScript.RefuseStaleUnattended(Stale, deployMigrateCommand.Yes, deployMigrateCommand.AllowStale))
      {
        Fail(DeployStaleScript.StaleUnattendedRefusal(deployPreflight.DeployTarget));
        return false;
      }

      return true;
    }

    private void Report(string[] lines, int exitCode)
    {
      if (Stale && exitCode == 0) lines = DeployStaleScript.QualifyRelativeToPublishedScript(lines);
      Terminal.WriteLine("");
      foreach (string line in lines)
      {
        if (exitCode == 0) Terminal.WriteLine(line);
        else Terminal.WriteErrorLine(line.Red());
      }
    }

    private static async Task<string?> ProbeClientIpAsync(CancellationToken cancellationToken)
    {
      using System.Net.Http.HttpClient httpClient = new() { Timeout = TimeSpan.FromSeconds(10) };
      try
      {
        return await httpClient.GetStringAsync(DeployAca.ClientIpProbeUri, cancellationToken);
      }
      catch (Exception exception) when (exception is System.Net.Http.HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
      {
        return null;
      }
    }

    private bool Confirmed(bool yes)
    {
      if (yes) return true;
      if (Terminal.IsInputRedirected)
      {
        Fail(DeployOperate.MigrateConfirmationRefusal);
        return false;
      }

      Terminal.Write("Migrate? [y/N] ");
      string? answer = Terminal.ReadLine()?.Trim();
      if (string.Equals(answer, "y", StringComparison.OrdinalIgnoreCase) || string.Equals(answer, "yes", StringComparison.OrdinalIgnoreCase))
      {
        return true;
      }

      Fail(DeployOperate.MigrateDeclined);
      return false;
    }

    private void Summarize(DeployTarget deployTarget, string ran, string against, int exitCode)
    {
      string line = DeployOperate.BuildMigrateSummary(deployTarget, ran, against, exitCode);
      if (exitCode == 0)
      {
        Terminal.WriteLine(line.Green());
        return;
      }

      Terminal.WriteErrorLine(line.Red());
      Environment.ExitCode = exitCode;
    }

    private static string MigrationArtifactPath(DeployPreflight deployPreflight)
    {
      string artifact = Path.Combine(
        deployPreflight.RepoRoot, DeployOperate.PublishedOutputDirectory(deployPreflight.DeployTarget), DeployOperate.MigrationArtifact(deployPreflight.DeployTarget));
      if (OperatingSystem.IsWindows() && AspireDeploy.IsAzureContainerApps(deployPreflight.DeployTarget) && !File.Exists(artifact) && File.Exists(artifact + ".exe"))
      {
        return artifact + ".exe";
      }

      return artifact;
    }

    private void Fail(string message)
    {
      Terminal.WriteErrorLine(message.Red());
      Environment.ExitCode = 1;
    }
  }
}
