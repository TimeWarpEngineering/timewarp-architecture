#region Purpose
// Pins the CSS token scan: an undeclared --twe-* reference fails with file, line, and token; declared, fallback, commented, and build-output cases pass.
#endregion

#region Design
// Find is pure, so most cases pass CssFile records. TrackedTree_Should_FindOnlyTrackedSourceCss
// commits a temp repo through a file-local TempGit (the client-name-scan-tests shape) to pin the git ls-files
// pathspec and the obj/bin filter. The old ProfilePage line from task 594 is the failing fixture.
#endregion

namespace CssTokenScan_;

internal class Find_Given_
{
  private const string Tokens = ":root {\n  --twe-space-3: 12px;\n  --twe-space-6: 24px;\n}\n";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Find_Given_>();

  public static Task UndeclaredToken_Should_ReportPathLineAndToken()
  {
    List<CssTokenScan.Hit> hits = CssTokenScan.Find(
    [
      new("source/tokens.css", Tokens),
      new("source/ProfilePage.razor.css", ".profile-avatar {\n  display: flex;\n  gap: var(--twe-space-4);\n}\n"),
    ]);

    hits.Count.ShouldBe(1);
    hits[0].RelativePath.ShouldBe("source/ProfilePage.razor.css");
    hits[0].Line.ShouldBe(3);
    hits[0].Token.ShouldBe("--twe-space-4");
    return Task.CompletedTask;
  }

  public static Task DeclaredToken_Should_Pass()
  {
    List<CssTokenScan.Hit> hits = CssTokenScan.Find(
    [
      new("source/tokens.css", Tokens),
      new("source/ProfilePage.razor.css", ".profile-avatar { gap: var( --twe-space-3 ); margin: var(--twe-space-6); }\n"),
    ]);

    hits.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task ComponentLocalDeclaration_Should_Pass()
  {
    List<CssTokenScan.Hit> hits = CssTokenScan.Find(
    [
      new("source/Shell.razor.css", ".shell { --twe-nav-rail : 1; }\n.item { opacity: var(--twe-nav-rail); }\n"),
    ]);

    hits.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task Fallback_Should_Pass()
  {
    List<CssTokenScan.Hit> hits = CssTokenScan.Find(
    [
      new("source/KpiStrip.razor.css", ".strip { grid-template-columns: repeat(auto-fit, minmax(var(--twe-kpi-min , 160px), 1fr)); }\n"),
    ]);

    hits.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task Comment_Should_NeitherDeclareNorReference()
  {
    List<CssTokenScan.Hit> hits = CssTokenScan.Find(
    [
      new("source/a.css", "/* --twe-ghost: 1px; and var(--twe-missing) */\n.a {\n  gap: var(--twe-ghost);\n}\n"),
    ]);

    hits.Count.ShouldBe(1);
    hits[0].Line.ShouldBe(3);
    hits[0].Token.ShouldBe("--twe-ghost");
    return Task.CompletedTask;
  }

  public static Task NonTweProperty_Should_Pass()
  {
    List<CssTokenScan.Hit> hits = CssTokenScan.Find(
    [
      new("source/a.css", ".a { color: var(--colorNeutralForeground1); background: var(--nav-bg-color); }\n"),
    ]);

    hits.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task BuildOutputPath_Should_BeSkipped()
  {
    CssTokenScan.IsBuildOutput("source/web/obj/Release/scoped.css").ShouldBeTrue();
    CssTokenScan.IsBuildOutput("source/web/bin/app.css").ShouldBeTrue();
    CssTokenScan.IsBuildOutput("source/web/wwwroot/css/tokens.css").ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static async Task TrackedTree_Should_FindOnlyTrackedSourceCss()
  {
    string root = await TempGit.InitAsync();
    try
    {
      Write(root, "source/web/wwwroot/css/tokens.css", Tokens);
      Write(root, "source/web/features/Page.razor.css", ".page { gap: var(--twe-space-3); }\n.row {\n  gap: var(--twe-space-4);\n}\n");
      Write(root, "source/web/obj/Release/bundle.css", ".x { gap: var(--twe-obj-only); }\n");
      Write(root, "tests/web/fixture.css", ".x { gap: var(--twe-tests-only); }\n");
      await TempGit.CommitAsync(root);

      CssTokenScan.ScanOutcome scanOutcome = await CssTokenScan.ScanAsync(root, CancellationToken.None);
      scanOutcome.Error.ShouldBeNull();
      scanOutcome.Hits.Count.ShouldBe(1);
      scanOutcome.Hits[0].RelativePath.ShouldBe("source/web/features/Page.razor.css");
      scanOutcome.Hits[0].Line.ShouldBe(3);
      scanOutcome.Hits[0].Token.ShouldBe("--twe-space-4");
    }
    finally
    {
      Directory.Delete(root, recursive: true);
    }
  }

  private static void Write(string root, string relativePath, string text)
  {
    string path = Path.Combine(root, relativePath);
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, text);
  }
}

file static class TempGit
{
  internal static async Task<string> InitAsync()
  {
    string root = Directory.CreateTempSubdirectory("css-token-scan-").FullName;
    string? initFailure = await GitNewRepo.InitAsync(root, initialBranch: null, CancellationToken.None);
    initFailure.ShouldBeNull();
    return root;
  }

  internal static async Task CommitAsync(string root)
  {
    await RunAsync(root, "add", "-A");
    await RunAsync(
      root,
      "-c", "user.email=css-token-scan@local",
      "-c", "user.name=css-token-scan",
      "-c", "commit.gpgsign=false",
      "commit",
      "-m", "seed");
  }

  private static async Task RunAsync(string root, params string[] arguments)
  {
    CommandOutput commandOutput = await GitNewRepo.Git(root, arguments).CaptureAsync();
    commandOutput.ExitCode.ShouldBe(0, commandOutput.Combined);
  }
}
