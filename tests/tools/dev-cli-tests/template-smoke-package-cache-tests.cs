#region Purpose
// Template smoke drops only the smoke version from the package cache and writes the editorconfig
// boundary.
#endregion

namespace TemplateSmokePackageCache_;

internal class RemoveVersionEntries_Given_
{
  private const string SmokeVersion = "2.0.0-smoke";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<RemoveVersionEntries_Given_>();

  public static Task FolderWithSmokeAndPublishedVersions_Should_RemoveOnlySmokeVersion()
  {
    string folder = NewFolder();
    try
    {
      Directory.CreateDirectory(Path.Combine(folder, "timewarp.foundation.domain", SmokeVersion));
      Directory.CreateDirectory(Path.Combine(folder, "timewarp.foundation.domain", "1.2.3"));
      Directory.CreateDirectory(Path.Combine(folder, "timewarp.modules", SmokeVersion));
      Directory.CreateDirectory(Path.Combine(folder, "shouldly", "4.3.0"));

      IReadOnlyList<string> removed = TemplateSmokePackageCache.RemoveVersionEntries(folder, SmokeVersion);

      removed.OrderBy(id => id, StringComparer.Ordinal)
        .ShouldBe(["timewarp.foundation.domain", "timewarp.modules"]);
      Directory.Exists(Path.Combine(folder, "timewarp.foundation.domain", SmokeVersion)).ShouldBeFalse();
      Directory.Exists(Path.Combine(folder, "timewarp.modules", SmokeVersion)).ShouldBeFalse();
      Directory.Exists(Path.Combine(folder, "timewarp.foundation.domain", "1.2.3")).ShouldBeTrue();
      Directory.Exists(Path.Combine(folder, "shouldly", "4.3.0")).ShouldBeTrue();
    }
    finally
    {
      Directory.Delete(folder, recursive: true);
    }

    return Task.CompletedTask;
  }

  public static Task MissingFolder_Should_RemoveNothing()
  {
    string folder = Path.Combine(Path.GetTempPath(), $"smoke-cache-missing-{Guid.NewGuid():N}");

    TemplateSmokePackageCache.RemoveVersionEntries(folder, SmokeVersion).ShouldBeEmpty();
    Directory.Exists(folder).ShouldBeFalse();

    return Task.CompletedTask;
  }

  private static string NewFolder()
  {
    string folder = Path.Combine(Path.GetTempPath(), $"smoke-cache-{Guid.NewGuid():N}");
    Directory.CreateDirectory(folder);
    return folder;
  }
}

internal class ProcessEnvironment_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ProcessEnvironment_Given_>();

  public static Task SmokeRoot_Should_RestoreIntoRunFolderWithUserCacheFallback()
  {
    string smokeRoot = Path.Combine("worktree", "artifacts", "template-smoke");
    string runFolder = TemplateSmokePackageCache.RunFolder(smokeRoot);
    string userFolder = TemplateSmokePackageCache.UserFolder(null, "home");

    IReadOnlyDictionary<string, string> environment = TemplateSmokePackageCache.ProcessEnvironment(runFolder, userFolder);

    runFolder.ShouldBe(Path.Combine(smokeRoot, "nuget-packages"));
    userFolder.ShouldBe(Path.Combine("home", ".nuget", "packages"));
    environment["NUGET_PACKAGES"].ShouldBe(runFolder);
    environment["NUGET_FALLBACK_PACKAGES"].ShouldBe(userFolder);

    return Task.CompletedTask;
  }

  public static Task NuGetPackagesSet_Should_UseItAsUserFolder()
  {
    TemplateSmokePackageCache.UserFolder("/runner/nuget", "home").ShouldBe("/runner/nuget");

    return Task.CompletedTask;
  }
}

internal class PackagesRoots_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<PackagesRoots_Given_>();

  public static Task RunFolderAndFallback_Should_ListRunFolderFirst()
  {
    TemplateSmokePackageCache.PackagesRoots("/run", "/user;/other", "home")
      .ShouldBe(["/run", "/user", "/other"]);

    return Task.CompletedTask;
  }

  public static Task NothingSet_Should_ListUserCache()
  {
    TemplateSmokePackageCache.PackagesRoots(null, null, "home")
      .ShouldBe([Path.Combine("home", ".nuget", "packages")]);

    return Task.CompletedTask;
  }
}

internal class WriteEditorConfigBoundary_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<WriteEditorConfigBoundary_Given_>();

  public static Task MissingSmokeRoot_Should_WriteRootTrueEditorConfig()
  {
    string smokeRoot = Path.Combine(Path.GetTempPath(), $"smoke-root-{Guid.NewGuid():N}");
    try
    {
      string path = TemplateSmokePackageCache.WriteEditorConfigBoundary(smokeRoot);

      path.ShouldBe(Path.Combine(smokeRoot, ".editorconfig"));
      File.ReadAllText(path).ShouldBe("root = true\n");
    }
    finally
    {
      if (Directory.Exists(smokeRoot))
        Directory.Delete(smokeRoot, recursive: true);
    }

    return Task.CompletedTask;
  }

  public static Task ExistingBoundary_Should_RewriteSameContent()
  {
    string smokeRoot = Path.Combine(Path.GetTempPath(), $"smoke-root-{Guid.NewGuid():N}");
    try
    {
      Directory.CreateDirectory(Path.Combine(smokeRoot, "nuget-packages"));
      File.WriteAllText(Path.Combine(smokeRoot, ".editorconfig"), "[*.cs]\nindent_size = 8\n");

      TemplateSmokePackageCache.WriteEditorConfigBoundary(smokeRoot);
      string path = TemplateSmokePackageCache.WriteEditorConfigBoundary(smokeRoot);

      File.ReadAllText(path).ShouldBe("root = true\n");
      Directory.Exists(Path.Combine(smokeRoot, "nuget-packages")).ShouldBeTrue();
      Directory.GetFiles(smokeRoot).ShouldBe([path]);
    }
    finally
    {
      Directory.Delete(smokeRoot, recursive: true);
    }

    return Task.CompletedTask;
  }
}
