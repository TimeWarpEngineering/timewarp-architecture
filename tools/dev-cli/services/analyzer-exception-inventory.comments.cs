#region Purpose
// Blanks comments before the analyzer exception review reads a suppression directive.
#endregion

#region Design
// Comment syntax follows the file type. Block comments apply to C# and Razor, XML comments apply
// to XML and Razor, and hash comments apply to editorconfig.
// A block comment does not open inside a C# string, so a glob written as a string stays text.
// An unclosed comment blanks through the end of the file. Newlines stay, so a later line is still a line.
#endregion

namespace DevCli.Services;

internal static partial class AnalyzerExceptionInventory
{
  private static string Visible(string relativePath, string text)
  {
    bool razor = relativePath.EndsWith(".razor", StringComparison.Ordinal);
    bool csharp = razor || relativePath.EndsWith(".cs", StringComparison.Ordinal);
    bool xml = razor
      || relativePath.EndsWith(".csproj", StringComparison.Ordinal)
      || relativePath.EndsWith(".props", StringComparison.Ordinal)
      || relativePath.EndsWith(".targets", StringComparison.Ordinal);

    string visible = text;
    if (xml)
    {
      visible = BlankDelimited(visible, "<!--", "-->");
    }

    if (csharp)
    {
      visible = BlankCSharpComments(visible);
    }

    if (relativePath.EndsWith(".editorconfig", StringComparison.Ordinal))
    {
      visible = StripHashComments(visible);
    }

    return visible;
  }

  private static string BlankCSharpComments(string text)
  {
    StringBuilder textStringBuilder = new(text);
    int index = 0;
    while (index < text.Length)
    {
      if (TrySkipString(text, ref index) || TrySkipCharLiteral(text, ref index))
      {
        continue;
      }

      if (index + 1 < text.Length && text[index] == '/' && text[index + 1] == '/')
      {
        int stop = index;
        while (stop < text.Length && text[stop] is not ('\n' or '\r'))
        {
          stop++;
        }

        BlankRange(textStringBuilder, index, stop);
        index = stop;
        continue;
      }

      if (index + 1 < text.Length && text[index] == '/' && text[index + 1] == '*')
      {
        int close = text.IndexOf("*/", index + 2, StringComparison.Ordinal);
        int stop = close < 0 ? text.Length : close + 2;
        BlankRange(textStringBuilder, index, stop);
        index = stop;
        continue;
      }

      index++;
    }

    return textStringBuilder.ToString();
  }

  private static bool TrySkipString(string text, ref int index)
  {
    if (text[index] is not ('$' or '@' or '"'))
    {
      return false;
    }

    int cursor = index;
    bool sawDollar = false;
    bool verbatim = false;
    if (text[cursor] == '$')
    {
      sawDollar = true;
      while (cursor < text.Length && text[cursor] == '$')
      {
        cursor++;
      }
    }

    if (cursor < text.Length && text[cursor] == '@')
    {
      verbatim = true;
      cursor++;
      if (!sawDollar)
      {
        while (cursor < text.Length && text[cursor] == '$')
        {
          cursor++;
        }
      }
    }

    if (cursor >= text.Length || text[cursor] != '"')
    {
      return false;
    }

    int quotes = 0;
    while (cursor + quotes < text.Length && text[cursor + quotes] == '"')
    {
      quotes++;
    }

    if (quotes >= 3)
    {
      index = SkipRawString(text, cursor + quotes, quotes);
      return true;
    }

    index = verbatim ? SkipVerbatimString(text, cursor + 1) : SkipRegularString(text, cursor + 1);
    return true;
  }

  private static bool TrySkipCharLiteral(string text, ref int index)
  {
    if (text[index] != '\'')
    {
      return false;
    }

    int cursor = index + 1;
    if (cursor < text.Length && text[cursor] == '\\')
    {
      cursor += 2;
    }
    else
    {
      cursor++;
    }

    if (cursor < text.Length && text[cursor] == '\'')
    {
      cursor++;
    }

    index = cursor;
    return true;
  }

  private static int SkipRegularString(string text, int index)
  {
    while (index < text.Length)
    {
      if (text[index] == '\\')
      {
        index += 2;
        continue;
      }

      if (text[index] == '"')
      {
        return index + 1;
      }

      index++;
    }

    return text.Length;
  }

  private static int SkipVerbatimString(string text, int index)
  {
    while (index < text.Length)
    {
      if (text[index] == '"')
      {
        if (index + 1 < text.Length && text[index + 1] == '"')
        {
          index += 2;
          continue;
        }

        return index + 1;
      }

      index++;
    }

    return text.Length;
  }

  private static int SkipRawString(string text, int index, int quoteCount)
  {
    string closer = new('"', quoteCount);
    int close = text.IndexOf(closer, index, StringComparison.Ordinal);
    return close < 0 ? text.Length : close + quoteCount;
  }

  private static void BlankRange(StringBuilder textStringBuilder, int start, int stop)
  {
    for (int position = start; position < stop && position < textStringBuilder.Length; position++)
    {
      if (textStringBuilder[position] is not ('\n' or '\r'))
      {
        textStringBuilder[position] = ' ';
      }
    }
  }

  private static string BlankDelimited(string text, string open, string close)
  {
    StringBuilder textStringBuilder = new(text);
    int start = 0;
    while ((start = text.IndexOf(open, start, StringComparison.Ordinal)) >= 0)
    {
      int end = text.IndexOf(close, start + open.Length, StringComparison.Ordinal);
      int stop = end < 0 ? text.Length : end + close.Length;
      BlankRange(textStringBuilder, start, stop);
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
}
