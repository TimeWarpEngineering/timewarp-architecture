#region Purpose
// Fails when tracked CSS under source/ reads a --twe-* custom property that no tracked stylesheet declares.
#endregion

#region Design
// Task 594: `.profile-avatar { gap: var(--twe-space-4); }` read a token tokens.css never declared,
// so gap computed to 0 and nothing reported it. dev build runs this scan before MSBuild.
// Files: `git ls-files -z -- source/*.css` (a git pathspec * also matches /), minus any path with
// an obj or bin segment. That covers tokens.css, every *.razor.css, and the other app sheets.
// Definitions: any `--twe-name:` declaration in those files, not only tokens.css, because a
// component sheet may own a local token (--twe-nav-rail, --twe-notify-gap).
// References: `var(--twe-name)` with no fallback. A reference with a fallback
// (`var(--twe-kpi-min, 160px)`) is a caller hook that inline style or script may set, so it passes.
// Comments are blanked first, keeping line breaks, so prose in a comment is neither a definition
// nor a reference. Other custom properties (Fluent's, --nav-bg-color) are out of scope.
// /brand.css is served at runtime from BrandOptions and only overrides role tokens tokens.css
// already declares, so it adds no names. A hit is path:line: undefined token --twe-name.
// Find is pure so dev-cli-tests pins it without git.
#endregion

namespace DevCli.Services;

internal static class CssTokenScan
{
  internal const string TokenPrefix = "--twe-";

  private const string VarOpen = "var(";

  internal readonly record struct CssFile(string RelativePath, string Text);

  internal readonly record struct Hit(string RelativePath, int Line, string Token);

  internal sealed record ScanOutcome(string? Error, IReadOnlyList<Hit> Hits);

  internal static async Task<bool> ReportAsync(
    string repoRoot,
    Action<string> info,
    Action<string> error,
    CancellationToken cancellationToken)
  {
    ScanOutcome scanOutcome = await ScanAsync(repoRoot, cancellationToken);
    if (scanOutcome.Error is not null)
    {
      error(scanOutcome.Error);
      Environment.ExitCode = 1;
      return false;
    }

    if (scanOutcome.Hits.Count == 0)
    {
      info("CSS token scan passed.");
      return true;
    }

    error("CSS reads --twe-* tokens that no stylesheet declares:");
    foreach (Hit hit in scanOutcome.Hits)
    {
      error($"{hit.RelativePath}:{hit.Line}: undefined token {hit.Token}");
    }

    Environment.ExitCode = 1;
    return false;
  }

  internal static async Task<ScanOutcome> ScanAsync(string repoRoot, CancellationToken cancellationToken)
  {
    CommandOutput commandOutput = await Shell.Builder("git")
      .WithArguments("ls-files", "-z", "--", "source/*.css")
      .WithWorkingDirectory(repoRoot)
      .WithNoValidation()
      .CaptureAsync(cancellationToken);

    if (commandOutput.ExitCode != 0)
    {
      string detail = string.IsNullOrWhiteSpace(commandOutput.Combined) ? "git ls-files failed." : commandOutput.Combined.Trim();
      return new ScanOutcome(detail, []);
    }

    List<CssFile> files = [];
    foreach (string relativePath in commandOutput.Stdout.Split('\0', StringSplitOptions.RemoveEmptyEntries))
    {
      if (IsBuildOutput(relativePath))
      {
        continue;
      }

      string path = Path.Combine(repoRoot, relativePath);
      if (!File.Exists(path))
      {
        continue;
      }

      files.Add(new CssFile(relativePath.Replace('\\', '/'), await File.ReadAllTextAsync(path, cancellationToken)));
    }

    return new ScanOutcome(null, Find(files));
  }

  internal static bool IsBuildOutput(string relativePath)
  {
    string[] segments = relativePath.Replace('\\', '/').Split('/');
    return segments.Any(static segment => segment is "obj" or "bin");
  }

  internal static List<Hit> Find(IReadOnlyList<CssFile> files)
  {
    List<string> blanked = [.. files.Select(static cssFile => BlankComments(cssFile.Text))];

    HashSet<string> declared = new(StringComparer.Ordinal);
    foreach (string text in blanked)
    {
      AddDeclarations(text, declared);
    }

    List<Hit> hits = [];
    for (int index = 0; index < files.Count; index++)
    {
      AddUndefinedReferences(files[index].RelativePath, blanked[index], declared, hits);
    }

    hits.Sort(static (leftHit, rightHit) =>
    {
      int path = string.CompareOrdinal(leftHit.RelativePath, rightHit.RelativePath);
      if (path != 0)
      {
        return path;
      }

      int lineCompare = leftHit.Line.CompareTo(rightHit.Line);
      return lineCompare != 0 ? lineCompare : string.CompareOrdinal(leftHit.Token, rightHit.Token);
    });

    return hits;
  }

  internal static string BlankComments(string text)
  {
    var stringBuilder = new StringBuilder(text);
    int start = 0;
    while ((start = text.IndexOf("/*", start, StringComparison.Ordinal)) >= 0)
    {
      int end = text.IndexOf("*/", start + 2, StringComparison.Ordinal);
      int stop = end < 0 ? text.Length : end + 2;
      for (int position = start; position < stop; position++)
      {
        if (stringBuilder[position] is not ('\n' or '\r'))
        {
          stringBuilder[position] = ' ';
        }
      }

      start = stop;
    }

    return stringBuilder.ToString();
  }

  private static void AddDeclarations(string text, HashSet<string> declared)
  {
    int start = 0;
    while ((start = text.IndexOf(TokenPrefix, start, StringComparison.Ordinal)) >= 0)
    {
      bool standsAlone = start == 0 || !IsNameChar(text[start - 1]);
      int end = NameEnd(text, start);
      if (standsAlone && NextNonSpace(text, end) == ':')
      {
        declared.Add(text[start..end]);
      }

      start = end;
    }
  }

  private static void AddUndefinedReferences(string relativePath, string text, HashSet<string> declared, List<Hit> hits)
  {
    int start = 0;
    while ((start = text.IndexOf(VarOpen, start, StringComparison.Ordinal)) >= 0)
    {
      start += VarOpen.Length;
      int nameStart = SkipSpace(text, start);
      if (string.CompareOrdinal(text, nameStart, TokenPrefix, 0, TokenPrefix.Length) != 0)
      {
        continue;
      }

      int nameEnd = NameEnd(text, nameStart);
      string token = text[nameStart..nameEnd];
      bool hasFallback = NextNonSpace(text, nameEnd) == ',';
      if (!hasFallback && !declared.Contains(token))
      {
        hits.Add(new Hit(relativePath, LineOf(text, nameStart), token));
      }

      start = nameEnd;
    }
  }

  private static bool IsNameChar(char character) => char.IsAsciiLetterOrDigit(character) || character is '-' or '_';

  private static int NameEnd(string text, int start)
  {
    int end = start;
    while (end < text.Length && IsNameChar(text[end]))
    {
      end++;
    }

    return end;
  }

  private static int SkipSpace(string text, int start)
  {
    int position = start;
    while (position < text.Length && char.IsWhiteSpace(text[position]))
    {
      position++;
    }

    return position;
  }

  private static char NextNonSpace(string text, int start)
  {
    int position = SkipSpace(text, start);
    return position < text.Length ? text[position] : '\0';
  }

  private static int LineOf(string text, int position)
  {
    int line = 1;
    for (int index = 0; index < position; index++)
    {
      if (text[index] == '\n')
      {
        line++;
      }
    }

    return line;
  }
}
