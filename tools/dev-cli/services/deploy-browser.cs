#region Purpose
// Opens an ingress URL with the same launcher `dev open` and `dev deploy` share.
#endregion

#region Design
// The process half of DeployBrowserChoice.ChooseBrowserOpen. Both verbs call OpenAsync so the
// opener is not copied: WSL tries wslview, then explorer.exe, then xdg-open; the first
// success wins. explorer.exe exits 1 after it opens a URL, which still counts.
// --no-browser, a non-interactive terminal, or no launcher on PATH prints the URL and
// returns. None of those is a failure, and none starts a process.
#endregion

namespace DevCli.Services;

internal static class DeployBrowser
{
  internal static async Task OpenAsync(ITerminal terminal, string url, bool noBrowser, CancellationToken cancellationToken)
  {
    terminal.WriteLine($"App: {url}".Green());

    bool hasTerminal = terminal.IsInteractive;
    BrowserLauncher[] candidates = [];
    if (!noBrowser && hasTerminal)
    {
      string? kernel = File.Exists("/proc/version")
        ? await File.ReadAllTextAsync("/proc/version", cancellationToken)
        : null;
      bool wsl = DeployBrowserChoice.IsWsl(Environment.GetEnvironmentVariable("WSL_DISTRO_NAME"), kernel);
      candidates = DeployBrowserChoice.BrowserLaunchers(OperatingSystem.IsWindows(), OperatingSystem.IsMacOS(), wsl);
    }

    BrowserOpenChoice browserOpenChoice = DeployBrowserChoice.ChooseBrowserOpen(
      noBrowser,
      hasTerminal,
      candidates,
      executable => PathResolver.ResolveExecutable(executable) is not null,
      url);
    if (browserOpenChoice.Fallback is not null)
    {
      terminal.WriteLine(browserOpenChoice.Fallback.Yellow());
      return;
    }

    foreach (BrowserLauncher browserLauncher in browserOpenChoice.Launchers)
    {
      CommandOutput openedCommandOutput = await Shell.Builder(browserLauncher.Executable)
        .WithArguments([.. browserLauncher.Arguments, url])
        .WithTimeout(TimeSpan.FromSeconds(15))
        .WithNoValidation()
        .CaptureAsync(cancellationToken);

      if (DeployBrowserChoice.BrowserLaunchSucceeded(browserLauncher.Executable, openedCommandOutput.Success, openedCommandOutput.TimedOut))
      {
        return;
      }
    }

    if (browserOpenChoice.Launchers.Count > 0)
    {
      terminal.WriteLine(DeployBrowserChoice.NoBrowserMessage(url).Yellow());
    }
  }
}
