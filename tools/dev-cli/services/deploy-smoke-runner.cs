#region Purpose
// The smoke step of `dev deploy`: find the deployed ingress URL per target, smoke it, and open it.
#endregion

#region Design
// Process half of the smoke step (the pure step text is services/deploy-pipeline.cs, tested by
// dev-cli-tests; the HTTP calls are services/deploy-smoke.cs). Compose uses http://localhost:<ingress-port>.
// ACA probes HTTPS on the configured custom host even if the binding is missing, so a broken
// deploy fails smoke. Without that setting it probes the external app's Azure FQDN.
// Kubernetes with an
// external address is that address. Kubernetes without an external address smokes through a
// temporary kubectl port-forward that is cancelled after the checks, prints the
// `dev open --target kubernetes` hint, and does not keep a foreground forward. Smoke retries a cold
// start. It never requests /api/health. After a passing smoke the URL is opened through
// DeployBrowser, the same launcher as `dev open`; --no-browser prints the URL and opens nothing, and
// no terminal, or no opener on PATH, prints the URL and is not a failure. The port-forward and the az
// and kubectl probes are wrappers of the real tools (Amuru); nothing reconstructs their internals.
// The temporary forward stops by cancelling its token. The hint names dev open,
// which is the command that keeps a foreground forward.
#endregion

namespace DevCli.Services;

internal static class DeploySmokeRunner
{
  private const int ListenerTimeoutSeconds = 30;

  internal static async Task<DeploySmokeResult> SmokeAsync(ITerminal terminal, DeployPreflight deployPreflight, bool noBrowser, CancellationToken cancellationToken)
  {
    if (AspireDeploy.IsAzureContainerApps(deployPreflight.DeployTarget))
    {
      return await SmokeContainerAppsAsync(terminal, deployPreflight, noBrowser, cancellationToken);
    }

    if (deployPreflight.DeployTarget == AspireDeploy.KubernetesDeployTarget)
    {
      return await SmokeKubernetesAsync(terminal, deployPreflight, noBrowser, cancellationToken);
    }

    return await SmokeComposeAsync(terminal, deployPreflight, noBrowser, cancellationToken);
  }

  private static async Task<DeploySmokeResult> SmokeComposeAsync(ITerminal terminal, DeployPreflight deployPreflight, bool noBrowser, CancellationToken cancellationToken)
  {
    string envFile = Path.Combine(deployPreflight.RepoRoot, DeployOperate.PublishedOutputDirectory(deployPreflight.DeployTarget), ".env");
    string? envValue = File.Exists(envFile)
      ? DeployCompose.ParseEnvValue(await File.ReadAllTextAsync(envFile, cancellationToken), DeployOperate.IngressPortVariable)
      : null;
    ResolvedDeployParameter? resolvedDeployParameter = envValue is null
      ? await AspireDeployPreflight.ResolveParameterAsync(deployPreflight.AppHostProject, DeployOperate.IngressPortParameter, cancellationToken)
      : null;
    (string? port, string? source) = DeployCompose.ChooseComposePort(null, envValue, resolvedDeployParameter);
    if (port is null)
    {
      terminal.WriteErrorLine(DeployKubernetes.NoIngressPortMessage(deployPreflight.AppHostProject).Red());
      return DeploySmokeResult.BeforeRequest();
    }

    if (DeployKubernetes.ParsePort(port, source!).Error is { } portError)
    {
      terminal.WriteErrorLine(portError.Red());
      return DeploySmokeResult.BeforeRequest();
    }

    string url = $"http://localhost:{port}";
    terminal.WriteLine($"Ingress port: {port} ({source})");
    DeploySmokeResult deploySmokeResult = await SmokeAtAsync(terminal, url, cancellationToken);
    if (deploySmokeResult.Ok)
    {
      await AnnounceAsync(terminal, deployPreflight.DeployTarget, url, noBrowser, cancellationToken);
    }

    return deploySmokeResult;
  }

