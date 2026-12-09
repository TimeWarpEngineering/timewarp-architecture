#region Purpose
// Fills the GitHub Packages restore credential before a dev command that restores.
#endregion

#region Design
// Template repository only (task 589): .template.config/template.json excludes this file, and dev.cs
// calls it inside a templateRepository region. TimeWarp.Muundo.Conformance and the packages it brings
// restore from the github-timewarp source in the root nuget.config, for
// tests/architecture/architecture-conformance-tests. NuGet reads
// NuGetPackageSourceCredentials_github-timewarp for that source.
//
// PrepareAsync copies `gh auth token` into that variable only when it is unset, so CI's value (from
// GITHUB_TOKEN) wins. Nested dotnet processes inherit it. The token is never printed. dev.cs calls it
// only for build, test, and workflow, the commands that restore, so no other command spawns gh.
// A missing or failing gh is not an error: a package already in the NuGet cache restores without a
// credential, and a real 401 shows up in the restore output. Same shape as timewarp-muundo's dev CLI.
#endregion

namespace DevCli.Services;

internal static class GitHubPackagesRestore
{
  internal const string CredentialsVariable = "NuGetPackageSourceCredentials_github-timewarp";

  internal static bool CommandRestores(string[] args)
  {
    ArgumentNullException.ThrowIfNull(args);
    foreach (string arg in args)
    {
      if (arg is "build" or "test" or "workflow") return true;
    }

    return false;
  }

  internal static async Task PrepareAsync()
  {
    if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable(CredentialsVariable))) return;

    try
    {
      CommandOutput tokenCommandOutput = await Gh.Auth().Token()
        .WithNoValidation()
        .CaptureAsync()
        .ConfigureAwait(false);
      string token = FirstLine(tokenCommandOutput.Stdout);
      if (tokenCommandOutput.Success && token.Length > 0)
      {
        Environment.SetEnvironmentVariable(CredentialsVariable, "Username=gh;Password=" + token);
      }
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
      Debug.WriteLine("gh auth token failed: " + exception.GetType().Name);
    }
  }

  private static string FirstLine(string? text)
  {
    if (string.IsNullOrWhiteSpace(text)) return "";

    string trimmed = text.Trim();
    int newline = trimmed.IndexOfAny(['\r', '\n']);
    return newline >= 0 ? trimmed[..newline].Trim() : trimmed;
  }
}
