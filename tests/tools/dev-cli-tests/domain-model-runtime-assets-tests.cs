#region Purpose
// Pins the compile-only Ramani reference: the web server's runtime copy-local set has no
// TimeWarp.Ramani assembly and its package graph has no Ramani package, so Ramani brings no
// TimeWarp.Builder either, while the domain tests (which run Definition()) still get both, and
// web-infrastructure copies the compile DLL for EF design-time without publishing it.
#endregion

#region Design
// The probe reads RuntimeCopyLocalItems from ResolvePackageAssets with `dotnet msbuild -restore
// -getItem`, which is the package-asset list publish copies, without a full publish. The domain
// tests are the positive control: they keep a normal reference, so the same probe must find the
// assemblies there, or the negative result on the server proves nothing. TimeWarp.Builder is not
// asserted absent from the server: TimeWarp.Terminal already depends on it. The graph check reads
// the restored assets file and finds no TimeWarp.Ramani library, so no Builder copy is Ramani's.
// RamaniDesignTimeAssembly is a separate item: ExcludeAssets=runtime keeps the DLL out of
// copy-local, so the design-time copy takes it from the package lib folder and puts it next to
// web-infrastructure output with CopyToPublishDirectory=Never for ContainsForeignMigrations. That
// copy is not a RuntimeCopyLocalItems package asset, so the publish check reads the web server's
// ResolvedFileToPublish list from ComputeResolvedFilesToPublishList, which runs the
// ExcludeRamaniDesignTimeAssemblyFromPublish strip and is the list publish copies. That probe
// passes the test assembly's AssemblyConfiguration: ComputeResolvedFilesToPublishList reads
// referenced projects' static-web-asset manifests under obj/$(Configuration), and MSBuild
// defaults to Debug. CI's `dev build` is Release only, so a Debug evaluation fails looking for
// obj/Debug/.../staticwebassets.build.json.
#endregion

namespace DomainModelRuntimeAssets_;

