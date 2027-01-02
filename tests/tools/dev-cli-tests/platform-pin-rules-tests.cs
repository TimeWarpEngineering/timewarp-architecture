#region Purpose
// Guards the platform pin checks (tasks 619, 621): in this repository every platform pin in root
// Directory.Packages.props reads $(TimeWarpPlatformVersion), so editing <Version> in
// source/Directory.Build.props alone moves all 13; the template pack writes that version into each pin
// of the shipped file; and a generated app's pins are literals at that version with no version-read
// property left.
#endregion

namespace PlatformPinRules_;

internal partial class FindPinErrors_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FindPinErrors_Given_>();

  private const string SourceBuildProps = "source/Directory.Build.props";
  private const string SourceVersionProps = "msbuild/timewarp-source-version.props";
  private const string PlatformPackagesProps = "msbuild/timewarp-platform-packages.props";
  private const string TemplateProject = "timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj";

  private static readonly string[] PlatformPackageIds =
  [
    "TimeWarp.Foundation.Domain", "TimeWarp.Foundation.Contracts", "TimeWarp.Foundation.Application",
    "TimeWarp.Foundation.Infrastructure", "TimeWarp.Foundation.Server", "TimeWarp.Modules",
    "TimeWarp.Architecture.Analyzers", "TimeWarp.Architecture.Generators", "TimeWarp.Architecture.Attributes",
    "TimeWarp.Identity", "TimeWarp.Mail", "TimeWarp.Mail.Inbound", "TimeWarp.402",
  ];

  public static Task Repository_Should_ReadTheOneVersionPropertyOnEveryPlatformPin()
  {
    string packagesProps = RepositoryPackagesProps();

    PlatformPinRules.FindRepositoryPinErrors(packagesProps).ShouldBeEmpty();
    PlatformPinRules.TryEvaluatePlatformPins(packagesProps, PlatformPinRules.PinPropertyReference, out _, out int pinCount).ShouldBeTrue();
    pinCount.ShouldBe(PlatformPinRules.PlatformPinCount);
    return Task.CompletedTask;
  }

  public static Task LiteralPinInRepository_Should_FailAndNameThatPin()
  {
    string packagesProps = RepositoryPackagesProps().Replace(
      "Include=\"TimeWarp.Identity\" Version=\"$(TimeWarpPlatformVersion)\"",
      "Include=\"TimeWarp.Identity\" Version=\"2.0.0-beta.40\"",
      StringComparison.Ordinal);

    PlatformPinRules.FindRepositoryPinErrors(packagesProps)
      .ShouldBe(["TimeWarp.Identity: Version=\"2.0.0-beta.40\" (expected \"$(TimeWarpPlatformVersion)\")"]);
    return Task.CompletedTask;
  }

  public static Task LiteralPropertyDefinition_Should_Fail()
  {
    string packagesProps = RepositoryPackagesProps().Replace(
      PlatformPinRules.PinPropertyDefinition,
      "<TimeWarpPlatformVersion>2.0.0-beta.40</TimeWarpPlatformVersion>",
      StringComparison.Ordinal);

    IReadOnlyList<string> errors = PlatformPinRules.FindRepositoryPinErrors(packagesProps);

    errors.Count.ShouldBe(1);
    errors[0].ShouldContain(PlatformPinRules.PinPropertyDefinition);
    return Task.CompletedTask;
  }

  public static Task LiteralPinInRepository_Should_FailTheReportAndNameThePackStep()
  {
    string root = Directory.CreateTempSubdirectory("platform-pins-").FullName;
    try
    {
      string path = Path.Combine(root, PlatformPinRules.PackagesPropsFileName);
      File.WriteAllText(path, RepositoryPackagesProps().Replace(
        "Include=\"TimeWarp.402\" Version=\"$(TimeWarpPlatformVersion)\"",
        "Include=\"TimeWarp.402\" Version=\"2.0.0-beta.39\"",
        StringComparison.Ordinal));

      using (TestTerminal literalTestTerminal = new())
      {
        PlatformPinRules.ReportRepository(literalTestTerminal, path).ShouldBeFalse();
        literalTestTerminal.ErrorOutput.ShouldContain("TimeWarp.402: Version=\"2.0.0-beta.39\"");
        literalTestTerminal.ErrorOutput.ShouldContain("TimeWarpStampPlatformPins");
      }

      File.WriteAllText(path, RepositoryPackagesProps());
      using TestTerminal propertyTestTerminal = new();
      PlatformPinRules.ReportRepository(propertyTestTerminal, path).ShouldBeTrue();
    }
    finally
    {
      Directory.Delete(root, recursive: true);
    }

    return Task.CompletedTask;
  }

  public static async Task VersionLineEditAlone_Should_MoveEveryPlatformPin()
  {
    string repository = ReleasePackages_.Repository.Root();
    string root = Directory.CreateTempSubdirectory("platform-pins-version-").FullName;
    try
    {
      string sourceProps = File.ReadAllText(Path.Combine(repository, SourceBuildProps));
      string bumped = sourceProps.Replace($">{SourceVersion(sourceProps)}<", ">9.8.7-beta.621<", StringComparison.Ordinal);
      Write(root, SourceBuildProps, bumped);
      foreach (string relativePath in new[] { PlatformPinRules.PackagesPropsFileName, SourceVersionProps, PlatformPackagesProps })
        Write(root, relativePath, File.ReadAllText(Path.Combine(repository, relativePath)));
      string probe = Write(root, "probe.proj", "<Project><Import Project=\"Directory.Packages.props\" /></Project>");

      CommandOutput commandOutput = await DotNet.Builder()
        .WithArguments("msbuild", probe, "-nologo", "-nodeReuse:false", "-getItem:PackageVersion")
        .WithNoValidation()
        .CaptureAsync();

      commandOutput.ExitCode.ShouldBe(0, commandOutput.Stdout + commandOutput.Stderr);
      IReadOnlyList<(string Id, string Version)> pins = PlatformPinRules.ParsePackageVersionItems(commandOutput.Stdout);
      pins.Where(pin => pin.Version == "9.8.7-beta.621").Select(pin => pin.Id)
        .ShouldBe(PlatformPackageIds, ignoreOrder: true);
    }
    finally
    {
      Directory.Delete(root, recursive: true);
    }
  }

  public static async Task TemplatePack_Should_StampTheLiteralVersionIntoEveryPin()
  {
    string repository = ReleasePackages_.Repository.Root();
    string version = SourceVersion(File.ReadAllText(Path.Combine(repository, SourceBuildProps)));
    string root = Directory.CreateTempSubdirectory("platform-pins-stamp-").FullName;
    try
    {
      string stamped = Path.Combine(root, PlatformPinRules.PackagesPropsFileName);
      CommandOutput commandOutput = await DotNet.Builder()
        .WithArguments(
          "msbuild", Path.Combine(repository, TemplateProject), "-nologo", "-nodeReuse:false",
          "-t:TimeWarpStampPlatformPins", $"-p:TimeWarpStampedPackagesProps={stamped}")
        .WithNoValidation()
        .CaptureAsync();

      commandOutput.ExitCode.ShouldBe(0, commandOutput.Stdout + commandOutput.Stderr);
      string stampedText = File.ReadAllText(stamped);
      PlatformPinRules.TryEvaluatePlatformPins(stampedText, version, out List<string> failures, out int pinCount).ShouldBeTrue(string.Join("; ", failures));
      pinCount.ShouldBe(PlatformPinRules.PlatformPinCount);
      stampedText.ShouldNotContain($"Version=\"{PlatformPinRules.PinPropertyReference}\"");
      stampedText.ShouldContain(PlatformPinRules.PinPropertyDefinition);
    }
    finally
    {
      Directory.Delete(root, recursive: true);
    }
  }

  public static Task StampedLiteralPins_Should_PassTheGeneratedAppCheck()
  {
    const string packagesProps =
      """
      <Project>
        <ItemGroup>
          <PackageVersion Include="TimeWarp.Foundation.Domain" Version="2.0.0-beta.40" />
          <PackageVersion Include="$(TwArchitectureAnalyzersPackageId)" Version="2.0.0-beta.40" />
          <PackageVersion Include="TimeWarp.Contracts" Version="2.0.0-beta.38" />
        </ItemGroup>
      </Project>
      """;

    PlatformPinRules.FindPinErrors(packagesProps, "2.0.0-beta.40").ShouldBeEmpty();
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

  public static Task UnstampedGeneratedApp_Should_FailOnTheVersionProperty()
  {
    string packagesProps = RepositoryPackagesProps();

    IReadOnlyList<string> errors = PlatformPinRules.FindPinErrors(packagesProps, "2.0.0-beta.40");

    errors.Count(error => error.Contains("(expected \"2.0.0-beta.40\")", StringComparison.Ordinal)).ShouldBe(PlatformPinRules.PlatformPinCount);
    errors.ShouldContain(error => error.StartsWith("TimeWarpPlatformVersion is still in the generated app", StringComparison.Ordinal));
    errors.ShouldContain(error => error.StartsWith("TimeWarpSourceVersion is still in the generated app", StringComparison.Ordinal));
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
    PlatformPinRules.FindRepositoryPinErrors(packagesProps).Count.ShouldBe(1);
    return Task.CompletedTask;
  }

  public static Task StalePin_Should_FailTheGeneratedAppReportAndNameThePackStep()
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
        staleTestTerminal.ErrorOutput.ShouldContain("TimeWarpStampPlatformPins");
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

  public static Task AppVersionBump_Should_FailWhenAPlatformPinMoves()
  {
    List<(string Id, string Version)> before =
    [
      .. PlatformPackageIds.Select(id => (id, "2.0.0-beta.40")),
      ("TimeWarp.Contracts", "2.0.0-beta.38"),
    ];
    List<(string Id, string Version)> moved =
    [
      .. before.Select(pin => pin.Id == "TimeWarp.Modules" ? (pin.Id, PlatformPinRules.AppVersionProbe) : pin),
    ];

    PlatformPinRules.FindAppVersionDriftErrors(before, before, "2.0.0-beta.40").ShouldBeEmpty();
    PlatformPinRules.FindAppVersionDriftErrors(before, moved, "2.0.0-beta.40")
      .ShouldBe([$"TimeWarp.Modules: 2.0.0-beta.40 -> {PlatformPinRules.AppVersionProbe}"]);
    PlatformPinRules.FindAppVersionDriftErrors([.. before.Skip(1)], before, "2.0.0-beta.40").Count.ShouldBe(1);
    return Task.CompletedTask;
  }

  public static Task GeneratedAppBuildProps_Should_NotSayThePinsReadItsVersion()
  {
    string repositoryBuildProps = File.ReadAllText(Path.Combine(ReleasePackages_.Repository.Root(), SourceBuildProps));
    string generatedBuildProps = TemplateRepositoryRegion().Replace(repositoryBuildProps, "$1");

    PlatformPinRules.FindAppBuildPropsErrors(repositoryBuildProps).ShouldNotBeEmpty();
    generatedBuildProps.ShouldNotBe(repositoryBuildProps);
    PlatformPinRules.FindAppBuildPropsErrors(generatedBuildProps).ShouldBeEmpty();
    return Task.CompletedTask;
  }

  private static string RepositoryPackagesProps() =>
    File.ReadAllText(Path.Combine(ReleasePackages_.Repository.Root(), PlatformPinRules.PackagesPropsFileName));

  private static string SourceVersion(string props)
  {
    MatchCollection matchCollection = VersionLiteral().Matches(props);
    matchCollection.Count.ShouldBe(1, SourceBuildProps);
    return matchCollection[0].Groups[1].Value;
  }

  private static string Write(string root, string relativePath, string content)
  {
    string path = Path.GetFullPath(Path.Combine(root, relativePath));
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, content);
    return path;
  }

  [GeneratedRegex(@"<!--\x23if \(templateRepository\)-->.*?<!--\x23else-->(.*?)<!--\x23endif-->", RegexOptions.Singleline)]
  private static partial Regex TemplateRepositoryRegion();

  [GeneratedRegex(@"<Version>\s*(\d[^<]*?)\s*</Version>")]
  private static partial Regex VersionLiteral();
}
