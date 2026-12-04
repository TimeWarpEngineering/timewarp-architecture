#region Purpose
// The launchers to try, in order.
#endregion

#region Design
// Returned by DeployBrowserChoice.ChooseBrowserOpen.
#endregion

namespace DevCli.Services;

internal sealed record BrowserOpenChoice(IReadOnlyList<BrowserLauncher> Launchers, string? Fallback);
