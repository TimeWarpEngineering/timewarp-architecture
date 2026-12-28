#region Purpose
// `dev open [--target compose|kubernetes|aca|aca-neon] [--port <n>] [--no-browser]`: open the app a `dev deploy`
// made in the browser — forwarding the kind ingress controller when it has no external address.
#endregion

#region Design
// The verb is `open`, not `run`: `dev run` already starts the AppHost locally (task 287). Operator-run;
// nothing here deploys or changes the deployment. Per target:
//   - kubernetes: the shared preflight (PreflightScope.Open: the current kubectl context answers and,
//     for kind, the cluster exists; no aspire/helm/registry checks). Reads the ingress controller's
//     Service (default the kind recipe's ingress-nginx / ingress-nginx-controller; --controller-namespace /
//     --controller-service override). An external LoadBalancer address is opened directly; otherwise
//     `kubectl port-forward` runs in the foreground with a real TTY (TtyPassthroughAsync — it streams),
//     the browser opens once localhost:<port> accepts connections (within 30s, else the URL is
//     printed), and Ctrl+C stops the forward. The port is --port, else the app's ingress-port parameter
//     (task 311: committed in the AppHost appsettings.json, one per generated app),
//     resolved like dev deploy's parameters; it is checked free first so the refusal can suggest --port
//     instead of kubectl's error.
//   - compose: http://localhost:<port> — --port, else INGRESS_PORT in the published .env, else the
//     ingress-port parameter resolved like dev deploy's parameters. No forwarding: the ingress
//     publishes the host port itself.
// Neither target has a hard-coded port: with no --port and no ingress-port anywhere the verb refuses
// (DeployKubernetes.NoIngressPortMessage) instead of guessing a shared default such as 8080.
//   - aca: open HTTPS on the live SniEnabled domain, falling back to the Azure FQDN during
//     registration or without a binding. Query the external app named ingress, or web-server with
//     no yarp flag (task 527), from `az containerapp list … --query` (DeployAca.BuildPublicAppArguments),
//     in the preflight's subscription and the resource group
//     from --resource-group, Azure__ResourceGroup or the AppHost user secret Azure:ResourceGroup.
//   - aca-neon uses the same lookup. It does not open the Neon console.
// Browser: DeployBrowser.OpenAsync, shared with `dev deploy`. Candidates come from
// DeployBrowserChoice.BrowserLaunchers (WSL: wslview, then explorer.exe, then xdg-open). --no-browser,
// a non-interactive terminal, or no launcher on PATH prints the URL and is not a failure.
// Pure decisions live in services/deploy/ (DeployOperate and its siblings; dev-cli-tests).
// OpenKubernetesAsync treats a signal exit as the normal Ctrl+C end of the forward.
#endregion

namespace DevCli.Commands;

[NuruRoute("open", Description = "Open the deployed app in the browser (kubernetes: port-forwards the ingress controller unless it has an external address; operator-run)")]
[NuruRouteExample("open --target kubernetes", Description = "Forward localhost:<ingress-port> (the ingress-port parameter committed in the AppHost appsettings.json) to the kind ingress-nginx controller and open the browser (Ctrl+C stops the forward)")]
[NuruRouteExample("open --target kubernetes --port 9090", Description = "Forward a different local port than ingress-port")]
[NuruRouteExample("open", Description = "Open the compose deployment at http://localhost:<ingress-port>")]
[NuruRouteExample("open --target aca --no-browser", Description = "Print the public container app's https URL (ingress, or web-server without the yarp flag)")]
[NuruRouteExample("open --target aca-neon --no-browser", Description = "Print the public container app's https URL for the Neon deployment")]
internal sealed class OpenCommand : ICommand<Unit>
{
  [Option("target", "t", Description = "Deploy target: compose | kubernetes | aca | aca-neon (default: compose, the AppHost's Publish:Target default)")]
  public string? Target { get; set; }

  [Option("port", Description = "Local port (default: the ingress-port parameter committed in the AppHost appsettings.json); kubernetes forwards it, compose opens it")]
  public string? Port { get; set; }

  [Option("no-browser", Description = "Print the URL instead of opening a browser")]
  public bool NoBrowser { get; set; }

  [Option("controller-namespace", Description = "kubernetes: namespace of the ingress controller Service (default ingress-nginx)")]
  public string? ControllerNamespace { get; set; }

  [Option("controller-service", Description = "kubernetes: ingress controller Service name (default ingress-nginx-controller)")]
  public string? ControllerService { get; set; }

  [Option("resource-group", "g", Description = "aca and aca-neon: resource group (default: Azure__ResourceGroup, else the AppHost user secret Azure:ResourceGroup)")]
  public string? ResourceGroup { get; set; }