  private static async Task<DeploySmokeResult> SmokeContainerAppsAsync(ITerminal terminal, DeployPreflight deployPreflight, bool noBrowser, CancellationToken cancellationToken)
  {
    if (string.IsNullOrWhiteSpace(deployPreflight.AzureSubscriptionId))
    {
      terminal.WriteErrorLine("dev deploy: smoke needs the Azure subscription the deploy used. The deployment is up.".Red());
      return DeploySmokeResult.BeforeRequest();
    }

    string? processGroup = Environment.GetEnvironmentVariable(AspireDeployAzure.AzureResourceGroupVariable);
    string? copiedGroup = deployPreflight.AspireEnvironment.GetValueOrDefault(AspireDeployAzure.AzureResourceGroupVariable);
    string? environmentGroup = string.IsNullOrWhiteSpace(processGroup) ? copiedGroup : processGroup;
    string? secret = string.IsNullOrWhiteSpace(environmentGroup)
      ? await AspireDeployPreflight.ReadUserSecretAsync(deployPreflight.AppHostProject, DeployAca.AzureResourceGroupConfigurationKey, cancellationToken)
      : null;
    ResourceGroupChoice resourceGroupChoice = DeployAca.ChooseResourceGroup(null, environmentGroup, secret);
    if (resourceGroupChoice.Name is null)
    {
      terminal.WriteErrorLine(DeployPipeline.SmokeNeedsResourceGroup(deployPreflight.DeployTarget).Red());
      return DeploySmokeResult.BeforeRequest();
    }

    terminal.WriteLine(resourceGroupChoice.Detail);
    string[] arguments = DeployAca.BuildPublicAppArguments(resourceGroupChoice.Name, deployPreflight.AzureSubscriptionId);
    CommandOutput? listCommandOutput = await AspireDeployPreflight.ProbeAsync("az", arguments, cancellationToken);
    AcaPublicApp? acaPublicApp = DeployAca.ParsePublicApp(listCommandOutput?.Success == true, listCommandOutput?.Stdout ?? "");
    if (acaPublicApp is null)
    {
      string reason = listCommandOutput?.TimedOut == true
        ? AspireDeployCluster.ProbeTimedOutMessage("az", arguments)
        : DeployAca.NoPublicAppReason(listCommandOutput?.Success == true, listCommandOutput?.Stdout ?? "", listCommandOutput is null ? "az is not on PATH" : AspireDeployCluster.FirstLine(listCommandOutput.Stderr, $"exit {listCommandOutput.ExitCode}"));
      terminal.WriteErrorLine($"Could not read the public container app's FQDN (`az {string.Join(' ', arguments)}`: {reason}). The deployment is up.".Red());
      return DeploySmokeResult.BeforeRequest();
    }

    terminal.WriteLine($"Public container app: {acaPublicApp.Name}");
    string url = $"https://{deployPreflight.CustomHosts?.FirstOrDefault() ?? acaPublicApp.Fqdn}";
    DeploySmokeResult deploySmokeResult = await SmokeAtAsync(terminal, url, cancellationToken, DeployPipeline.SmokePathsFor(acaPublicApp.Name));
    if (deploySmokeResult.Ok)
    {
      await AnnounceAsync(terminal, deployPreflight.DeployTarget, url, noBrowser, cancellationToken);
    }

    return deploySmokeResult;
  }

  private static async Task<DeploySmokeResult> SmokeKubernetesAsync(ITerminal terminal, DeployPreflight deployPreflight, bool noBrowser, CancellationToken cancellationToken)
  {
    if (string.IsNullOrWhiteSpace(deployPreflight.KubectlContext))
    {
      terminal.WriteErrorLine("dev deploy: smoke needs the kubectl context the deploy used. The deployment is up.".Red());
      return DeploySmokeResult.BeforeRequest();
    }

    ResolvedDeployParameter? resolvedDeployParameter = await AspireDeployPreflight.ResolveParameterAsync(
      deployPreflight.AppHostProject, DeployOperate.IngressPortParameter, cancellationToken);
    (int? port, string portDetail) = DeployKubernetes.ChooseForwardPort(null, resolvedDeployParameter, deployPreflight.AppHostProject);
    if (port is null)
    {
      terminal.WriteErrorLine(portDetail.Red());
      return DeploySmokeResult.BeforeRequest();
    }

    string context = deployPreflight.KubectlContext;
    const string controllerNamespace = DeployKubernetes.IngressControllerNamespace;
    const string controllerService = DeployKubernetes.IngressControllerService;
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
      terminal.WriteErrorLine(DeployKubernetes.ControllerServiceMissingMessage(context, controllerNamespace, controllerService, reason).Red());
      return DeploySmokeResult.BeforeRequest();
    }

