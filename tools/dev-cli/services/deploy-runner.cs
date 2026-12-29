#region Purpose
// The orchestration behind `dev deploy`: preflight, plan, confirmation, then the publish, deploy, migrate and
// smoke steps, stopping at the first non-zero exit.
#endregion

#region Design
// Deploying is deliberate, never a side effect of a merge (task 070-006). An operator runs this verb,
// or the app workflow's deploy job does on a published release or a manual dispatch (task 529), with
// --yes --no-browser and the values in the environment. No `dev workflow` mode calls it; CI on a push
// or pull request stops at `dev publish` plus its production-safety suites. Task 393 makes this the pit-of-success path. It runs
// DeployPipeline.RunAsync over DeployPipeline.Steps, stopping at the first non-zero exit
// and naming the verb that retries that step:
//   1. aspire publish into artifacts/aspire-output/<target> (files only; the safety suite stays on
//      `dev publish`) so the migrations bundle exists before anything is deployed.
//   2. For an ACA custom host, preflight already checked DNS before confirmation and publish.
//      Register the hostname and wait for its managed certificate before aspire deploy binds it.
//   3. migrate, only when the app includes PostgreSQL. Otherwise the step
//      is skipped and the skip line says so. The inner verb is `dev deploy migrate` with --yes,
//      because this confirmation already covered the pipeline. There is no --no-migrate flag.
//   4. smoke the two anonymous paths (/web-server/alive, /api/identity/sign-in-methods), then open
//      the ingress URL through DeployBrowser, the same launcher as `dev open` (DeploySmokeRunner).
//      --no-browser prints the URL and opens nothing. --yes does not change that.
// `dev publish`, `dev deploy migrate`, and `dev open` stay the one-step verbs.
// Preflight (services/aspire-deploy-preflight.cs): Aspire CLI 17.0+ (refused below that; a CLI older
// than Directory.Packages.props <AspireVersion> warns once, and the publish step does not repeat it);
// for kubernetes, Helm 4.2+, a
// current kubectl context whose API answers, which is printed — any context works, a local kind cluster
// included; for a kind context the kind cluster exists and the registry at registry-endpoint answers;
// this verb never creates a cluster. Deploy parameters (tasks 286, 288): every value-less AppHost parameter of
// the target (kubernetes: k8s-namespace, helm-release-name, registry-endpoint, registry-repository) must
// resolve — a Parameters__<name> env var, else the AppHost user secret Parameters:<name>, else the
// AppHost appsettings Parameters section, where the template commits all four — and is forwarded as
// `--Parameters:<name>=<value>` after `--`; missing ones are refused with the command to set each
// (forwarded values are printed and appear in argv, so they are never secrets). Compose prints the container runtime Aspire will use
// (ASPIRE_CONTAINER_RUNTIME, else docker); the verb itself calls no container CLI. For aca (task
// 070-007), `az login` and the subscription with its source, printed: the Azure__SubscriptionId
// environment variable, else the AppHost user secret Azure:SubscriptionId, else the az CLI's — only
// that fallback, and a user-secret subscription, are passed to `aspire deploy` as Azure__SubscriptionId.
// An environment value is inherited and not rewritten, so the az CLI never overrides a subscription
// the operator pinned. Production does not load AppHost user secrets, which is why the copy exists.
// Azure:Location and Azure:ResourceGroup are copied the same way when unset.
// aca-neon (task 317) uses the same Azure preflight and the same ACA environment. The Neon
// connection strings are secret parameters. A value found in appsettings is refused. They are not
// printed and not placed on the aspire command line. A user-secret value is copied into the aspire
// process environment as Parameters__<name> because Production does not load user secrets.
// The passkey host (Parameters:passkey-rp-host) is a hostname, not a secret. A user-secret value is
// copied the same way and handed to aspire publish and aspire deploy. A value that is not a bare DNS
// name refuses the deploy.
// PublishEnvironment hands publish the same passkey host and Entra settings as deploy. Before
// confirmation, deploy preflight refuses a client id without a real secret. The client secret has
// no published default. aca-neon warns (and continues) when the Neon host's AWS region is far from
// Azure:Location. The warning does not print the connection string.
// Confirmation: --yes deploys with `--non-interactive`. Without --yes the plan (with the forwarded
// parameters) and the step list are printed and the operator is asked; when stdin is not a terminal
// there is nobody to ask, so it refuses instead of assuming yes; any answer but y/yes cancels with
// nothing run. aspire deploy runs with TTY passthrough (it inherits the terminal), so any prompt
// Aspire still shows — e.g. an optional parameter, or aca's location and resource group — works
// interactively; a piped stdin would make Aspire fail "non-interactive mode" instead of asking.
// The migrate step is handed in by the endpoint (migrate), so this service does not depend on a command
// class. Pure step text lives in services/deploy-pipeline.cs (dev-cli-tests). The smoke step is
// services/deploy-smoke-runner.cs; its HTTP calls live in services/deploy-smoke.cs and are not compiled
// into the test project.
#endregion