  internal sealed class Handler : IRequestHandler<OpenCommand, Unit>
  {
    private const int ListenerTimeoutSeconds = 30;
    private readonly ITerminal Terminal;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public async ValueTask<Unit> Handle(OpenCommand command, CancellationToken ct)
    {
      Environment.ExitCode = 0;
      bool needsIngress = AspireDeploy.ServesThroughIngress(command.Target);
      if (needsIngress && !AppFeatures.Require(Terminal, "dev open on compose or kubernetes", AppFeatures.YarpAppFeature)) return Unit.Value;

      DeployPreflight? deployPreflight = await AspireDeployPreflight.RunAsync(Terminal, "dev open", command.Target, PreflightScope.OpenPreflightScope, ct);
      if (deployPreflight is null) return Unit.Value;
      Terminal.WriteLine(deployPreflight.Detail);

      if (deployPreflight.DeployTarget == AspireDeploy.KubernetesDeployTarget)
      {
        await OpenKubernetesAsync(command, deployPreflight, ct);
      }
      else if (AspireDeploy.IsAzureContainerApps(deployPreflight.DeployTarget))
      {
        await OpenContainerAppsAsync(command, deployPreflight, ct);
      }
      else
      {
        await OpenComposeAsync(command, deployPreflight, ct);
      }

      return Unit.Value;
    }

    private async Task OpenKubernetesAsync(OpenCommand openCommand, DeployPreflight deployPreflight, CancellationToken cancellationToken)
    {
      ResolvedDeployParameter? resolvedDeployParameter = string.IsNullOrWhiteSpace(openCommand.Port)
        ? await AspireDeployPreflight.ResolveParameterAsync(deployPreflight.AppHostProject, DeployOperate.IngressPortParameter, cancellationToken)
        : null;
      (int? port, string portDetail) = DeployKubernetes.ChooseForwardPort(openCommand.Port, resolvedDeployParameter, deployPreflight.AppHostProject);
      if (port is null)
      {
        Fail(portDetail);
        return;
      }

      Terminal.WriteLine($"Ingress port: {port} ({portDetail})");

      string context = deployPreflight.KubectlContext!;
      string controllerNamespace = string.IsNullOrWhiteSpace(openCommand.ControllerNamespace) ? DeployKubernetes.IngressControllerNamespace : openCommand.ControllerNamespace.Trim();
      string controllerService = string.IsNullOrWhiteSpace(openCommand.ControllerService) ? DeployKubernetes.IngressControllerService : openCommand.ControllerService.Trim();

      CommandOutput? serviceCommandOutput = await AspireDeployPreflight.ProbeAsync(
        "kubectl", DeployKubernetes.BuildControllerServiceArguments(context, controllerNamespace, controllerService), cancellationToken);
      if (serviceCommandOutput is not { Success: true })
      {
        string reason = serviceCommandOutput switch
        {
          null => "kubectl is not on PATH",
          { TimedOut: true } => $"timed out after {AspireDeployCluster.ProbeTimeout.TotalSeconds:0}s",
          _ => AspireDeployCluster.FirstLine(serviceCommandOutput.Stderr, $"exit {serviceCommandOutput.ExitCode}"),
        };
        Fail(DeployKubernetes.ControllerServiceMissingMessage(context, controllerNamespace, controllerService, reason));
        return;
      }

      OpenPlan openPlan = DeployKubernetes.DecideKubernetesOpen(
        DeployKubernetes.ParseLoadBalancerAddress(serviceCommandOutput.Stdout), controllerNamespace, controllerService, port.Value);
      Terminal.WriteLine(openPlan.Detail);
      if (!openPlan.PortForward)
      {
        await DeployBrowser.OpenAsync(Terminal, openPlan.Url, openCommand.NoBrowser, cancellationToken);
        return;
      }

      if (!IsPortFree(port.Value))
      {
        Fail(DeployKubernetes.PortInUseMessage(port.Value));
        return;
      }

      string[] forwardArguments = DeployKubernetes.BuildPortForwardArguments(context, controllerNamespace, controllerService, port.Value);
      Terminal.WriteLine($"kubectl {string.Join(' ', forwardArguments)}");
      Task<CommandOutput> forward = Shell.Builder("kubectl")
        .WithArguments(forwardArguments)
        .WithNoValidation()
        .TtyPassthroughAsync(cancellationToken);

      if (await WaitForListenerAsync(port.Value, forward, cancellationToken))
      {
        await DeployBrowser.OpenAsync(Terminal, openPlan.Url, openCommand.NoBrowser, cancellationToken);
      }
      else if (!forward.IsCompleted && !cancellationToken.IsCancellationRequested)
      {
        Terminal.WriteLine(DeployKubernetes.ForwardNotReadyMessage(openPlan.Url, ListenerTimeoutSeconds).Yellow());
      }

      CommandOutput resultCommandOutput;
      try
      {
        resultCommandOutput = await forward;
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
        return;
      }

      if (!resultCommandOutput.Success && !cancellationToken.IsCancellationRequested && resultCommandOutput.ExitCode is not (130 or -1))
      {
        Fail($"kubectl port-forward failed (exit {resultCommandOutput.ExitCode}).", resultCommandOutput.ExitCode);
      }
    }

