#region Purpose
// Pins task 585's compile-only Ramani reference: the web server's runtime copy-local set has no
// TimeWarp.Ramani assembly and its package graph has no Ramani package, so Ramani brings no
// TimeWarp.Builder either, while the domain tests (which run Definition()) still get both.
#endregion

#region Design
// The probe reads RuntimeCopyLocalItems from ResolvePackageAssets with `dotnet msbuild -restore
// -getItem`, which is the package-asset list publish copies, without a full publish. The domain
// tests are the positive control: they keep a normal reference, so the same probe must find the
// assemblies there, or the negative result on the server proves nothing. TimeWarp.Builder is not
// asserted absent from the server: TimeWarp.Terminal already depends on it. The graph check reads
// the restored assets file and finds no TimeWarp.Ramani library, so no Builder copy is Ramani's.
#endregion

namespace DomainModelRuntimeAssets_;

internal class RuntimeCopyLocal_Given_RamaniCompileOnly
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<RuntimeCopyLocal_Given_RamaniCompileOnly>();

  private const string WebServerProject = "source/container-apps/web/projects/web-server/web-server.csproj";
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

  public static async Task WebDomainTests_Should_CopyRamaniAndBuilderAssemblies()
  {
    ProjectAssets projectAssets = await ProjectAssetsAsync(WebDomainTestsProject);

    projectAssets.RuntimeCopyLocalFileNames.ShouldContain("TimeWarp.Ramani.Classes.dll");
    projectAssets.RuntimeCopyLocalFileNames.ShouldContain("TimeWarp.Builder.dll");
    projectAssets.LibraryNames.Where(IsRamani).ShouldNotBeEmpty();
  }

  private sealed record ProjectAssets(string[] RuntimeCopyLocalFileNames, string[] LibraryNames);

  private static bool IsRamani(string name) => name.StartsWith("TimeWarp.Ramani", StringComparison.OrdinalIgnoreCase);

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
      .Select(library => library.Name.Split('/')[0])
      .ToArray();

    return new ProjectAssets(runtimeCopyLocalFileNames, libraryNames);
  }
}
