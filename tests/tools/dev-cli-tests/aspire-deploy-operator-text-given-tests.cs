#region Purpose
// Gates the operator-facing texts, including the manual-cleanup guidance.
#endregion

namespace AspireDeploy_;

internal class OperatorText_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<OperatorText_Given_>();

  public static Task ComposeCleanup_Should_PrintTheManualDownWithTheConfiguredRuntime()
  {
    string text = string.Join('\n', AspireDeployText.BuildManualCleanupLines(AspireDeploy.ComposeDeployTarget, "podman"));

    text.ShouldContain("only knows deployments recorded on the machine");
    text.ShouldContain("podman compose ls");
    text.ShouldContain("podman compose --project-name <project> down --volumes");
    text.ShouldNotContain("docker");
    return Task.CompletedTask;
  }

  public static Task KubernetesCleanup_Should_PrintHelmUninstallAndTheClaim()
  {
    string text = string.Join('\n', AspireDeployText.BuildManualCleanupLines(AspireDeploy.KubernetesDeployTarget, "docker"));

    text.ShouldContain("helm uninstall <release> --namespace <namespace>");
    text.ShouldContain("helm-release-name");
    text.ShouldContain("k8s-namespace");
    text.ShouldContain("kubectl delete pvc postgres-data --namespace <namespace>");
    return Task.CompletedTask;
  }

  public static Task AcaCleanup_Should_PrintGroupDeleteAndTheKeyVaultPurge()
  {
    string text = string.Join('\n', AspireDeployText.BuildManualCleanupLines(AspireDeploy.ContainerAppsDeployTarget, "docker"));

    text.ShouldContain("only knows deployments recorded on the machine");
    text.ShouldContain("az group delete --name <resource-group>");
    text.ShouldNotContain("--yes");
    text.ShouldContain("az keyvault list-deleted");
    text.ShouldContain("postgres-kv");
    text.ShouldContain("az keyvault purge --name <vault>");
    text.ShouldNotContain("docker");
    return Task.CompletedTask;
  }

  public static Task AcaNeonCleanup_Should_DeleteTheGroupAndLeaveNeon()
  {
    string text = string.Join('\n', AspireDeployText.BuildManualCleanupLines(AspireDeploy.ContainerAppsNeonDeployTarget, "docker"));

    text.ShouldContain("az group delete --name <resource-group>");
    text.ShouldContain("The Neon project is not part of the resource group and is not deleted.");
    text.ShouldNotContain("keyvault");
    text.ShouldNotContain("postgres-kv");
    string.Join('\n', AspireDeployText.BuildPostDestroyLines(AspireDeploy.ContainerAppsNeonDeployTarget))
      .ShouldContain("The Neon project is not deleted");
    string.Join('\n', AspireDeployText.BuildPostDestroyLines(AspireDeploy.ContainerAppsNeonDeployTarget))
      .ShouldNotContain("keyvault");
    return Task.CompletedTask;
  }

  public static Task AcaCleanup_Should_NameBothDnsRecordsAfterSuccessOrManualRemoval()
  {
    foreach (DeployTarget deployTarget in new[] { AspireDeploy.ContainerAppsDeployTarget, AspireDeploy.ContainerAppsNeonDeployTarget })
    {
      string[] hosts = ["login.new-name.com", "app.example.com"];
      string[] manual = AspireDeployText.BuildManualCleanupLines(deployTarget, "docker", hosts);
      string[] destroyed = AspireDeployText.BuildPostDestroyLines(deployTarget, hosts);
      foreach (string host in hosts)
      {
        string reminder = $"DNS records remain. After removal, delete the CNAME for {host} and TXT for asuid.{host}.";
        manual.ShouldContain(reminder);
        destroyed.ShouldContain(reminder);
      }

      string.Join(' ', AspireDeployText.BuildPostDestroyLines(deployTarget)).ShouldNotContain("DNS records");
    }

    return Task.CompletedTask;
  }

  public static Task CertificateFailure_Should_PrintScopedRemovalAndRetry()
  {
    foreach (string state in new[] { "Failed", "Canceled" })
    {
      string message = AspireDeployText.CertificateFailureMessage(state, "env1", ["--resource-group", "rg", "--subscription", "sub"], "cert1");
      message.ShouldContain(state);
      message.ShouldContain("az containerapp env certificate delete --name env1 --resource-group rg --subscription sub --certificate cert1");
      message.ShouldContain("repeat dev deploy");
    }

    return Task.CompletedTask;
  }

  public static Task AcaDestroy_Should_PointAtTheSoftDeletedKeyVault()
  {
    string.Join('\n', AspireDeployText.BuildPostDestroyLines(AspireDeploy.ContainerAppsDeployTarget))
      .ShouldContain("az keyvault purge --name <vault>");
    return Task.CompletedTask;
  }

  public static Task KubernetesDestroy_Should_PointAtTheClaim()
  {
    string.Join('\n', AspireDeployText.BuildPostDestroyLines(AspireDeploy.KubernetesDeployTarget))
      .ShouldContain("kubectl delete pvc postgres-data --namespace <namespace>");
    AspireDeployText.BuildPostDestroyLines(AspireDeploy.ComposeDeployTarget).ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task DeployPlan_Should_NameTheAppHostTargetAndPreflight()
  {
    string text = string.Join('\n', AspireDeployText.BuildDeployPlanLines(
      "/repo/app-host.csproj", AspireDeploy.KubernetesDeployTarget, "kubectl context: kind-local",
      [new ResolvedDeployParameter("k8s-namespace", "timewarp-architecture", "AppHost user secret")]));

    text.ShouldContain("/repo/app-host.csproj");
    text.ShouldContain("Production");
    text.ShouldContain("Publish:Target=kubernetes");
    text.ShouldContain("kubectl context: kind-local");
    text.ShouldContain("k8s-namespace=timewarp-architecture (from the AppHost user secret)");
    AspireDeployText.DeployConfirmationRefusal.ShouldContain("--yes");
    AspireDeployText.DeployDeclined.ShouldContain("Nothing was run");
    AspireDeployText.DestroyConfirmationRefusal.ShouldContain("--yes");
    return Task.CompletedTask;
  }
}
