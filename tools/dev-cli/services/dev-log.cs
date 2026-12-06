#region Purpose
// The full-output log `dev build` and `dev test` write on every run, pass or fail, so reading the
// whole output never needs a second run.
#endregion

#region Design
// One file per verb at BuildOutput.LogPath (artifacts/dev-logs/<verb>.log, git-ignored), truncated
// when the command starts. Each tool run appends one section: a `===== <title> =====` header, then
// that run's whole combined output. Test runs finish in parallel, so Append takes a lock; sections
// never interleave. The path is fixed, not stamped, so the verdict line and the skill can name it;
// the next run of the same verb replaces it.
// On GitHub Actions a failed command also prints the whole log inside a collapsed ::group::, so a
// red CI job shows everything without a rerun or an artifact download (ShowsFullLogOnFailure).
#endregion

namespace DevCli.Services;

internal sealed class DevLog
{
  private readonly Lock WriteLock = new();

  internal DevLog(string path)
  {
    Path = path;
    Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
    File.WriteAllText(path, string.Empty);
  }

  internal string Path { get; }

  internal void Append(string title, string text)
  {
    lock (WriteLock)
    {
      File.AppendAllText(Path, $"===== {title} ====={Environment.NewLine}{text}{Environment.NewLine}");
    }
  }

  internal string Read()
  {
    lock (WriteLock)
    {
      return File.ReadAllText(Path);
    }
  }

  internal static bool ShowsFullLogOnFailure(string? gitHubActions) =>
    string.Equals(gitHubActions, "true", StringComparison.OrdinalIgnoreCase);
}