    OpenPlan openPlan = DeployKubernetes.DecideKubernetesOpen(
      DeployKubernetes.ParseLoadBalancerAddress(serviceCommandOutput.Stdout), controllerNamespace, controllerService, port.Value);
    terminal.WriteLine(openPlan.Detail);
    if (!openPlan.PortForward)
    {
      DeploySmokeResult directDeploySmokeResult = await SmokeAtAsync(terminal, openPlan.Url, cancellationToken);
      if (directDeploySmokeResult.Ok)
      {
        await AnnounceAsync(terminal, deployPreflight.DeployTarget, openPlan.Url, noBrowser, cancellationToken);
      }

      return directDeploySmokeResult;
    }

    if (!IsPortFree(port.Value))
    {
      terminal.WriteErrorLine(DeployKubernetes.PortInUseMessage(port.Value).Red());
      return DeploySmokeResult.BeforeRequest();
    }

    string[] forwardArguments = DeployKubernetes.BuildPortForwardArguments(context, controllerNamespace, controllerService, port.Value);
    terminal.WriteLine($"kubectl {string.Join(' ', forwardArguments)}");
    using var forwardCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    Task<CommandOutput> forward = Shell.Builder("kubectl")
      .WithArguments(forwardArguments)
      .WithNoValidation()
      .CaptureAsync(forwardCancellationTokenSource.Token);
    try
    {
      if (!await WaitForListenerAsync(port.Value, forward, cancellationToken))
      {
        terminal.WriteErrorLine($"dev deploy: the temporary port-forward for {deployPreflight.DeployTarget.Name} was not listening after {ListenerTimeoutSeconds}s. The deployment is up.".Red());
        return DeploySmokeResult.BeforeRequest();
      }

      DeploySmokeResult deploySmokeResult = await SmokeAtAsync(terminal, openPlan.Url, cancellationToken);
      if (deploySmokeResult.Ok)
      {
        string summary = DeployPipeline.CompleteMessage(deployPreflight.DeployTarget, openPlan.Url);
        terminal.WriteLine(summary.Green());
      }

      return deploySmokeResult;
    }
    finally
    {
      await forwardCancellationTokenSource.CancelAsync();
      try
      {
        await forward;
      }
      catch (OperationCanceledException)
      {
      }

      terminal.WriteLine(DeployPipeline.TemporaryForwardStopped(deployPreflight.DeployTarget).Yellow());
    }
  }

  private static async Task AnnounceAsync(
    ITerminal terminal,
    DeployTarget deployTarget,
    string url,
    bool noBrowser,
    CancellationToken cancellationToken)
  {
    SmokeFollowUp smokeFollowUp = DeployPipeline.FollowUpAfterSmoke(deployTarget, url, noBrowser);
    terminal.WriteLine(smokeFollowUp.Summary.Green());
    if (smokeFollowUp.OpenBrowser)
    {
      await DeployBrowser.OpenAsync(terminal, url, noBrowser: false, cancellationToken);
    }
  }

  private static async Task<DeploySmokeResult> SmokeAtAsync(ITerminal terminal, string url, CancellationToken cancellationToken, IReadOnlyList<string>? paths = null)
  {
    DeploySmokeResult deploySmokeResult = await DeploySmoke.CheckAsync(url, paths ?? DeployPipeline.SmokePaths, cancellationToken);
    foreach (string line in deploySmokeResult.Lines)
    {
      terminal.WriteLine(line);
    }

    return deploySmokeResult;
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
}
