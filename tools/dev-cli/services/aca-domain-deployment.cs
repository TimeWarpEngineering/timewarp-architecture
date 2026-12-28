#region Purpose
// Check public DNS before publish, then register the name and issue the certificate before Aspire applies the SNI binding.
#endregion

#region Design
// The environment and verification ID exist only after the initial deployment. Read the live
// app again on every invocation. Registration and issuance can each survive a failed deploy.
// A failed list is never evidence of absence. Certificate creation can outlast a preflight probe.
#endregion

namespace DevCli.Services;

internal sealed record AcaDomainDeployment(string Host, string App, string EnvironmentName, string[] Scope, bool Registered)
{
  internal static async Task<AcaDomainDeployment?> CheckAsync(ITerminal terminal, DeployPreflight deployPreflight, string host, CancellationToken cancellationToken)
  {
    string? group = Environment.GetEnvironmentVariable(AspireDeployAzure.AzureResourceGroupVariable);
    if (string.IsNullOrWhiteSpace(group)) group = deployPreflight.AspireEnvironment.GetValueOrDefault(AspireDeployAzure.AzureResourceGroupVariable);
    if (string.IsNullOrWhiteSpace(group))
    {
      terminal.WriteErrorLine("Set Azure:ResourceGroup or Azure__ResourceGroup to check the custom domain.");
      return null;
    }

    string app = AppFeatures.IsPresent(deployPreflight.RepoRoot, AppFeatures.YarpAppFeature) ? DeployOperate.IngressResourceName : DeployOperate.WebServerResourceName;
    string[] scope = ["--resource-group", group, "--subscription", deployPreflight.AzureSubscriptionId!];
    CommandOutput? commandOutput = await AspireDeployPreflight.ProbeAsync("az",
      ["containerapp", "show", .. scope, "--name", app, "--query",
        "properties.{ingress:configuration.ingress,verification:customDomainVerificationId,environment:environmentId || managedEnvironmentId}", "--output", "json"], cancellationToken);
    JsonNode? appJsonNode = commandOutput?.Success == true ? JsonNode.Parse(commandOutput.Stdout) : null;
    if (appJsonNode?["ingress"]?["external"]?.GetValue<bool>() != true
      || appJsonNode["ingress"]?["fqdn"]?.GetValue<string>() is not { Length: > 0 } fqdn
      || appJsonNode["verification"]?.GetValue<string>() is not { Length: > 0 } verification
      || appJsonNode["environment"]?.GetValue<string>().Split('/')[^1] is not { Length: > 0 } environmentName)
    {
      terminal.WriteErrorLine($"Cannot read public app {app} in {group}. Check az access and the resource group. For a new app, deploy once without passkey-rp-host to obtain DNS values.");
      return null;
    }

    AcaDns acaDns = new(host, fqdn, verification);
    terminal.WriteLine(acaDns.Instructions);
    using HttpClient httpClient = new() { Timeout = AspireDeployCluster.ProbeTimeout };
    try
    {
      string cname = await httpClient.GetStringAsync(new Uri($"https://dns.google/resolve?name={host}&type=CNAME"), cancellationToken);
      string txt = await httpClient.GetStringAsync(new Uri($"https://dns.google/resolve?name=asuid.{host}&type=TXT"), cancellationToken);
      string[] problems = acaDns.Problems(cname, txt);
      if (problems.Length > 0)
      {
        terminal.WriteErrorLine(string.Join("\n", problems) + "\nUpdate DNS, wait for propagation and repeat dev deploy.");
        return null;
      }
    }
    catch (Exception exception) when (!cancellationToken.IsCancellationRequested && exception is HttpRequestException or TaskCanceledException or JsonException)
    {
      terminal.WriteErrorLine($"Public DNS check failed. Repeat dev deploy. {exception.Message}");
      return null;
    }

    bool registered = appJsonNode["ingress"]?["customDomains"]?.AsArray()
      .Any(domainJsonNode => string.Equals(domainJsonNode?["name"]?.GetValue<string>(), host, StringComparison.OrdinalIgnoreCase)) == true;
    return new(host, app, environmentName, scope, registered);
  }

  internal async Task<bool> PrepareAsync(ITerminal terminal, CancellationToken cancellationToken)
  {
    if (!Registered && !await RunAsync(["hostname", "add", "--name", App, "--hostname", Host], cancellationToken))
    {
      terminal.WriteErrorLine($"Could not register {Host}. Check the DNS records and repeat dev deploy.");
      return false;
    }

    string certificate = TimeWarp.Architecture.Aspire.AcaHost.CertificateName(Host);
    string[] list = ["containerapp", "env", "certificate", "list", .. Scope, "--name", EnvironmentName, "--managed-certificates-only",
      "--query", $"[?name=='{certificate}'].properties.provisioningState", "--output", "tsv"];
    string state = "";
    for (int attempt = 0; attempt < 60; attempt++)
    {
      CommandOutput? commandOutput = await AspireDeployPreflight.ProbeAsync("az", list, cancellationToken);
      if (commandOutput?.Success != true)
      {
        terminal.WriteErrorLine($"Cannot list managed certificates in {EnvironmentName}. Check az access and repeat dev deploy.");
        return false;
      }

      state = commandOutput.Stdout.Trim();
      if (state == "Succeeded")
      {
        terminal.WriteLine($"Managed certificate {certificate} ready for {Host}.");
        return true;
      }

      if (state is "Failed" or "Canceled")
      {
        terminal.WriteErrorLine($"Check validation in Azure and remove the failed certificate {certificate} before retrying.");
        return false;
      }

      if (attempt == 0 && state.Length == 0)
      {
        terminal.WriteLine($"Requesting managed certificate {certificate} for {Host}.");
        if (!await RunAsync(["env", "certificate", "create", "--name", EnvironmentName, "--hostname", Host,
          "--certificate-name", certificate, "--validation-method", "CNAME"], cancellationToken))
        {
          terminal.WriteErrorLine("Could not request the certificate. Check Azure and repeat dev deploy.");
          return false;
        }
      }

      await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
    }

    terminal.WriteErrorLine($"Managed certificate {certificate} is not ready ({state}). Check Azure and repeat dev deploy.");
    return false;
  }

  private async Task<bool> RunAsync(string[] arguments, CancellationToken cancellationToken) =>
    (await Shell.Builder("az").WithArguments(["containerapp", .. arguments, .. Scope, "--output", "none"])
      .WithNoValidation().TtyPassthroughAsync(cancellationToken)).Success;
}
