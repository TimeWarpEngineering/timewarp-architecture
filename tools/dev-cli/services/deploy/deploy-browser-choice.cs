#region Purpose
// Which browser launchers `dev open` and `dev deploy` try, and whether a launch counts as
// success. The process that starts the launcher is services/deploy-browser.cs.
#endregion

#region Design
// Browser (task 396): ChooseBrowserOpen is the decision `dev open` and `dev deploy` share.
// --no-browser, no interactive terminal, or no launcher on PATH prints the URL and is not a failure.
// NoBrowserMessage is the no-launcher and every-launcher-failed line. It does not name --no-browser.
// The process that starts the launcher is services/deploy-browser.cs.
#endregion

namespace DevCli.Services;

internal static class DeployBrowserChoice
{
  internal static BrowserLauncher[] BrowserLaunchers(bool isWindows, bool isMacOs, bool isWsl) =>
    isWindows ? [new BrowserLauncher("explorer.exe", [])]
    : isMacOs ? [new BrowserLauncher("open", [])]
    : isWsl ? [new BrowserLauncher("wslview", []), new BrowserLauncher("explorer.exe", []), new BrowserLauncher("xdg-open", [])]
    : [new BrowserLauncher("xdg-open", [])];

  internal static bool IsWsl(string? distroName, string? kernelVersion) =>
    !string.IsNullOrWhiteSpace(distroName)
    || (kernelVersion?.Contains("microsoft", StringComparison.OrdinalIgnoreCase) ?? false);

  internal static string NoBrowserMessage(string url) => $"No browser opener worked; open {url}";

  internal static BrowserOpenChoice ChooseBrowserOpen(
    bool noBrowser,
    bool hasTerminal,
    IReadOnlyList<BrowserLauncher> candidates,
    Func<string, bool> isOnPath,
    string url)
  {
    if (noBrowser || !hasTerminal)
    {
      return new([], null);
    }

    BrowserLauncher[] onPath = [.. candidates.Where(browserLauncher => isOnPath(browserLauncher.Executable))];
    return onPath.Length == 0
      ? new([], NoBrowserMessage(url))
      : new(onPath, null);
  }

  internal static bool BrowserLaunchSucceeded(string executable, bool processSuccess, bool timedOut) =>
    processSuccess || (executable == "explorer.exe" && !timedOut);
}
