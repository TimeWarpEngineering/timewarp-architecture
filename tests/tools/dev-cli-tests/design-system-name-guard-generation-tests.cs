#region Purpose
// Proves generation drops the design-system product-name guard and keeps the rest of the contract.
#endregion

#region Design
// The guarded name is whatever client-name token the contract fixture composes. The test never
// spells it. dotnet new runs in its own DOTNET_CLI_HOME over copies of the two contract files and
// the SPA integration csproj, with the template-repository symbol forced false, and the app name
// set to that token. The generated contract must still name its tests and expect the product name
// from BrandOptions (brandOptions.ProductName). It must not contain the guarded client name: a
// source-name literal would be rewritten into that name. It must no longer mention the helper.
// The generated files must not contain two blank lines in a row: a region with a blank line on
// both sides leaves that pair.
// A second pass reads every .cs and .razor file generation keeps, starting from package items minus
// the unconditional excludes in .template.config/template.json, with those regions removed, and
// fails when a one-line literal string.Concat or string + chain composes a client name. That is
// the evasion the name scan cannot see. The dev CLI is in that pass, and a file the same excludes
// name is not.
#endregion

namespace DesignSystemNameGuardGeneration_;

internal class Generate_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Generate_Given_>();

  public static async Task RejectedName_Should_DropTheGuardAndKeepTheContract()
  {
    string root = NameGuardGeneration.RepoRoot();
    NameGuardGeneration.GuardedName(root, out string rejectedName).ShouldBeTrue("fixture should compose a listed client name");

    DirectoryInfo workspaceDirectoryInfo = Directory.CreateTempSubdirectory("name-guard-");
    string templateDir = Path.Combine(workspaceDirectoryInfo.FullName, "template");
    string hive = Path.Combine(workspaceDirectoryInfo.FullName, "hive");
    string outputDir = Path.Combine(workspaceDirectoryInfo.FullName, "out");
    Directory.CreateDirectory(templateDir);
    Directory.CreateDirectory(hive);
    using CancellationTokenSource cancellationTokenSource = new(TimeSpan.FromMinutes(3));
    try
    {
      NameGuardGeneration.WriteProbeTemplate(root, templateDir);
      CommandOutput installCommandOutput = await NameGuardGeneration.InHive(DotNet.New(), hive, templateDir)
        .Install(templateDir)
        .WithNoValidation()
        .CaptureAsync(cancellationTokenSource.Token);
      installCommandOutput.Success.ShouldBeTrue(installCommandOutput.Combined);

      CommandOutput generateCommandOutput = await NameGuardGeneration.InHive(DotNet.New(NameGuardGeneration.ShortName), hive, templateDir)
        .WithName(rejectedName)
        .WithOutput(outputDir)
        .WithForce()
        .WithNoValidation()
        .CaptureAsync(cancellationTokenSource.Token);
      generateCommandOutput.Success.ShouldBeTrue(generateCommandOutput.Combined);

      string tests = File.ReadAllText(Path.Combine(outputDir, NameGuardGeneration.TestsFileName));
      string fixture = File.ReadAllText(Path.Combine(outputDir, NameGuardGeneration.FixtureFileName));
      string project = File.ReadAllText(Path.Combine(outputDir, NameGuardGeneration.ProjectFileName));

      tests.ShouldContain("List_Every_Part_In_Page_Order");
      tests.ShouldContain("Keep_Stored_Choices_On_The_Form_Fields_Only");
      tests.ShouldContain("brandOptions.ProductName");
      tests.ShouldNotContain(rejectedName);
      tests.ShouldNotContain("SourceProductName");
      fixture.ShouldNotContain("SourceProductName");
      tests.ShouldNotContain("\n\n\n");
      fixture.ShouldNotContain("\n\n\n");
      tests.ShouldNotContain(NameGuardGeneration.CSharpDirective);
      fixture.ShouldNotContain(NameGuardGeneration.CSharpDirective);
      project.ShouldContain("api;grpc;yarp;postgres");
      project.ShouldNotContain("templateRepository");
      project.ShouldNotContain(NameGuardGeneration.XmlDirective);
    }
    finally
    {
      CommandOutput uninstallCommandOutput = await NameGuardGeneration.InHive(DotNet.New(), hive, templateDir)
        .Uninstall(templateDir)
        .WithNoValidation()
        .CaptureAsync();
      _ = uninstallCommandOutput;
      workspaceDirectoryInfo.Delete(recursive: true);
    }
  }
}

internal class ShippingSources_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ShippingSources_Given_>();

  public static async Task ComposedClientName_Should_StayInsideTemplateRepositoryRegions()
  {
    string root = NameGuardGeneration.RepoRoot();
    ClientNameScan.TryReadNames(root, out IReadOnlyList<string> names, out string? error).ShouldBeTrue(error);
    ShippingSourceScan.TryReadUnconditionalExcludes(root, out string[] excludes, out string? excludeError)
      .ShouldBeTrue(excludeError);
    excludes.ShouldContain("tools/dev-cli/services/client-name-scan.cs");
    List<string> hits = [];
    bool scannedDevCli = false;
    bool scannedNameScan = false;
    bool scannedFixture = false;
    const string fixtureRelativePath =
      "tests/container-apps/web/web-spa-integration-tests/features/design-system/" + NameGuardGeneration.FixtureFileName;
    foreach (string file in await ShippingSourceScan.ShippingSourcesAsync(root, excludes))
    {
      string relative = Path.GetRelativePath(root, file).Replace('\\', '/');
      relative.ShouldNotStartWith("artifacts/");
      relative.ShouldNotStartWith("goldens/");
      relative.ShouldNotStartWith("tools/agent-identity-cli/");
      if (relative == "tools/dev-cli/dev.cs")
      {
        scannedDevCli = true;
      }

      if (relative == "tools/dev-cli/services/client-name-scan.cs")
      {
        scannedNameScan = true;
      }

      if (relative == fixtureRelativePath)
      {
        scannedFixture = true;
      }

      string stripped = NameGuardGeneration.WithoutTemplateRepository(File.ReadAllText(file));
      foreach (string composed in NameGuardGeneration.ComposedLiterals(stripped))
      {
        foreach (string name in names)
        {
          if (composed.Contains(name, StringComparison.OrdinalIgnoreCase))
          {
            hits.Add(relative + ": " + composed);
          }
        }
      }
    }

    scannedDevCli.ShouldBeTrue();
    scannedNameScan.ShouldBeFalse();
    scannedFixture.ShouldBeTrue();
    hits.ShouldBeEmpty();
  }
}
