#region Purpose
// Template smoke: the generated solution file is the app's kebab name plus .slnx.
#endregion
#region Design
// appSolutionFile in .template.config/template.json derives that name from appNameKebab and renames
// timewarp-architecture.slnx, rewriting the same literal in shipped files. This repository keeps
// the original name because the symbol runs only at generation. Problems fails when the renamed
// file is missing, when the template name is still on disk or in a shipped text file, or when
// build-command.cs or test-command.cs does not name the new file (dev build and dev test open it).
// An app whose kebab name is the template's own name is unchanged, and that case is not a failure.
// The scan skips build output and binaries; symbol replacement runs on the text the template ships.
#endregion

namespace DevCli.Services;

internal static class TemplateSmokeSolutionFile
{
  public const string TemplateSolutionFile = "timewarp-architecture.slnx";

  private static readonly string[] DevCliReferences =
  [
    "tools/dev-cli/endpoints/build-command.cs",
    "tools/dev-cli/endpoints/test-command.cs",
  ];

  private static readonly HashSet<string> TextExtensions = new(StringComparer.OrdinalIgnoreCase)
  {
    ".cs", ".csproj", ".props", ".targets", ".slnx", ".sln", ".json", ".jsonc",
    ".razor", ".cshtml", ".proto", ".yml", ".yaml", ".md", ".css", ".ts", ".js",
    ".html", ".xml", ".txt", ".svg", ".editorconfig", ".gitignore", ".gitattributes", ".envrc",
  };

  private static readonly HashSet<string> SkippedDirectories = new(StringComparer.OrdinalIgnoreCase)
  {
    "bin", "obj", ".git", "node_modules", "artifacts",
  };

  public static string FileName(string kebabName) => kebabName + ".slnx";

  public static IReadOnlyList<string> Problems(string outputDir, string expectedKebabName)
  {
    string expected = FileName(expectedKebabName);
    bool renamed = !string.Equals(expected, TemplateSolutionFile, StringComparison.Ordinal);
    List<string> problems = [];

    if (!File.Exists(Path.Combine(outputDir, expected)))
      problems.Add($"generated app is missing {expected}");

    if (renamed && File.Exists(Path.Combine(outputDir, TemplateSolutionFile)))
      problems.Add($"generated app still has {TemplateSolutionFile}");

    foreach (string relative in DevCliReferences)
    {
      string path = Path.Combine(outputDir, relative.Replace('/', Path.DirectorySeparatorChar));
      if (!File.Exists(path))
      {
        problems.Add($"generated app is missing {relative}");
        continue;
      }

      string text = File.ReadAllText(path);
      if (!text.Contains(expected, StringComparison.Ordinal))
        problems.Add($"{relative} does not name {expected}, so dev build and dev test cannot find the solution");

      if (renamed && text.Contains(TemplateSolutionFile, StringComparison.Ordinal))
        problems.Add($"{relative} still names {TemplateSolutionFile}");
    }

    if (!renamed)
      return problems;

    foreach (string file in Directory.EnumerateFiles(outputDir, "*", SearchOption.AllDirectories))
    {
      if (Skip(outputDir, file))
        continue;

      string text = File.ReadAllText(file);
      if (!text.Contains(TemplateSolutionFile, StringComparison.Ordinal))
        continue;

      string relative = Path.GetRelativePath(outputDir, file).Replace(Path.DirectorySeparatorChar, '/');
      if (DevCliReferences.Contains(relative, StringComparer.Ordinal))
        continue;

      problems.Add($"{relative} still names {TemplateSolutionFile}");
    }

    return problems;
  }

  private static bool Skip(string outputDir, string file)
  {
    string relative = Path.GetRelativePath(outputDir, file);
    foreach (string segment in relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
    {
      if (SkippedDirectories.Contains(segment))
        return true;
    }

    return !TextExtensions.Contains(Path.GetExtension(file));
  }
}
