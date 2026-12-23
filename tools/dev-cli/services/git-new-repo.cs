#region Purpose
// The one place that makes a new git repo in a directory, and the git runner for the commands that
// follow in that repo. No caller passes "init" to git itself.
#endregion

#region Design
// Task 574. `git init` at a worktree root, or with GIT_DIR and GIT_WORK_TREE inherited from a parent
// git process (a hook exports them), re-initialises the existing repo and writes core.bare = false
// into a shared bare repo's config. Every ganda command then fails in that repo.
// Git removes InheritedVariables from the child environment (Amuru unsets a variable given a null
// value), so init, add, commit and rev-parse all find the repo from the working directory alone.
// InitAsync refuses before init when git, run in the target, finds a repo: the target is a git dir
// or bare repo, the target is a work tree root, or the target sits inside a work tree whose repo
// does not ignore it. The ignored case is allowed because template-smoke, template-publish-smoke
// and the architecture-start sandbox generate apps under the ignored artifacts/ folder; a nested
// repo there never changes the outer one. A temp-directory target normally has no repo above it.
// After init, `rev-parse --git-dir` run in the target must print ".git" (path text that symlinks
// such as macOS /var cannot skew); otherwise the refusal names the absolute git dir git found.
// InitAsync returns the failure text, or null on success, so the dev CLI prints it and a test
// asserts on it.
// The single-owner rule is a test, not an analyzer: GitNewRepo_Given_.RawInitLiteral_Should_
// AppearOnlyInGitNewRepo (tests/tools/dev-cli-tests/git-new-repo-tests.cs, the fast lane) fails
// on an "init" literal elsewhere in tracked C# except the db init route and its smoke invocation.
// The architecture-start sandbox runfile includes this file with #:include, so it and the dev CLI
// share one helper. It uses only the BCL and TimeWarp.Amuru for that reason.
#endregion

namespace DevCli.Services;

internal static class GitNewRepo
{
  internal static readonly string[] InheritedVariables =
    ["GIT_DIR", "GIT_WORK_TREE", "GIT_INDEX_FILE", "GIT_COMMON_DIR", "GIT_PREFIX"];

  internal static ShellBuilder Git(string repo, params string[] arguments)
  {
    ArgumentException.ThrowIfNullOrEmpty(repo);
    ShellBuilder shellBuilder = Shell.Builder("git")
      .WithArguments(arguments)
      .WithWorkingDirectory(repo)
      .WithNoValidation();
    foreach (string variable in InheritedVariables)
    {
      shellBuilder = shellBuilder.WithEnvironmentVariable(variable, null);
    }

    return shellBuilder;
  }

  internal static async Task<string?> InitAsync(string target, string? initialBranch, CancellationToken cancellationToken)
  {
    ArgumentException.ThrowIfNullOrEmpty(target);
    string fullTarget = Path.GetFullPath(target);
    if (!Directory.Exists(fullTarget))
    {
      return $"Refusing git init in {fullTarget}: the directory does not exist.";
    }

    string? refusal = await RefusalAsync(fullTarget, cancellationToken).ConfigureAwait(false);
    if (refusal is not null)
    {
      return refusal;
    }

    string[] initArguments = initialBranch is null
      ? ["init", "--quiet"]
      : ["init", "--quiet", "--initial-branch", initialBranch];
    CommandOutput initCommandOutput = await Git(fullTarget, initArguments).CaptureAsync(cancellationToken).ConfigureAwait(false);
    if (!initCommandOutput.Success)
    {
      return $"git init failed in {fullTarget} (exit {initCommandOutput.ExitCode}): {initCommandOutput.Combined.Trim()}";
    }

    CommandOutput gitDirCommandOutput = await Git(fullTarget, "rev-parse", "--git-dir", "--absolute-git-dir")
      .CaptureAsync(cancellationToken)
      .ConfigureAwait(false);
    string[] lines = gitDirCommandOutput.Stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    if (!gitDirCommandOutput.Success || lines.Length < 2 || !string.Equals(lines[0], ".git", StringComparison.Ordinal))
    {
      string found = lines.Length >= 2 ? lines[1] : gitDirCommandOutput.Combined.Trim();
      return $"git init in {fullTarget} left the git dir at '{found}', not {Path.Combine(fullTarget, ".git")}.";
    }

    return null;
  }

  internal static async Task<string?> RefusalAsync(string target, CancellationToken cancellationToken)
  {
    CommandOutput probeCommandOutput = await Git(target, "rev-parse", "--absolute-git-dir", "--is-inside-work-tree", "--show-prefix")
      .CaptureAsync(cancellationToken)
      .ConfigureAwait(false);
    if (!probeCommandOutput.Success)
    {
      return null;
    }

    string[] lines = probeCommandOutput.Stdout.Split('\n', StringSplitOptions.TrimEntries);
    string gitDir = lines.Length > 0 ? lines[0] : "";
    bool insideWorkTree = lines.Length > 1 && string.Equals(lines[1], "true", StringComparison.Ordinal);
    string prefix = lines.Length > 2 ? lines[2].TrimEnd('/') : "";
    if (!insideWorkTree)
    {
      return $"Refusing git init in {target}: it is inside the git dir or bare repo {gitDir}.";
    }

    if (prefix.Length == 0)
    {
      return $"Refusing git init in {target}: it is already the root of a work tree whose git dir is {gitDir}.";
    }

    CommandOutput topLevelCommandOutput = await Git(target, "rev-parse", "--show-toplevel")
      .CaptureAsync(cancellationToken)
      .ConfigureAwait(false);
    string topLevel = topLevelCommandOutput.Stdout.Trim();
    if (!topLevelCommandOutput.Success || topLevel.Length == 0)
    {
      return $"Refusing git init in {target}: it is inside a work tree whose git dir is {gitDir}.";
    }

    CommandOutput ignoredCommandOutput = await Git(topLevel, "check-ignore", "--quiet", "--", prefix)
      .CaptureAsync(cancellationToken)
      .ConfigureAwait(false);
    return ignoredCommandOutput.ExitCode == 0
      ? null
      : $"Refusing git init in {target}: it is inside the work tree {topLevel}, which does not ignore {prefix}.";
  }
}
