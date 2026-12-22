#region Purpose
// Reads suppression directives for the analyzer exception review.
#endregion

#region Design
// Partial of the review type so each file stays under the line cap.
// XML comments and block comments are blanked before a directive is recognized.
// An editorconfig hash comment is not a directive. A policy file is props, targets, csproj, or editorconfig.
#endregion

namespace DevCli.Services;

internal static partial class AnalyzerExceptionInventory
{
  private static void AddDirectives(TextFile textFile, HashSet<(string Path, string Id)> directives)
  {
    string visible = Visible(textFile.RelativePath, textFile.Text);
    foreach (Match match in PropertyListPattern().Matches(visible))
    {
      AddIdList(textFile.RelativePath, match.Groups[2].Value, directives);
    }

    string[] lines = visible.Split('\n');
    foreach (string rawLine in lines)
    {
      string line = rawLine.TrimEnd('\r');
      Match filePropertyMatch = FilePropertyPattern().Match(line);
      if (filePropertyMatch.Success)
      {
        AddIdList(textFile.RelativePath, filePropertyMatch.Groups[2].Value, directives);
      }

      AddPragma(textFile.RelativePath, line, directives);
      foreach (Match severityMatch in SeverityPattern().Matches(line))
      {
        AddId(textFile.RelativePath, severityMatch.Groups[1].Value, directives);
      }

      if (BulkSeverityPattern().IsMatch(line))
      {
        directives.Add((textFile.RelativePath, "*"));
      }
    }

    AddSuppressMessages(textFile.RelativePath, visible, directives);
  }

