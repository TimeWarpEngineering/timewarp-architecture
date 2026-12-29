#region Purpose
// `dev deprovision [--target compose|kubernetes|aca|aca-neon] [--yes]`: the operator's manual `aspire destroy` of a
// deployment `dev deploy` made. Deletes the deployment's data. Never run by CI.
#endregion

#region Design
// Thin wrapper over
//   aspire destroy --apphost <csproj> --environment Production [--yes --non-interactive] -- --Publish:Target=<t> [--Parameters:<name>=<value> …]
// (task 070-006), in this order:
//   1. Preflight shared with `dev deploy` (Aspire CLI 17.0+; kubernetes: Helm 4.2+, the printed kubectl
//      context answering and, for kind, its cluster existing; aca: `az login` and the printed
//      subscription, so the operator sees what they are about to hit). Deploy parameters (task 286) are
//      resolved best-effort the same way as `dev deploy` (Parameters__<name> env var, else AppHost user
//      secret Parameters:<name>) and every one that is set is printed and forwarded as
//      `--Parameters:<name>=<value>` after `--`, in case `aspire destroy`'s pipeline resolves parameters
//      (with `--non-interactive` an unset one could not be prompted). A missing one is never refused —
//      destroy works from Aspire's recorded deployment state — and the registry is not probed.
//   2. Confirmation is Aspire's: without --yes `aspire destroy` asks itself (it runs with TTY passthrough
//      so the prompt reaches the terminal); with no terminal and no
//      --yes there is nobody to ask, so the verb refuses (as `dev deploy` does) instead of assuming yes.
//   3. aspire destroy. On failure print the manual removal for the target and exit with Aspire's exit
//      code: `aspire destroy` only knows deployments recorded on the machine that deployed. The verb
//      never runs a destructive fallback itself and never inspects Aspire's deployment state.
//   4. On success for kubernetes, print how to check the postgres claim is gone; for aca, how to purge
//      the soft-deleted Key Vault (it keeps its name reserved, blocking a redeploy into the same group).
//      On failure for aca the manual removal is `az group delete` (az asks) plus that purge — task 070-007.
//      aca-neon has no Key Vault: success and failure both say the Neon project is not deleted.
//      Both ACA targets remind the operator to remove the configured host's DNS records after
//      either successful destruction or manual removal.
// Runtime neutrality: Compose teardown is Aspire's (honours ASPIRE_CONTAINER_RUNTIME); the runtime
// name only appears in the printed manual commands.
// Pure argument and text helpers live in services/deploy/ (AspireDeploy and its siblings; dev-cli-tests).
#endregion

namespace DevCli.Commands;

[NuruRoute("deprovision", Description = "Destroy a deployment with `aspire destroy` (deletes its data; Aspire asks unless --yes; operator-run, never CI)")]
[NuruRouteExample("deprovision", Description = "Preflight, then aspire destroy the compose deployment (Aspire asks for confirmation)")]
[NuruRouteExample("deprovision --target aca", Description = "aspire destroy the Azure deployment, then print the Key Vault purge")]
[NuruRouteExample("deprovision --target aca-neon", Description = "aspire destroy the Azure deployment; the Neon project is not deleted")]
[NuruRouteExample("deprovision --target kubernetes --yes", Description = "Uninstall the Helm release without prompting")]
internal sealed class DeprovisionCommand : ICommand<Unit>
{
  [Option("target", "t", Description = "Publish target: compose | kubernetes | aca | aca-neon (default: compose, the AppHost's Publish:Target default)")]
  public string? Target { get; set; }

  [Option("yes", "y", Description = "Confirm without prompting and run aspire destroy --yes --non-interactive")]
  public bool Yes { get; set; }

  internal sealed class Handler : IRequestHandler<DeprovisionCommand, Unit>
  {
    private readonly ITerminal Terminal;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public async ValueTask<Unit> Handle(DeprovisionCommand command, CancellationToken ct)
    {
      Environment.ExitCode = 0;

      DeployPreflight? deployPreflight = await AspireDeployPreflight.RunAsync(Terminal, "dev deprovision", command.Target, PreflightScope.DeprovisionPreflightScope, ct);
      if (deployPreflight is null) return Unit.Value;
      Terminal.WriteLine(deployPreflight.Detail);
      foreach (string line in AspireDeployParameters.BuildParameterLines(deployPreflight.Parameters))
      {
        Terminal.WriteLine(line);
      }

      if (!command.Yes && Terminal.IsInputRedirected)
      {
        Terminal.WriteErrorLine(AspireDeployText.DestroyConfirmationRefusal.Red());
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      ShellBuilder aspireShellBuilder = Shell.Builder("aspire")
        .WithArguments(AspireDeploy.BuildDestroyArguments(deployPreflight.AppHostProject, deployPreflight.DeployTarget, command.Yes, deployPreflight.Parameters))
        .WithWorkingDirectory(deployPreflight.RepoRoot)
        .WithNoValidation();
      foreach ((string name, string value) in deployPreflight.AspireEnvironment)
      {
        aspireShellBuilder = aspireShellBuilder.WithEnvironmentVariable(name, value);
      }

      CommandOutput destroyCommandOutput = await aspireShellBuilder.TtyPassthroughAsync(ct);

      if (!destroyCommandOutput.Success)
      {
        Terminal.WriteErrorLine($"aspire destroy failed (exit {destroyCommandOutput.ExitCode}).".Red());
        string runtime = AspireDeploy.ContainerRuntime(Environment.GetEnvironmentVariable(AspireDeploy.ContainerRuntimeVariable));
        foreach (string line in AspireDeployText.BuildManualCleanupLines(deployPreflight.DeployTarget, runtime, deployPreflight.CustomHosts))
        {
          Terminal.WriteLine(line);
        }

        Environment.ExitCode = destroyCommandOutput.ExitCode == 0 ? 1 : destroyCommandOutput.ExitCode;
        return Unit.Value;
      }

      foreach (string line in AspireDeployText.BuildPostDestroyLines(deployPreflight.DeployTarget, deployPreflight.CustomHosts))
      {
        Terminal.WriteLine(line);
      }

      Terminal.WriteLine($"\n{deployPreflight.DeployTarget.Name} deployment destroyed.".Green());
      return Unit.Value;
    }
  }
}
