#region Purpose
// Deterministic fuzzy filter for the Ctrl-K palette: ranks rows by how the query matches name + description.
#endregion

#region Design
// No Jev / LLM ranking (task 238 deferred it): plain ordinal-ignore-case matching so the same
// query always yields the same list. Tiers, best first: name prefix, name word-start, name
// substring, description prefix / word-start / substring, then name subsequence ("stg" →
// Settings) as the loose fuzzy tail. A row takes its best tier; rows matching nothing drop out.
// Ties break on shorter name, then name, then kind — total order, so tests can pin it.
// An empty query keeps every row (pages first, then commands, each by name) so the palette
// opens as a browsable list. The ranker never picks a row to run: Enter runs the highlighted
// row, and a query with no match leaves nothing highlighted.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public static class CommandPaletteRanker
{
  private const StringComparison StringComparison = StringComparison.OrdinalIgnoreCase;

  public static IReadOnlyList<CommandPaletteRow> Rank(IEnumerable<CommandPaletteRow> rows, string? query)
  {
    string trimmed = query?.Trim() ?? "";
    if (trimmed.Length == 0)
    {
      return
      [
        .. rows
          .OrderBy(static commandPaletteRow => commandPaletteRow.CommandPaletteRowKind)
          .ThenBy(static commandPaletteRow => commandPaletteRow.Name, StringComparer.OrdinalIgnoreCase)
          .ThenBy(static commandPaletteRow => commandPaletteRow.Name, StringComparer.Ordinal)
      ];
    }

    return
    [
      .. rows
        .Select(commandPaletteRow => (Row: commandPaletteRow, Score: Score(commandPaletteRow, trimmed)))
        .Where(static scored => scored.Score > 0)
        .OrderByDescending(static scored => scored.Score)
        .ThenBy(static scored => scored.Row.Name.Length)
        .ThenBy(static scored => scored.Row.Name, StringComparer.OrdinalIgnoreCase)
        .ThenBy(static scored => scored.Row.CommandPaletteRowKind)
        .Select(static scored => scored.Row)
    ];
  }

  public static int Score(CommandPaletteRow commandPaletteRow, string query)
  {
    int name = TextTier(commandPaletteRow.Name, query);
    if (name > 0)
    {
      return name + 3;
    }

    int description = TextTier(commandPaletteRow.Description, query);
    if (description > 0)
    {
      return description;
    }

    return IsSubsequence(commandPaletteRow.Name, query) ? 1 : 0;
  }

  private static int TextTier(string text, string query)
  {
    if (text.StartsWith(query, StringComparison))
    {
      return 4;
    }

    int index = text.IndexOf(query, StringComparison);
    if (index < 0)
    {
      return 0;
    }

    while (index >= 0)
    {
      if (IsWordStart(text, index))
      {
        return 3;
      }

      index = text.IndexOf(query, index + 1, StringComparison);
    }

    return 2;
  }

  private static bool IsWordStart(string text, int index)
  {
    if (index == 0)
    {
      return true;
    }

    char previous = text[index - 1];
    char current = text[index];
    return !char.IsLetterOrDigit(previous) || (char.IsLower(previous) && char.IsUpper(current));
  }

  private static bool IsSubsequence(string text, string query)
  {
    int position = 0;
    foreach (char character in query)
    {
      if (char.IsWhiteSpace(character))
      {
        continue;
      }

      position = text.IndexOf(character.ToString(), position, StringComparison);
      if (position < 0)
      {
        return false;
      }

      position++;
    }

    return true;
  }
}
