#region Purpose
// Guards the platform pin check (task 619): every platform pin in root Directory.Packages.props equals
// <Version> in source/Directory.Build.props, and a stale pin fails the check and is named.
#endregion

namespace PlatformPinRules_;

internal partial class FindPinErrors_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FindPinErrors_Given_>();

  private const int PlatformPinCount = 11;
  private const string SourceBuildProps = "source/Directory.Build.props";

  public static Task Repository_Should_PinEveryPlatformPackageAtTheSourceVersion()
  {
    string root = ReleasePackages_.Repository.Root();
    string packagesProps = File.ReadAllText(Path.Combine(root, PlatformPinRules.PackagesPropsFileName));
    string version = SourceVersion(File.ReadAllText(Path.Combine(root, SourceBuildProps)));

    PlatformPinRules.FindPinErrors(packagesProps, version).ShouldBeEmpty();
    PlatformPinRules.TryEvaluatePlatformPins(packagesProps, version, out _, out int pinCount).ShouldBeTrue();
    pinCount.ShouldBe(PlatformPinCount);
    return Task.CompletedTask;
  }

  public static Task VersionLineEditAlone_Should_NameEveryStalePin()
  {
    string root = ReleasePackages_.Repository.Root();
    string packagesProps = File.ReadAllText(Path.Combine(root, PlatformPinRules.PackagesPropsFileName));
    string version = SourceVersion(File.ReadAllText(Path.Combine(root, SourceBuildProps)));
    const string bumped = "9.8.7-beta.619";

    IReadOnlyList<string> errors = PlatformPinRules.FindPinErrors(packagesProps, bumped);

    errors.Count.ShouldBe(PlatformPinCount);
    foreach (string include in new[]
    {
      "TimeWarp.Foundation.Domain", "TimeWarp.Foundation.Contracts", "TimeWarp.Foundation.Application",
      "TimeWarp.Foundation.Infrastructure", "TimeWarp.Foundation.Server", "TimeWarp.Modules",
      "$(TwArchitectureAnalyzersPackageId)", "$(TwArchitectureGeneratorsPackageId)",
      "$(TwArchitectureAttributesPackageId)", "TimeWarp.Identity", "TimeWarp.402",
    })
    {
      errors.ShouldContain($"{include}: Version=\"{version}\" (expected \"{bumped}\")");
    }

    return Task.CompletedTask;
  }

  public static Task OneStalePin_Should_FailAndNameOnlyThatPin()
  {
    const string packagesProps =
      """
      <Project>
        <ItemGroup>
          <PackageVersion Include="TimeWarp.Foundation.Domain" Version="2.0.0-beta.40" />
          <PackageVersion Include="TimeWarp.Identity" Version="2.0.0-beta.38" />
          <PackageVersion Include="TimeWarp.Contracts" Version="2.0.0-beta.38" />
          <PackageVersion Include="SomeOther.Package" Version="1.0.0" />
        </ItemGroup>
      </Project>
      """;

    PlatformPinRules.FindPinErrors(packagesProps, "2.0.0-beta.40")
      .ShouldBe(["TimeWarp.Identity: Version=\"2.0.0-beta.38\" (expected \"2.0.0-beta.40\")"]);
    return Task.CompletedTask;
  }

  public static Task NoPlatformPins_Should_Fail()
  {
    const string packagesProps =
      """
      <Project>
        <ItemGroup>
          <PackageVersion Include="SomeOther.Package" Version="1.0.0" />
        </ItemGroup>
      </Project>
      """;

    PlatformPinRules.FindPinErrors(packagesProps, "2.0.0-beta.40").Count.ShouldBe(1);
    return Task.CompletedTask;
  }

  public static Task StalePin_Should_FailTheReportTheGatesRun()
  {
    string root = Directory.CreateTempSubdirectory("platform-pins-").FullName;
    try
    {
      string path = Path.Combine(root, PlatformPinRules.PackagesPropsFileName);
      File.WriteAllText(path, """<Project><ItemGroup><PackageVersion Include="TimeWarp.402" Version="2.0.0-beta.39" /></ItemGroup></Project>""");

      using (TestTerminal staleTestTerminal = new())
      {
        PlatformPinRules.Report(staleTestTerminal, path, "2.0.0-beta.40").ShouldBeFalse();
        staleTestTerminal.ErrorOutput.ShouldContain("TimeWarp.402: Version=\"2.0.0-beta.39\" (expected \"2.0.0-beta.40\")");
      }

      using (TestTerminal matchingTestTerminal = new())
        PlatformPinRules.Report(matchingTestTerminal, path, "2.0.0-beta.39").ShouldBeTrue();

      using (TestTerminal noVersionTestTerminal = new())
        PlatformPinRules.Report(noVersionTestTerminal, path, null).ShouldBeFalse();
    }
    finally
    {
      Directory.Delete(root, recursive: true);
    }

    return Task.CompletedTask;
  }

  private static string SourceVersion(string props)
  {
    MatchCollection matchCollection = VersionLiteral().Matches(props);
    matchCollection.Count.ShouldBe(1, SourceBuildProps);
    return matchCollection[0].Groups[1].Value;
  }

  [GeneratedRegex(@"<Version>\s*(\d[^<]*?)\s*</Version>")]
  private static partial Regex VersionLiteral();
}
