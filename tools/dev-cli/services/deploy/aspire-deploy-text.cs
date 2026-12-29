#region Purpose
// Operator text for `dev deploy` / `dev deprovision`: preflight report, plan, confirmation lines
// and the manual cleanup printed after a failed `aspire destroy`.
#endregion

#region Design
// Text only. The manual removal for a target is what the operator types when `aspire destroy` has no record:
// for aca it is `az group delete` (az asks for confirmation) plus purging the soft-deleted Key Vault: a
// deleted vault keeps its name reserved, and the Bicep derives the name from the resource group, so a
// redeploy into a same-named group fails until it is purged.
//
// `dev deprovision` prints the manual removal on failure (BuildManualCleanupLines) and exits with Aspire's exit code.
// The dev CLI never inspects Aspire's own deployment state and never runs the manual removal itself.
//
// Forwarded parameters are printed in the plan, so a secret never appears in BuildDeployPlanLines: a secret name on the
// parameter list is refused (AspireDeploy.RejectSecretsOnParameters).
#endregion

namespace DevCli.Services;

internal static class AspireDeployText
{
  internal static string[] BuildPreflightReport(string verb, IReadOnlyList<string> problems) =>
  [
    $"{verb} preflight failed ({problems.Count} problem{(problems.Count == 1 ? "" : "s")}); nothing was run:",
    .. problems.Select(problem => $"- {problem}"),
  ];

  internal static string[] BuildDeployPlanLines(string appHostProject, DeployTarget deployTarget, string preflightDetail, IReadOnlyList<ResolvedDeployParameter> parameters) =>
  [
    $"dev deploy → aspire deploy ({deployTarget.Name})",
    $"  AppHost:     {appHostProject}",
    $"  Environment: {AspireDeploy.DeployEnvironment}",
    $"  Target:      Publish:Target={deployTarget.Name}",
    .. AspireDeployParameters.BuildParameterLines(parameters),
    $"  {preflightDetail}",
  ];

  internal static string[] BuildDeployPlanLines(
    string appHostProject,
    DeployTarget deployTarget,
    string preflightDetail,
    IReadOnlyList<ResolvedDeployParameter> parameters,
    IReadOnlyList<ResolvedDeployParameter> secrets)
  {
    AspireDeploy.RejectSecretsOnParameters(parameters, secrets);
    return BuildDeployPlanLines(appHostProject, deployTarget, preflightDetail, parameters);
  }

  internal const string DeployConfirmationRefusal =
    "Not deploying: no confirmation. Re-run with --yes to deploy non-interactively, or from a terminal to answer the prompt.";

  internal const string DeployDeclined = "Not deploying: declined at the prompt. Nothing was run.";

  internal const string DestroyConfirmationRefusal =
    "Not destroying: no confirmation. Re-run with --yes to destroy non-interactively, or from a terminal to answer Aspire's prompt.";

  internal static string CertificateFailureMessage(string state, string environmentName, IReadOnlyList<string> scope, string certificate) =>
    $"Managed certificate {certificate} is {state}. Fix validation in Azure, remove this certificate and repeat dev deploy.\n"
    + $"  az containerapp env certificate delete --name {DeployOperate.PwshQuote(environmentName)} "
    + $"{string.Join(' ', scope.Select(DeployOperate.PwshQuote))} --certificate {DeployOperate.PwshQuote(certificate)}";

  private static IEnumerable<string> DnsCleanupLines(string[]? hosts) =>
    (hosts ?? []).Select(host => $"DNS records remain. After removal, delete the CNAME for {host} and TXT for asuid.{host}.");

  internal static string[] BuildManualCleanupLines(DeployTarget deployTarget, string containerRuntime, string[]? customHosts = null) =>
  [
    "`aspire destroy` only knows deployments recorded on the machine (and checkout) that ran `aspire deploy`. If the stack is still running, remove it by hand — this deletes its data:",
    .. ManualRemovalLines(deployTarget, containerRuntime),
    .. DnsCleanupLines(customHosts),
  ];

  private static string[] ManualRemovalLines(DeployTarget deployTarget, string containerRuntime) =>
    deployTarget == AspireDeploy.ContainerAppsDeployTarget
      ?
      [
        $"  az group list --query \"[].name\" --output tsv                # find the resource group ({AspireDeployAzure.AzureResourceGroupVariable}, or the name aspire deploy asked for)",
        "  az group delete --name <resource-group>                      # az asks for confirmation; deletes every resource in the group",
        .. KeyVaultPurgeLines,
      ]
      : deployTarget == AspireDeploy.ContainerAppsNeonDeployTarget
      ?
      [
        $"  az group list --query \"[].name\" --output tsv                # find the resource group ({AspireDeployAzure.AzureResourceGroupVariable}, or the name aspire deploy asked for)",
        "  az group delete --name <resource-group>                      # az asks for confirmation; deletes every resource in the group",
        "  The Neon project is not part of the resource group and is not deleted.",
      ]
      : deployTarget == AspireDeploy.KubernetesDeployTarget
      ?
      [
        "  helm list --all-namespaces                                  # find the release and namespace",
        $"  helm uninstall <release> --namespace <namespace>            # AppHost parameters {AspireDeployParameters.HelmReleaseNameParameter} and {AspireDeployParameters.KubernetesNamespaceParameter}",
        $"  kubectl delete pvc {AspireDeploy.PostgresClaimName} --namespace <namespace>",
      ]
      :
      [
        $"  {containerRuntime} compose ls                                     # find the project",
        $"  {containerRuntime} compose --project-name <project> down --volumes",
      ];

  private static readonly string[] KeyVaultPurgeLines =
  [
    "Then purge the soft-deleted Key Vault, or a redeploy into a same-named resource group fails on the reserved vault name:",
    $"  az keyvault list-deleted --query \"[?properties.tags.\\\"aspire-resource-name\\\"=='{AspireDeploy.PostgresKeyVaultTag}'].name\" --output tsv",
    "  az keyvault purge --name <vault>",
  ];

  internal static string[] BuildPostDestroyLines(DeployTarget deployTarget, string[]? customHosts = null) =>
    [.. PostDestroyLines(deployTarget), .. DnsCleanupLines(customHosts)];

  private static string[] PostDestroyLines(DeployTarget deployTarget) =>
    deployTarget == AspireDeploy.ContainerAppsDeployTarget
      ? KeyVaultPurgeLines
      : deployTarget == AspireDeploy.ContainerAppsNeonDeployTarget
      ?
      [
        "The Azure resource group is gone. The Neon project is not deleted; suspend or delete it in the Neon console if you are done with it.",
      ]
      : deployTarget == AspireDeploy.KubernetesDeployTarget
      ?
      [
        "Check that the postgres claim is gone: kubectl get pvc --namespace <namespace>",
        $"If {AspireDeploy.PostgresClaimName} remains, delete it: kubectl delete pvc {AspireDeploy.PostgresClaimName} --namespace <namespace>",
      ]
      : [];
}
