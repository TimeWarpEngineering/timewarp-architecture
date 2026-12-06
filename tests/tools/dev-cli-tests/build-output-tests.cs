#region Purpose
// Pins `dev build` and `dev test` output rules: tool output is captured by default, --verbose
// streams it, quiet is accepted as the default, both verbs end with one verdict line of one shape
// (and the grep an agent wrote for MSBuild output still finds it), the full log has a fixed path,
// and a failed step or test run prints its error lines or failure blocks, not its whole output.
// `dev build` compiles the dev CLI runfile last; its path names a real file and its step
// line says the build skips the NativeAOT link.
#endregion

namespace BuildOutput_;

internal class Select_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Select_Given_>();

  public static Task NoFlags_Should_CaptureOutput()
  {
    BuildOutput.Select(verbose: false, quiet: false).ShouldBe(BuildOutputMode.Capture);
    return Task.CompletedTask;
  }

  public static Task Verbose_Should_StreamOutput()
  {
    BuildOutput.Select(verbose: true, quiet: false).ShouldBe(BuildOutputMode.Stream);
    return Task.CompletedTask;
  }

  public static Task Quiet_Should_CaptureOutputLikeTheDefault()
  {
    BuildOutput.Select(verbose: false, quiet: true).ShouldBe(BuildOutputMode.Capture);
    return Task.CompletedTask;
  }

  public static Task VerboseAndQuiet_Should_StreamOutput()
  {
    BuildOutput.Select(verbose: true, quiet: true).ShouldBe(BuildOutputMode.Stream);
    return Task.CompletedTask;
  }
}

internal partial class Verdict_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Verdict_Given_>();

  public static Task Build_Should_PrintOneLineWithVerdictCountsSecondsAndLog()
  {
    BuildOutput.BuildVerdict(true, 0, 0, TimeSpan.FromMilliseconds(46_812), "/repo/artifacts/dev-logs/build.log")
      .ShouldBe("dev build: PASS 0 Error(s), 0 Warning(s) in 46.8s; full log: /repo/artifacts/dev-logs/build.log");
    BuildOutput.BuildVerdict(false, 2, 1, TimeSpan.FromSeconds(3), "/log")
      .ShouldBe("dev build: FAIL 2 Error(s), 1 Warning(s) in 3.0s; full log: /log");
    return Task.CompletedTask;
  }

  public static Task Test_Should_CountTestRuns()
  {
    BuildOutput.TestVerdict(false, 1, 2, TimeSpan.FromSeconds(12.34), "/log")
      .ShouldBe("dev test: FAIL 1 passed, 2 failed in 12.3s; full log: /log");
    return Task.CompletedTask;
  }

  public static Task EveryVerdict_Should_MatchTheOnePattern()
  {
    string[] lines =
    [
      BuildOutput.BuildVerdict(true, 0, 0, TimeSpan.FromSeconds(1), "/log"),
      BuildOutput.BuildVerdict(false, 1, 0, TimeSpan.FromSeconds(1), "/log"),
      BuildOutput.TestVerdict(true, 3, 0, TimeSpan.FromSeconds(1), "/log"),
      BuildOutput.TestVerdict(false, 0, 0, TimeSpan.FromSeconds(1), "/log"),
    ];

    foreach (string line in lines)
    {
      VerdictPattern().IsMatch(line).ShouldBeTrue(line);
      line.ShouldNotContain('\n');
    }

    return Task.CompletedTask;
  }

  public static Task AgentBuildGrep_Should_FindPassAndFailVerdicts()
  {
    AgentBuildGrep().IsMatch(BuildOutput.BuildVerdict(true, 0, 0, TimeSpan.FromSeconds(1), "/log")).ShouldBeTrue();
    AgentBuildGrep().IsMatch(BuildOutput.BuildVerdict(false, 1, 0, TimeSpan.FromSeconds(1), "/log")).ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task LogPath_Should_SitUnderArtifactsPerVerb()
  {
    BuildOutput.LogPath("/repo", "build").ShouldBe(Path.Combine("/repo", "artifacts/dev-logs", "build.log"));
    BuildOutput.LogPath("/repo", "test").ShouldEndWith("test.log");
    return Task.CompletedTask;
  }

  [GeneratedRegex(BuildOutput.VerdictPattern)]
  private static partial Regex VerdictPattern();

  [GeneratedRegex(@"error|warning|Build succeeded|Build FAILED|Warning\(s\)|Error\(s\)")]
  private static partial Regex AgentBuildGrep();
}