namespace DevCli.Services;

internal static class DeployRunner
{
  internal static async Task RunAsync(
    ITerminal terminal,
    string? target,
    bool yes,
    bool noBrowser,
    Func<string, CancellationToken, Task> migrate,
    CancellationToken cancellationToken)
  {
    Environment.ExitCode = 0;

    DeployPreflight? deployPreflight = await AspireDeployPreflight.RunAsync(terminal, "dev deploy", target, PreflightScope.DeployPreflightScope, cancellationToken);
    if (deployPreflight is null) return;

    bool hasDatabase = AppFeatures.IsPresent(deployPreflight.RepoRoot, AppFeatures.PostgresAppFeature);
    foreach (string line in AspireDeployText.BuildDeployPlanLines(
      deployPreflight.AppHostProject, deployPreflight.DeployTarget, deployPreflight.Detail, deployPreflight.Parameters, deployPreflight.Secrets ?? []))
    {
      terminal.WriteLine(line);
    }

    terminal.WriteLine("Steps: " + string.Join(" → ", DeployPipeline.Steps(hasDatabase)));
    string? passkeyHost = PasskeyHost(deployPreflight);
    if (passkeyHost is not null)
    {
      terminal.WriteLine($"Passkey host: {passkeyHost} (Parameters:{AspireDeployParameters.PasskeyRpHostParameter})");
    }

    List<AcaDomainDeployment> domains = [];
    foreach (string host in deployPreflight.CustomHosts ?? [])
    {
      AcaDomainDeployment? acaDomainDeployment = await AcaDomainDeployment.CheckAsync(terminal, deployPreflight, host, cancellationToken);
      if (acaDomainDeployment is null)
      {
        Environment.ExitCode = 1;
        return;
      }

      domains.Add(acaDomainDeployment);
    }

    if (!yes)
    {
      if (terminal.IsInputRedirected)
      {
        terminal.WriteErrorLine(AspireDeployText.DeployConfirmationRefusal.Red());
        Environment.ExitCode = 1;
        return;
      }

      if (!Confirm(terminal, hasDatabase, noBrowser))
      {
        terminal.WriteErrorLine(AspireDeployText.DeployDeclined.Red());
        Environment.ExitCode = 1;
        return;
      }
    }

    int pipelineExit = await DeployPipeline.RunAsync(hasDatabase, RunStepAsync, cancellationToken);
    if (pipelineExit != 0 && Environment.ExitCode == 0)
    {
      Environment.ExitCode = pipelineExit;
    }

    return;

    async Task<int> RunStepAsync(string step, CancellationToken cancellationToken)
    {
      switch (step)
      {
        case DeployPipeline.Publish:
        {
          terminal.WriteLine(DeployPipeline.StepBanner(DeployPipeline.Publish, deployPreflight.DeployTarget));
          int publishExit = await AspirePublish.PublishFilesAsync(
            terminal, deployPreflight.RepoRoot, deployPreflight.DeployTarget, cancellationToken, AspireDeployEnvironment.PublishEnvironment(deployPreflight.AspireEnvironment),
            warnWhenOlder: false);
          if (publishExit != 0)
          {
            Stop(terminal, DeployPipeline.FailureMessage(DeployPipeline.Publish, deployPreflight.DeployTarget, publishExit), publishExit);
            return Environment.ExitCode;
          }

          return 0;
        }
        case DeployPipeline.Deploy:
        {
          terminal.WriteLine(DeployPipeline.StepBanner(DeployPipeline.Deploy, deployPreflight.DeployTarget));
          foreach (AcaDomainDeployment acaDomainDeployment in domains)
          {
            if (!await acaDomainDeployment.PrepareAsync(terminal, cancellationToken)) return 1;
          }

          ShellBuilder aspireShellBuilder = Shell.Builder("aspire")
            .WithArguments(AspireDeploy.BuildDeployArguments(
              deployPreflight.AppHostProject, deployPreflight.DeployTarget, nonInteractive: yes, deployPreflight.Parameters, deployPreflight.Secrets ?? []))
            .WithWorkingDirectory(deployPreflight.RepoRoot)
            .WithNoValidation();
          foreach ((string name, string value) in deployPreflight.AspireEnvironment)
          {
            aspireShellBuilder = aspireShellBuilder.WithEnvironmentVariable(name, value);
          }

          CommandOutput deployCommandOutput = await aspireShellBuilder.TtyPassthroughAsync(cancellationToken);
          if (!deployCommandOutput.Success)
          {
            int deployExit = deployCommandOutput.ExitCode == 0 ? 1 : deployCommandOutput.ExitCode;
            Stop(terminal, DeployPipeline.FailureMessage(DeployPipeline.Deploy, deployPreflight.DeployTarget, deployExit), deployExit);
            return Environment.ExitCode;
          }

          if (!hasDatabase)
          {
            terminal.WriteLine(DeployPipeline.SkipMigrateMessage(deployPreflight.DeployTarget).Yellow());
          }

          return 0;
        }
        case DeployPipeline.Migrate:
        {
          terminal.WriteLine(DeployPipeline.StepBanner(DeployPipeline.Migrate, deployPreflight.DeployTarget));
          await migrate(deployPreflight.DeployTarget.Name, cancellationToken);
          if (Environment.ExitCode != 0)
          {
            Stop(terminal,
              DeployPipeline.FailureMessage(DeployPipeline.Migrate, deployPreflight.DeployTarget, Environment.ExitCode),
              Environment.ExitCode);
            return Environment.ExitCode;
          }

          return 0;
        }
        case DeployPipeline.Smoke:
        {
          terminal.WriteLine(DeployPipeline.StepBanner(DeployPipeline.Smoke, deployPreflight.DeployTarget));
          DeploySmokeResult deploySmokeResult = await DeploySmokeRunner.SmokeAsync(terminal, deployPreflight, noBrowser, cancellationToken);
          if (!deploySmokeResult.Ok)
          {
            Stop(terminal, DeployPipeline.FailureMessage(DeployPipeline.Smoke, deployPreflight.DeployTarget, 1, deploySmokeResult.AttemptedPaths), 1);
            return Environment.ExitCode;
          }

          return 0;
        }
        default:
        {
          Stop(terminal, DeployPipeline.FailureMessage(step, deployPreflight.DeployTarget, 1), 1);
          return Environment.ExitCode;
        }
      }
    }
  }

  private static bool Confirm(ITerminal terminal, bool hasDatabase, bool noBrowser)
  {
    terminal.Write(DeployPipeline.ConfirmPrompt(hasDatabase, noBrowser));
    string? answer = terminal.ReadLine();
    return string.Equals(answer?.Trim(), "y", StringComparison.OrdinalIgnoreCase)
      || string.Equals(answer?.Trim(), "yes", StringComparison.OrdinalIgnoreCase);
  }

  private static string? PasskeyHost(DeployPreflight deployPreflight)
  {
    string variable = AspireDeployParameters.ParameterEnvironmentVariable(AspireDeployParameters.PasskeyRpHostParameter);
    string? value = Environment.GetEnvironmentVariable(variable)
      ?? deployPreflight.AspireEnvironment.GetValueOrDefault(variable);
    if (string.IsNullOrWhiteSpace(value))
    {
      return null;
    }

    string host = value.Trim();
    return string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) ? null : host;
  }

  private static void Stop(ITerminal terminal, string message, int exitCode)
  {
    terminal.WriteErrorLine(message.Red());
    Environment.ExitCode = exitCode == 0 ? 1 : exitCode;
  }
}
