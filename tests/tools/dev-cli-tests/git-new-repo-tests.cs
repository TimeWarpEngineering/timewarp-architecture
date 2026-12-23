#region Purpose
// Pins GitNewRepo on a throwaway bare repo with a worktree: an exported GIT_DIR and GIT_WORK_TREE
// cannot flip core.bare, a worktree root or a bare repo is refused by name, and the init verb goes to
// git nowhere else in the tracked C# sources.
#endregion

#region Design
// Task 574. Every repo here lives under one Directory.CreateTempSubdirectory root: src is made by
// GitNewRepo, bare.git is `git clone --bare` of it, and wt is `git worktree add` from bare.git, the
// layout ganda uses for a shared bare repo. Without GitNewRepo, `git init` in a new directory with
// GIT_DIR = bare.git/worktrees/wt and GIT_WORK_TREE = wt exported writes core.bare = false into
// bare.git/config (reproduced with git 2.53.0). core.bare is read with `git config --file`, so the
// read itself does not depend on the environment. No test touches this repository's git dir.
// The exported case sets the variables on this process and restores them in finally, because the
// hazard is a parent process that already has them.
// RawInitLiteral_Should_AppearOnlyInGitNewRepo is the build-lane check the helper's Design names:
// It scans tracked C# outside git-new-repo.cs. Strip only the db init route and its smoke
// invocation so a raw git init in either file still fails the check.
#endregion

namespace GitNewRepo_;

internal class InitAsync_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<InitAsync_Given_>();

  [Proves(typeof(GitNewRepo), nameof(GitNewRepo.InitAsync))]
  public static async Task ExportedGitDirAndWorkTree_Should_InitTheTargetAndKeepCoreBare()
  {
    using BareSandbox bareSandbox = await BareSandbox.CreateAsync();
    string target = Directory.CreateDirectory(Path.Combine(bareSandbox.Root, "new-app")).FullName;
    Dictionary<string, string?> saved = GitNewRepo.InheritedVariables
      .ToDictionary(variable => variable, Environment.GetEnvironmentVariable, StringComparer.Ordinal);
    string? failure;
    try
    {
      Environment.SetEnvironmentVariable("GIT_DIR", Path.Combine(bareSandbox.Bare, "worktrees", "wt"));
      Environment.SetEnvironmentVariable("GIT_WORK_TREE", bareSandbox.Worktree);
      failure = await GitNewRepo.InitAsync(target, initialBranch: null, CancellationToken.None);
    }
    finally
    {
      foreach (KeyValuePair<string, string?> keyValuePair in saved)
      {
        Environment.SetEnvironmentVariable(keyValuePair.Key, keyValuePair.Value);
      }
    }

    failure.ShouldBeNull();
    Directory.Exists(Path.Combine(target, ".git")).ShouldBeTrue();
    (await bareSandbox.CoreBareAsync()).ShouldBe("true");
  }

  [Proves(typeof(GitNewRepo), nameof(GitNewRepo.InitAsync))]
  public static async Task WorktreeRoot_Should_RefuseByNameAndKeepCoreBare()
  {
    using BareSandbox bareSandbox = await BareSandbox.CreateAsync();

    string? failure = await GitNewRepo.InitAsync(bareSandbox.Worktree, initialBranch: null, CancellationToken.None);

    failure.ShouldNotBeNull();
    failure.ShouldContain(bareSandbox.Worktree);
    failure.ShouldContain("root of a work tree");
    File.Exists(Path.Combine(bareSandbox.Worktree, ".git")).ShouldBeTrue();
    (await bareSandbox.CoreBareAsync()).ShouldBe("true");
  }

  [Proves(typeof(GitNewRepo), nameof(GitNewRepo.InitAsync))]
  public static async Task BareRepo_Should_RefuseByNameAndKeepCoreBare()
  {
    using BareSandbox bareSandbox = await BareSandbox.CreateAsync();

    string? failure = await GitNewRepo.InitAsync(bareSandbox.Bare, initialBranch: null, CancellationToken.None);

    failure.ShouldNotBeNull();
    failure.ShouldContain(bareSandbox.Bare);
    failure.ShouldContain("bare repo");
    (await bareSandbox.CoreBareAsync()).ShouldBe("true");
  }

  [Proves(typeof(GitNewRepo), nameof(GitNewRepo.InitAsync))]
  public static async Task UnignoredDirectoryInWorktree_Should_RefuseAndNameTheWorktree()
  {
    using BareSandbox bareSandbox = await BareSandbox.CreateAsync();
    string target = Directory.CreateDirectory(Path.Combine(bareSandbox.Worktree, "plain", "app")).FullName;

    string? failure = await GitNewRepo.InitAsync(target, initialBranch: null, CancellationToken.None);

    failure.ShouldNotBeNull();
    failure.ShouldContain("wt, which does not ignore plain/app");
    Directory.Exists(Path.Combine(target, ".git")).ShouldBeFalse();
  }

  [Proves(typeof(GitNewRepo), nameof(GitNewRepo.InitAsync))]
  public static async Task IgnoredDirectoryInWorktree_Should_InitANestedRepo()
  {
    using BareSandbox bareSandbox = await BareSandbox.CreateAsync();
    string target = Directory.CreateDirectory(Path.Combine(bareSandbox.Worktree, "artifacts", "smoke", "app")).FullName;

    string? failure = await GitNewRepo.InitAsync(target, "master", CancellationToken.None);

    failure.ShouldBeNull();
    Directory.Exists(Path.Combine(target, ".git")).ShouldBeTrue();
    CommandOutput branchCommandOutput = await GitNewRepo.Git(target, "symbolic-ref", "--short", "HEAD").CaptureAsync();
    branchCommandOutput.Stdout.Trim().ShouldBe("master");
    (await bareSandbox.CoreBareAsync()).ShouldBe("true");
  }

  [Proves(typeof(GitNewRepo), nameof(GitNewRepo.Git))]
  public static async Task RawInitLiteral_Should_AppearOnlyInGitNewRepo()
  {
    string root = RepoRoot();
    const string helper = "tools/dev-cli/services/git-new-repo.cs";
    const string needle = "\"init\"";
    CommandOutput listedCommandOutput = await GitNewRepo.Git(root, "ls-files", "--", "*.cs").CaptureAsync();
    listedCommandOutput.ExitCode.ShouldBe(0, listedCommandOutput.Combined);

    bool HasRawInitLiteral(string path)
    {
      string source = File.ReadAllText(Path.Combine(root, path));
      string? databaseUsage = path switch
      {
        "tools/dev-cli/endpoints/db-init-command.cs" => "[NuruRoute(\"init\",",
        "tools/dev-cli/services/template-smoke/template-smoke-dev-cli.cs" => "RunDatabaseCommandAsync(\"init\")",
        _ => null,
      };
      if (databaseUsage is not null)
        source = source.Replace(databaseUsage, string.Empty, StringComparison.Ordinal);

      return source.Contains(needle, StringComparison.Ordinal);
    }

    string[] offenders =
    [
      .. listedCommandOutput.Stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Where(path => !string.Equals(path, helper, StringComparison.Ordinal))
        .Where(path => File.Exists(Path.Combine(root, path)))
        .Where(HasRawInitLiteral),
    ];

    offenders.ShouldBeEmpty(
      $"Pass {needle} to git only through GitNewRepo.InitAsync ({helper}); it clears an inherited git environment and refuses an existing repo.");
  }

  private static string RepoRoot()
  {
    DirectoryInfo? directoryInfo = new(AppContext.BaseDirectory);
    while (directoryInfo is not null && !Path.Exists(Path.Combine(directoryInfo.FullName, ".git")))
    {
      directoryInfo = directoryInfo.Parent;
    }

    return directoryInfo.ShouldNotBeNull().FullName;
  }
}