  private static void AddPragma(string relativePath, string line, HashSet<(string Path, string Id)> directives)
  {
    int pragma = line.IndexOf("#pragma", StringComparison.Ordinal);
    if (pragma < 0)
    {
      return;
    }

    int comment = line.IndexOf("//", StringComparison.Ordinal);
    int openComment = line.IndexOf("<!--", StringComparison.Ordinal);
    if ((comment >= 0 && comment < pragma) || (openComment >= 0 && openComment < pragma && line.IndexOf("-->", openComment, StringComparison.Ordinal) < 0))
    {
      return;
    }

    Match match = PragmaPattern().Match(line, pragma);
    if (!match.Success)
    {
      return;
    }

    if (!match.Groups[1].Success)
    {
      directives.Add((relativePath, "*"));
      return;
    }

    foreach (string token in match.Groups[1].Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
    {
      AddId(relativePath, token, directives);
    }
  }

  private static void AddSuppressMessages(string relativePath, string text, HashSet<(string Path, string Id)> directives)
  {
    int index = 0;
    while (index < text.Length)
    {
      int start = text.IndexOf('[', index, StringComparison.Ordinal);
      if (start < 0)
      {
        return;
      }

      if (!IsSuppressAttribute(text, start))
      {
        index = start + 1;
        continue;
      }

      int end = FindAttributeEnd(text, start);
      if (end < 0)
      {
        return;
      }

      string? id = SecondQuotedDiagnostic(text, start, end);
      if (id is not null)
      {
        directives.Add((relativePath, id));
      }

      index = end + 1;
    }
  }

  private static bool IsSuppressAttribute(string text, int bracket)
  {
    int index = SkipWhite(text, bracket + 1);
    const string prefix = "System.Diagnostics.CodeAnalysis.";
    if (StartsWith(text, index, prefix))
    {
      index += prefix.Length;
    }

    if (StartsWith(text, index, "UnconditionalSuppressMessage"))
    {
      index += "UnconditionalSuppressMessage".Length;
    }
    else if (StartsWith(text, index, "SuppressMessage"))
    {
      index += "SuppressMessage".Length;
    }
    else
    {
      return false;
    }

    return index >= text.Length || !(char.IsAsciiLetterOrDigit(text[index]) || text[index] == '_');
  }

  private static int FindAttributeEnd(string text, int openBracket)
  {
    int depth = 0;
    bool inString = false;
    for (int index = openBracket; index < text.Length; index++)
    {
      char character = text[index];
      if (inString)
      {
        if (character == '\\')
        {
          index++;
          continue;
        }

        if (character == '"')
        {
          inString = false;
        }

        continue;
      }

      if (character == '"')
      {
        inString = true;
        continue;
      }

      if (character == '[')
      {
        depth++;
      }
      else if (character == ']')
      {
        depth--;
        if (depth == 0)
        {
          return index;
        }
      }
    }

    return -1;
  }

  private static string? SecondQuotedDiagnostic(string text, int start, int end)
  {
    int found = 0;
    for (int index = start; index < end; index++)
    {
      if (text[index] != '"')
      {
        continue;
      }

      int close = index + 1;
      StringBuilder quotedStringBuilder = new();
      while (close < end)
      {
        if (text[close] == '\\' && close + 1 < end)
        {
          quotedStringBuilder.Append(text[close + 1]);
          close += 2;
          continue;
        }

        if (text[close] == '"')
        {
          break;
        }

        quotedStringBuilder.Append(text[close]);
        close++;
      }

      found++;
      if (found == 2)
      {
        string raw = quotedStringBuilder.ToString();
        int colon = raw.IndexOf(':', StringComparison.Ordinal);
        string id = (colon >= 0 ? raw[..colon] : raw).Trim();
        return IsDiagnosticId(id) ? NormalizeId(id) : null;
      }

      index = close;
    }

    return null;
  }

  private static bool OwnerMatches(string owner, string relativePath, Dictionary<string, Regex> ownerRegexes)
  {
    if (!ownerRegexes.TryGetValue(owner, out Regex? ownerRegex))
    {
      ownerRegex = new Regex("^" + GlobToRegex(owner) + "$", RegexOptions.CultureInvariant | RegexOptions.Compiled);
      ownerRegexes[owner] = ownerRegex;
    }

    return ownerRegex.IsMatch(relativePath);
  }

  private static string GlobToRegex(string glob)
  {
    StringBuilder globStringBuilder = new();
    for (int index = 0; index < glob.Length; index++)
    {
      if (glob[index] == '*')
      {
        bool rest = index + 1 < glob.Length && glob[index + 1] == '*';
        globStringBuilder.Append(rest ? ".*" : "[^/]*");
        if (rest)
        {
          index++;
        }

        continue;
      }

      globStringBuilder.Append(Regex.Escape(glob[index].ToString()));
    }

    return globStringBuilder.ToString();
  }

  private static void AddIdList(string relativePath, string list, HashSet<(string Path, string Id)> directives)
  {
    int comment = list.IndexOf("//", StringComparison.Ordinal);
    string tokens = comment >= 0 ? list[..comment] : list;
    foreach (string token in tokens.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
    {
      AddId(relativePath, token, directives);
    }
  }

  private static void AddId(string relativePath, string token, HashSet<(string Path, string Id)> directives)
  {
    string trimmed = token.Trim();
    if (!IsDiagnosticId(trimmed))
    {
      return;
    }

    directives.Add((relativePath, NormalizeId(trimmed)));
  }

  private static bool IsDiagnosticId(string id) => id == "*" || DiagnosticIdPattern().IsMatch(id);

  private static string NormalizeId(string id) => id == "*" ? "*" : id.ToUpperInvariant();

  private static string Visible(string relativePath, string text)
  {
    string visible = BlankDelimited(text, "<!--", "-->");
    visible = BlankDelimited(visible, "/*", "*/");
    return relativePath.EndsWith(".editorconfig", StringComparison.Ordinal) ? StripHashComments(visible) : visible;
  }

  private static string BlankDelimited(string text, string open, string close)
  {
    StringBuilder textStringBuilder = new(text);
    int start = 0;
    while ((start = text.IndexOf(open, start, StringComparison.Ordinal)) >= 0)
    {
      int end = text.IndexOf(close, start + open.Length, StringComparison.Ordinal);
      int stop = end < 0 ? text.Length : end + close.Length;
      for (int position = start; position < stop && position < textStringBuilder.Length; position++)
      {
        if (textStringBuilder[position] is not ('\n' or '\r'))
        {
          textStringBuilder[position] = ' ';
        }
      }

      if (end < 0)
      {
        break;
      }

      start = stop;
    }

    return textStringBuilder.ToString();
  }

  private static string StripHashComments(string text)
  {
    StringBuilder lineStringBuilder = new(text.Length);
    foreach (string rawLine in text.Split('\n'))
    {
      string line = rawLine.TrimEnd('\r');
      int hash = line.IndexOf('#', StringComparison.Ordinal);
      lineStringBuilder.Append(hash >= 0 ? line[..hash] : line);
      lineStringBuilder.Append('\n');
    }

    return lineStringBuilder.ToString();
  }

  private static bool HasSkippedSegment(string path)
  {
    foreach (string segment in path.Split('/'))
    {
      if (SkippedSegments.Contains(segment))
      {
        return true;
      }
    }

    return false;
  }

  private static bool IsExcludedTree(string path) =>
    path.StartsWith("source/foundation/", StringComparison.Ordinal)
    || path.StartsWith("source/analyzers/", StringComparison.Ordinal)
    || path.StartsWith("source/libraries/timewarp-identity/", StringComparison.Ordinal)
    || path.StartsWith("source/libraries/timewarp-402/", StringComparison.Ordinal)
    || path.StartsWith("source/libraries/timewarp-modules/", StringComparison.Ordinal)
    || path.StartsWith("tests/foundation/", StringComparison.Ordinal)
    || path.StartsWith("tests/libraries/", StringComparison.Ordinal)
    || path.StartsWith("tests/analyzers/", StringComparison.Ordinal)
    || path.StartsWith("tests/tools/", StringComparison.Ordinal)
    || path.StartsWith("tests/architecture/", StringComparison.Ordinal)
    || path.StartsWith("tools/agent-identity-cli/", StringComparison.Ordinal)
    || path is "source/foundation" or "source/analyzers" or "source/libraries/timewarp-identity"
      or "source/libraries/timewarp-402" or "source/libraries/timewarp-modules"
      or "tests/foundation" or "tests/libraries" or "tests/analyzers" or "tests/tools"
      or "tests/architecture" or "tools/agent-identity-cli";

  private static bool HasScannedExtension(string path) =>
    path.EndsWith(".cs", StringComparison.Ordinal)
    || path.EndsWith(".razor", StringComparison.Ordinal)
    || path.EndsWith(".props", StringComparison.Ordinal)
    || path.EndsWith(".targets", StringComparison.Ordinal)
    || path.EndsWith(".csproj", StringComparison.Ordinal)
    || path.EndsWith(".editorconfig", StringComparison.Ordinal);

  private static string Relative(string repoRoot, string absolute) =>
    Path.GetRelativePath(repoRoot, absolute).Replace('\\', '/');

  private static int SkipWhite(string text, int index)
  {
    while (index < text.Length && char.IsWhiteSpace(text[index]))
    {
      index++;
    }

    return index;
  }

  private static bool StartsWith(string text, int index, string value) =>
    index + value.Length <= text.Length && string.CompareOrdinal(text, index, value, 0, value.Length) == 0;

  private static bool IsPolicyFile(string path) =>
    path.EndsWith(".props", StringComparison.Ordinal)
    || path.EndsWith(".targets", StringComparison.Ordinal)
    || path.EndsWith(".csproj", StringComparison.Ordinal)
    || path.EndsWith(".editorconfig", StringComparison.Ordinal);

  [GeneratedRegex("^[A-Za-z]*[0-9]+$", RegexOptions.CultureInvariant | RegexOptions.Compiled)]
  private static partial Regex DiagnosticIdPattern();

  [GeneratedRegex("^[0-9]+(-[0-9]+)?$", RegexOptions.CultureInvariant | RegexOptions.Compiled)]
  private static partial Regex TaskIdPattern();

  [GeneratedRegex("^([0-9]+-[0-9]+|[0-9]+)-", RegexOptions.CultureInvariant | RegexOptions.Compiled)]
  private static partial Regex TaskFolderPattern();

  [GeneratedRegex("<(NoWarn|WarningsNotAsErrors)\\b[^>]*>([^<]*)</\\1>", RegexOptions.CultureInvariant | RegexOptions.Compiled)]
  private static partial Regex PropertyListPattern();

  [GeneratedRegex("^[ \\t]*#:property[ \\t]+(NoWarn|WarningsNotAsErrors)[ \\t]*=[ \\t]*(.*)$", RegexOptions.CultureInvariant | RegexOptions.Compiled)]
  private static partial Regex FilePropertyPattern();

  [GeneratedRegex("#pragma[ \\t]+warning[ \\t]+disable(?:[ \\t]+([A-Za-z]*[0-9]+(?:[ \\t]*,[ \\t]*[A-Za-z]*[0-9]+)*))?", RegexOptions.CultureInvariant | RegexOptions.Compiled)]
  private static partial Regex PragmaPattern();

  [GeneratedRegex("dotnet_diagnostic\\.([A-Za-z0-9]+)\\.severity[ \\t]*=[ \\t]*none\\b", RegexOptions.CultureInvariant | RegexOptions.Compiled)]
  private static partial Regex SeverityPattern();

  [GeneratedRegex("dotnet_analyzer_diagnostic\\.severity[ \\t]*=[ \\t]*none\\b", RegexOptions.CultureInvariant | RegexOptions.Compiled)]
  private static partial Regex BulkSeverityPattern();
}