internal class FailedStepLines_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FailedStepLines_Given_>();

  private const string FailedBuild = """
      Determining projects to restore...
      timewarp-architecture-convention-analyzers -> /repo/bin/Release/net11.0/analyzers.dll
      TSFILE: /repo/wwwroot/js/app.js
    /repo/tests/a-tests.cs(18,22): error JARIBU1002: Test 'Two_Should_Pass' reaches no assertion
    /repo/src/b.cs(3,1): warning CS0168: The variable 'x' is declared but never used

    Build FAILED.

    /repo/tests/a-tests.cs(18,22): error JARIBU1002: Test 'Two_Should_Pass' reaches no assertion
    /repo/src/b.cs(3,1): warning CS0168: The variable 'x' is declared but never used
        1 Warning(s)
        1 Error(s)
    """;

  public static Task MsBuildOutput_Should_KeepEachErrorOnce()
  {
    BuildOutput.FailedStepLines(FailedBuild).ShouldBe(
      ["/repo/tests/a-tests.cs(18,22): error JARIBU1002: Test 'Two_Should_Pass' reaches no assertion"]);
    BuildOutput.ErrorLines(FailedBuild).Length.ShouldBe(1);
    BuildOutput.WarningLines(FailedBuild).Length.ShouldBe(1);
    return Task.CompletedTask;
  }

  public static Task NoErrorLine_Should_PrintTheTail()
  {
    string output = string.Join('\n', Enumerable.Range(1, 60).Select(i => $"line {i}")) + "\n\n";

    string[] lines = BuildOutput.FailedStepLines(output);

    lines.Length.ShouldBe(BuildOutput.TailLines);
    lines[^1].ShouldBe("line 60");
    return Task.CompletedTask;
  }
}

internal class FailureLines_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FailureLines_Given_>();

  private const string FailedRun = """
    Running tests from /repo/bin/Release/net11.0/dev-cli-tests.dll (net11.0|x64)
    failed One_Should_Fail (70ms)
      ShouldAssertException: 1
        should be
    2
        but was not
      from /repo/bin/Release/net11.0/dev-cli-tests.dll (net11.0|x64)
      ShouldAssertException: 1
        at ZzTemp_.Fail_Given_.One_Should_Fail() in /repo/tests/zz-temp-fail-tests.cs:14
        at System.Reflection.MethodBaseInvoker.InvokeWithNoArgs(Object obj, BindingFlags invokeAttr)
    failed Three_Should_Throw (0ms)
      InvalidOperationException: boom
      from /repo/bin/Release/net11.0/dev-cli-tests.dll (net11.0|x64)
        at ZzTemp_.Fail_Given_.Three_Should_Throw() in /repo/tests/zz-temp-fail-tests.cs:24
    /repo/bin/Release/net11.0/dev-cli-tests.dll (net11.0|x64) failed with 2 error(s) [+1/x2/?0] (660ms)

      In process file artifacts produced:
        - /repo/artifacts/coverage/dev-cli-tests/coverage.cobertura.xml

    Test run summary: Failed!
      total: 3
      failed: 2
    """;

  public static Task MtpOutput_Should_KeepEachFailedTestMessageAndSourceFrame()
  {
    BuildOutput.FailureLines(FailedRun).ShouldBe(
    [
      "failed One_Should_Fail (70ms)",
      "  ShouldAssertException: 1",
      "    should be",
      "2",
      "    but was not",
      "    at ZzTemp_.Fail_Given_.One_Should_Fail() in /repo/tests/zz-temp-fail-tests.cs:14",
      "failed Three_Should_Throw (0ms)",
      "  InvalidOperationException: boom",
      "    at ZzTemp_.Fail_Given_.Three_Should_Throw() in /repo/tests/zz-temp-fail-tests.cs:24",
    ]);
    return Task.CompletedTask;
  }

  public static Task OtherOutput_Should_PrintTheTail()
  {
    BuildOutput.FailureLines("Unhandled exception.\nSystem.Exception: crash\n").ShouldBe(
      ["Unhandled exception.", "System.Exception: crash"]);
    return Task.CompletedTask;
  }
}

internal class DevCliRunfile_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<DevCliRunfile_Given_>();

  public static Task RepositoryRoot_Should_NameTheDevCliEntryPoint()
  {
    string path = Path.Combine(RepoRoot(), BuildOutput.DevCliRunfile);

    File.Exists(path).ShouldBeTrue(path);
    File.ReadAllText(path).ShouldContain("NuruApp.CreateBuilder()");
    return Task.CompletedTask;
  }

  public static Task StepText_Should_NameTheRunfileAndSkipTheAotLink()
  {
    BuildOutput.DevCliStepText.ShouldContain(BuildOutput.DevCliRunfile);
    BuildOutput.DevCliStepText.ShouldContain("no NativeAOT link");
    BuildOutput.DevCliStepText.ShouldNotContain('\n');
    return Task.CompletedTask;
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