file sealed class BareSandbox : IDisposable
{
  private BareSandbox(string root)
  {
    Root = root;
    Bare = Path.Combine(root, "bare.git");
    Worktree = Path.Combine(root, "wt");
  }

  internal string Root { get; }

  internal string Bare { get; }

  internal string Worktree { get; }

  internal static async Task<BareSandbox> CreateAsync()
  {
    var bareSandbox = new BareSandbox(Directory.CreateTempSubdirectory("git-new-repo-").FullName);
    string source = Directory.CreateDirectory(Path.Combine(bareSandbox.Root, "src")).FullName;
    (await GitNewRepo.InitAsync(source, "master", CancellationToken.None)).ShouldBeNull();
    File.WriteAllText(Path.Combine(source, ".gitignore"), "artifacts/\n");
    await RunAsync(source, "add", "-A");
    await RunAsync(
      source,
      "-c", "user.email=git-new-repo@local",
      "-c", "user.name=git-new-repo",
      "-c", "commit.gpgsign=false",
      "commit", "-m", "seed");
    await RunAsync(bareSandbox.Root, "clone", "--quiet", "--bare", source, bareSandbox.Bare);
    await RunAsync(bareSandbox.Bare, "worktree", "add", "--quiet", bareSandbox.Worktree);
    (await bareSandbox.CoreBareAsync()).ShouldBe("true");
    return bareSandbox;
  }

  internal async Task<string> CoreBareAsync()
  {
    CommandOutput commandOutput = await GitNewRepo.Git(Root, "config", "--file", Path.Combine(Bare, "config"), "core.bare")
      .CaptureAsync();
    return commandOutput.Stdout.Trim();
  }

  public void Dispose() => Directory.Delete(Root, recursive: true);

  private static async Task RunAsync(string directory, params string[] arguments)
  {
    CommandOutput commandOutput = await GitNewRepo.Git(directory, arguments).CaptureAsync();
    commandOutput.ExitCode.ShouldBe(0, commandOutput.Combined);
  }
}
