#region Purpose
// Read the template package inputs for the workflow and name-guard tests.
#endregion

#region Design
// _GetPackageFiles runs both stamp targets. PackagePath identifies the destination inside
// the template, while FullPath identifies the file to read even when packing renames it.
#endregion

namespace DevCliTests;

internal static class TemplatePackageFiles
{
  internal static async Task<(string Relative, string FullPath)[]> ReadAsync(string root)
  {
    string project = Path.Combine(root, "timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj");
    CommandOutput commandOutput = await DotNet.Builder()
      .WithArguments("msbuild", project, "-nologo", "-nodeReuse:false", "-t:_GetPackageFiles", "-getItem:_PackageFiles")
      .WithNoValidation()
      .CaptureAsync();
    commandOutput.ExitCode.ShouldBe(0, commandOutput.Combined);

    const string prefix = "content/templates/TimeWarp.Architecture/";
    JsonElement items = JsonElement.Parse(commandOutput.Stdout).GetProperty("Items").GetProperty("_PackageFiles");
    return [.. items.EnumerateArray()
      .Select(item => (
        Path: item.GetProperty("PackagePath").GetString().ShouldNotBeNull().Replace('\\', '/'),
        FullPath: item.GetProperty("FullPath").GetString().ShouldNotBeNull()))
      .Where(file => file.Path.StartsWith(prefix, StringComparison.Ordinal))
      .Select(file => (file.Path[prefix.Length..], file.FullPath))];
  }
}
