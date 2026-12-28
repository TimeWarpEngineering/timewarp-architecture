#region Purpose
// Verify the package inputs against the pull request smoke classifier and master push filter.
#endregion

#region Design
// Require a literal or directory glob for each shipped path, independent of skill filename globs.
#endregion

namespace WorkflowPathClasses_;

internal class TemplatePackagePaths_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<TemplatePackagePaths_Given_>();

  public static async Task TemplatePackageItems_Should_TriggerPullRequestSmokeAndMasterPush()
  {
    string root = Classify_Given_.RepoRoot();
    (string Relative, string FullPath)[] files = await DevCliTests.TemplatePackageFiles.ReadAsync(root);
    string[] paths = [.. files.Select(file => file.Relative)];
    const string manifest = ".config/dotnet-tools.json";
    paths.ShouldContain(manifest);
    JsonElement app = JsonElement.Parse(File.ReadAllText(files.Single(file => file.Relative == manifest).FullPath));
    JsonElement repo = JsonElement.Parse(File.ReadAllText(Path.Combine(root, manifest)));
    app.GetProperty("isRoot").GetBoolean().ShouldBeTrue();
    JsonElement tools = app.GetProperty("tools");
    tools.EnumerateObject().Select(jsonProperty => jsonProperty.Name).ShouldBe(["dotnet-ef"]);
    JsonElement.DeepEquals(tools.GetProperty("dotnet-ef"), repo.GetProperty("tools").GetProperty("dotnet-ef")).ShouldBeTrue();
    paths.ShouldContain(".editorconfig");
    paths.ShouldContain("Directory.Packages.props");

    string[] push = [.. File.ReadLines(Path.Combine(root, ".github/workflows/workflow.yml"))
      .SkipWhile(line => line.TrimEnd() != "  push:")
      .Skip(1)
      .TakeWhile(line => line.StartsWith("    ", StringComparison.Ordinal))
      .SkipWhile(line => line.TrimEnd() != "    paths:")
      .Skip(1)
      .TakeWhile(line => line.StartsWith("      - ", StringComparison.Ordinal))
      .Select(line => line[8..].Trim().Trim('\'', '"'))];
    push.Where(pattern => pattern.StartsWith('!', StringComparison.Ordinal)).ShouldBe([KanbanExclusion]);
    push[^1].ShouldBe(KanbanExclusion);

    foreach (string path in paths)
    {
      if (path.StartsWith(KanbanPrefix, StringComparison.Ordinal)) continue;
      push.Any(pattern => pattern.EndsWith("/**", StringComparison.Ordinal)
        ? path.StartsWith(pattern[..^2], StringComparison.Ordinal)
        : path == pattern).ShouldBeTrue($"Missing from on.push.paths: {path}");
      if (!path.StartsWith("skills/", StringComparison.Ordinal))
      {
        WorkflowPathClasses.IsTemplatePath(path).ShouldBeTrue($"Missing from template smoke: {path}");
      }
    }
  }
}
