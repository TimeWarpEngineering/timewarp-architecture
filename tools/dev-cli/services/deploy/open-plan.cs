#region Purpose
// Where `dev open` sends the browser, and whether it keeps a kubectl port-forward running.
#endregion

#region Design
// Returned by DeployKubernetes.DecideKubernetesOpen.
#endregion

namespace DevCli.Services;

internal sealed record OpenPlan(string Url, bool PortForward, string Detail);
