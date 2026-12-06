#region Purpose
// Pins the full-output log of `dev build` and `dev test`: a new run truncates it, each tool run
// appends one titled section, and only GitHub Actions prints the whole log on failure.
#endregion

namespace DevLog_;

internal class DevLog_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<DevLog_Given_>();

  public static Task NewRun_Should_TruncateAndAppendTitledSections()
  {
    string directory = Path.Combine(Path.GetTempPath(), $"dev-log-{Guid.NewGuid():N}");
    string path = Path.Combine(directory, "nested", "build.log");
    try
    {
      DevLog staleDevLog = new(path);
      staleDevLog.Append("old", "stale output");

      DevLog devLog = new(path);
      devLog.Append("dotnet build a.slnx", "a -> a.dll");
      devLog.Append("dotnet build b", "b -> b.dll");

      string text = devLog.Read();
      text.ShouldNotContain("stale output");
      text.ShouldContain("===== dotnet build a.slnx =====");
      text.IndexOf("a -> a.dll", StringComparison.Ordinal).ShouldBeLessThan(text.IndexOf("b -> b.dll", StringComparison.Ordinal));
      devLog.Path.ShouldBe(path);
    }
    finally
    {
      Directory.Delete(directory, recursive: true);
    }

    return Task.CompletedTask;
  }

  public static Task GitHubActions_Should_ShowTheFullLogOnFailure()
  {
    DevLog.ShowsFullLogOnFailure("true").ShouldBeTrue();
    DevLog.ShowsFullLogOnFailure(null).ShouldBeFalse();
    DevLog.ShowsFullLogOnFailure("false").ShouldBeFalse();
    return Task.CompletedTask;
  }
}