    private async Task OpenComposeAsync(OpenCommand openCommand, DeployPreflight deployPreflight, CancellationToken cancellationToken)
    {
      if (!string.IsNullOrWhiteSpace(openCommand.Port) && DeployKubernetes.ParsePort(openCommand.Port, "--port").Error is { } portError)
      {
        Fail(portError);
        return;
      }

      string envFile = Path.Combine(deployPreflight.RepoRoot, DeployOperate.PublishedOutputDirectory(deployPreflight.DeployTarget), ".env");
      string? envValue = File.Exists(envFile) ? DeployCompose.ParseEnvValue(await File.ReadAllTextAsync(envFile, cancellationToken), DeployOperate.IngressPortVariable) : null;
      ResolvedDeployParameter? resolvedDeployParameter = envValue is null && string.IsNullOrWhiteSpace(openCommand.Port)
        ? await AspireDeployPreflight.ResolveParameterAsync(deployPreflight.AppHostProject, DeployOperate.IngressPortParameter, cancellationToken)
        : null;
      (string? port, string? source) = DeployCompose.ChooseComposePort(openCommand.Port, envValue, resolvedDeployParameter);
      if (port is null)
      {
        Fail(DeployKubernetes.NoIngressPortMessage(deployPreflight.AppHostProject));
        return;
      }

      if (DeployKubernetes.ParsePort(port, source!).Error is { } sourceError)
      {
        Fail(sourceError);
        return;
      }

      Terminal.WriteLine($"Ingress port: {port} ({source})");
      await DeployBrowser.OpenAsync(Terminal, $"http://localhost:{port}", openCommand.NoBrowser, cancellationToken);
    }

    private async Task OpenContainerAppsAsync(OpenCommand openCommand, DeployPreflight deployPreflight, CancellationToken cancellationToken)
    {
      ResourceGroupChoice resourceGroupChoice = DeployAca.ChooseResourceGroup(
        openCommand.ResourceGroup,
        Environment.GetEnvironmentVariable(AspireDeployAzure.AzureResourceGroupVariable),
        string.IsNullOrWhiteSpace(openCommand.ResourceGroup) && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(AspireDeployAzure.AzureResourceGroupVariable))
          ? await AspireDeployPreflight.ReadUserSecretAsync(deployPreflight.AppHostProject, DeployAca.AzureResourceGroupConfigurationKey, cancellationToken)
          : null);
      if (resourceGroupChoice.Name is null)
      {
        Fail(DeployAca.NoResourceGroupMessage("dev open", deployPreflight.AppHostProject));
        return;
      }

      Terminal.WriteLine(resourceGroupChoice.Detail);
      string[] arguments = DeployAca.BuildPublicAppArguments(resourceGroupChoice.Name, deployPreflight.AzureSubscriptionId!);
      CommandOutput? listCommandOutput = await AspireDeployPreflight.ProbeAsync("az", arguments, cancellationToken);
      AcaPublicApp? acaPublicApp = DeployAca.ParsePublicApp(listCommandOutput?.Success == true, listCommandOutput?.Stdout ?? "");
      if (acaPublicApp is null)
      {
        string reason = listCommandOutput?.TimedOut == true
          ? AspireDeployCluster.ProbeTimedOutMessage("az", arguments)
          : DeployAca.NoPublicAppReason(listCommandOutput?.Success == true, listCommandOutput?.Stdout ?? "", listCommandOutput is null ? "az is not on PATH" : AspireDeployCluster.FirstLine(listCommandOutput.Stderr, $"exit {listCommandOutput.ExitCode}"));
        Fail($"Could not read the public container app's FQDN (`az {string.Join(' ', arguments)}`: {reason}). Is the app deployed to {resourceGroupChoice.Name}?");
        return;
      }

      Terminal.WriteLine($"Public container app: {acaPublicApp.Name}");
      await DeployBrowser.OpenAsync(Terminal, $"https://{acaPublicApp.OpenHost}", openCommand.NoBrowser, cancellationToken);
    }

    private static bool IsPortFree(int port)
    {
      try
      {
        using TcpListener tcpListener = new(IPAddress.Loopback, port);
        tcpListener.Start();
        tcpListener.Stop();
        return true;
      }
      catch (SocketException)
      {
        return false;
      }
    }

    private static async Task<bool> WaitForListenerAsync(int port, Task forward, CancellationToken cancellationToken)
    {
      DateTime deadline = DateTime.UtcNow.AddSeconds(ListenerTimeoutSeconds);
      while (DateTime.UtcNow < deadline && !forward.IsCompleted && !cancellationToken.IsCancellationRequested)
      {
        try
        {
          using TcpClient tcpClient = new();
          await tcpClient.ConnectAsync(IPAddress.Loopback, port, cancellationToken);
          return true;
        }
        catch (SocketException)
        {
          await Task.Delay(250, cancellationToken).ContinueWith(_ => { }, TaskScheduler.Default);
        }
        catch (OperationCanceledException)
        {
          return false;
        }
      }

      return false;
    }

    private void Fail(string message, int exitCode = 1)
    {
      Terminal.WriteErrorLine(message.Red());
      Environment.ExitCode = exitCode == 0 ? 1 : exitCode;
    }
  }
}
