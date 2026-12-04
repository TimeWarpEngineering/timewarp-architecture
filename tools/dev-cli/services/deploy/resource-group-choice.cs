#region Purpose
// The resource group an aca verb targets and where it came from.
#endregion

#region Design
// Returned by DeployAca.ChooseResourceGroup; a null Name means unset.
#endregion

namespace DevCli.Services;

internal sealed record ResourceGroupChoice(string? Name, string Detail);