internal class RuntimeCopyLocal_Given_RamaniCompileOnly
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<RuntimeCopyLocal_Given_RamaniCompileOnly>();

  private const string WebServerProject = "source/container-apps/web/projects/web-server/web-server.csproj";
  private const string WebInfrastructureProject = "source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj";
  private const string WebDomainTestsProject = "tests/container-apps/web/web-domain-tests/web-domain-tests.csproj";

  public static async Task WebServer_Should_CopyNoRamaniAssembly()
  {
    ProjectAssets projectAssets = await ProjectAssetsAsync(WebServerProject);

    projectAssets.RuntimeCopyLocalFileNames.ShouldNotBeEmpty();
    projectAssets.RuntimeCopyLocalFileNames.Where(IsRamani).ShouldBeEmpty();
  }

  public static async Task WebServer_Should_HaveNoRamaniPackageInItsGraph()
  {
    ProjectAssets projectAssets = await ProjectAssetsAsync(WebServerProject);

    projectAssets.LibraryNames.ShouldNotBeEmpty();
    projectAssets.LibraryNames.Where(IsRamani).ShouldBeEmpty();
  }

  public static async Task IdentityTests_Should_CopyRamaniAndBuilderAssemblies()
  {
    ProjectAssets projectAssets = await ProjectAssetsAsync("tests/libraries/timewarp-identity-tests/timewarp-identity-tests.csproj");

    projectAssets.RuntimeCopyLocalFileNames.ShouldContain("TimeWarp.Ramani.Classes.dll");
    projectAssets.RuntimeCopyLocalFileNames.ShouldContain("TimeWarp.Builder.dll");
  }

  public static async Task WebDomainTests_Should_CopyRamaniAndBuilderAssemblies()
  {
    ProjectAssets projectAssets = await ProjectAssetsAsync(WebDomainTestsProject);

    projectAssets.RuntimeCopyLocalFileNames.ShouldContain("TimeWarp.Ramani.Classes.dll");
    projectAssets.RuntimeCopyLocalFileNames.ShouldContain("TimeWarp.Builder.dll");
    projectAssets.LibraryNames.Where(IsRamani).ShouldNotBeEmpty();
  }

  public static async Task WebInfrastructure_Should_CopyRamaniDllForDesignTimeNotPublish()
  {
    string projectPath = Path.Combine(FeatureFilenameGrammarGenerator_.Repo_Given_.RepoRoot(), WebInfrastructureProject);
    CommandOutput commandOutput = await DotNet.Builder()
      .WithArguments("msbuild", projectPath, "-nologo", "-nodeReuse:false", "-restore", "-getItem:RamaniDesignTimeAssembly")
      .WithNoValidation()
      .CaptureAsync();
    commandOutput.ExitCode.ShouldBe(0, commandOutput.Combined);

    JsonElement items = JsonElement.Parse(commandOutput.Stdout).GetProperty("Items").GetProperty("RamaniDesignTimeAssembly");
    JsonElement[] ramaniDesignTimeAssemblies = [.. items.EnumerateArray()];
    ramaniDesignTimeAssemblies.Length.ShouldBe(1);
    Path.GetFileName(ramaniDesignTimeAssemblies[0].GetProperty("Identity").GetString().ShouldNotBeNull())
      .ShouldBe("TimeWarp.Ramani.Classes.dll");
    ramaniDesignTimeAssemblies[0].GetProperty("CopyToOutputDirectory").GetString().ShouldBe("PreserveNewest");
    ramaniDesignTimeAssemblies[0].GetProperty("CopyToPublishDirectory").GetString().ShouldBe("Never");
    ramaniDesignTimeAssemblies[0].GetProperty("TargetPath").GetString().ShouldBe("TimeWarp.Ramani.Classes.dll");
  }

  public static async Task WebServer_Should_PublishNoRamaniAssembly()
  {
    string projectPath = Path.Combine(FeatureFilenameGrammarGenerator_.Repo_Given_.RepoRoot(), WebServerProject);
    CommandOutput commandOutput = await DotNet.Builder()
      .WithArguments("msbuild", projectPath, "-nologo", "-nodeReuse:false", "-restore",
        $"-p:Configuration={TestConfiguration()}", "-t:ComputeResolvedFilesToPublishList",
        "-getItem:ResolvedFileToPublish")
      .WithNoValidation()
      .CaptureAsync();
    commandOutput.ExitCode.ShouldBe(0, commandOutput.Combined);

    string[] publishFileNames = [.. JsonElement.Parse(commandOutput.Stdout).GetProperty("Items").GetProperty("ResolvedFileToPublish")
      .EnumerateArray()
      .Select(item => Path.GetFileName(item.GetProperty("Identity").GetString().ShouldNotBeNull()))];
    publishFileNames.ShouldNotBeEmpty();
    publishFileNames.Where(IsRamani).ShouldBeEmpty();
  }

  private sealed record ProjectAssets(string[] RuntimeCopyLocalFileNames, string[] LibraryNames);

  private static bool IsRamani(string name) => name.StartsWith("TimeWarp.Ramani", StringComparison.OrdinalIgnoreCase);

  private static string TestConfiguration() =>
    typeof(RuntimeCopyLocal_Given_RamaniCompileOnly).Assembly
      .GetCustomAttribute<AssemblyConfigurationAttribute>()
      .ShouldNotBeNull()
      .Configuration;

  private static async Task<ProjectAssets> ProjectAssetsAsync(string relativeProjectPath)
  {
    string projectPath = Path.Combine(FeatureFilenameGrammarGenerator_.Repo_Given_.RepoRoot(), relativeProjectPath);
    CommandOutput commandOutput = await DotNet.Builder()
      .WithArguments("msbuild", projectPath, "-nologo", "-nodeReuse:false", "-restore", "-t:ResolvePackageAssets",
        "-getItem:RuntimeCopyLocalItems", "-getProperty:ProjectAssetsFile")
      .WithNoValidation()
      .CaptureAsync();
    commandOutput.ExitCode.ShouldBe(0, commandOutput.Combined);

    JsonElement output = JsonElement.Parse(commandOutput.Stdout);
    JsonElement items = output.GetProperty("Items");
    string[] runtimeCopyLocalFileNames = items.TryGetProperty("RuntimeCopyLocalItems", out JsonElement runtimeCopyLocalItems)
      ? runtimeCopyLocalItems.EnumerateArray().Select(item => Path.GetFileName(item.GetProperty("Identity").GetString().ShouldNotBeNull())).ToArray()
      : [];

    string assetsPath = output.GetProperty("Properties").GetProperty("ProjectAssetsFile").GetString().ShouldNotBeNull();
    JsonElement assets = JsonElement.Parse(await File.ReadAllTextAsync(assetsPath));
    string[] libraryNames = assets.GetProperty("libraries").EnumerateObject()
      .Select(libraryJsonProperty => libraryJsonProperty.Name.Split('/')[0])
      .ToArray();

    return new ProjectAssets(runtimeCopyLocalFileNames, libraryNames);
  }
}
