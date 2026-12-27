#region Purpose
// Lists the .cs and .razor files generation keeps, for the name-guard shipping scan.
#endregion

#region Design
// Start with package destinations so local build output and unpackaged tools stay out.
// Apply only (true) excludes from template.json. Flag-conditioned files ship in some variants.
// A glob's ** crosses segments and a single * stays inside one segment.
#endregion

namespace DesignSystemNameGuardGeneration_;

internal static class ShippingSourceScan
{
  internal static bool TryReadUnconditionalExcludes(string root, out string[] excludes, out string? error)
  {
    excludes = [];
    string path = Path.Combine(root, ".template.config", "template.json");
    try
    {
      using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(path));
      if (!jsonDocument.RootElement.TryGetProperty("sources", out JsonElement sources))
      {
        error = ".template.config/template.json has no sources.";
        return false;
      }

      List<string> list = [];
      foreach (JsonElement source in sources.EnumerateArray())
      {
        if (!source.TryGetProperty("modifiers", out JsonElement modifiers))
        {
          continue;
        }

        foreach (JsonElement modifier in modifiers.EnumerateArray())
        {
          if (!modifier.TryGetProperty("condition", out JsonElement condition))
          {
            continue;
          }

          if (condition.GetString() != "(true)")
          {
            continue;
          }

          if (!modifier.TryGetProperty("exclude", out JsonElement exclude))
          {
            continue;
          }

          foreach (JsonElement entry in exclude.EnumerateArray())
          {
            string? value = entry.GetString();
            if (!string.IsNullOrWhiteSpace(value))
            {
              list.Add(value.Replace('\\', '/'));
            }
          }
        }
      }

      if (list.Count == 0)
      {
        error = ".template.config/template.json has no unconditional excludes.";
        return false;
      }

      excludes = [.. list];
      error = null;
      return true;
    }
    catch (Exception exception) when (exception is IOException or JsonException or InvalidOperationException)
    {
      error = exception.Message;
      return false;
    }
  }

  internal static async Task<string[]> ShippingSourcesAsync(string root, IReadOnlyList<string> excludes)
  {
    Regex[] patterns =
    [
      .. excludes.Select(exclude => new Regex(
        "^" + GlobBody(exclude) + "$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled)),
    ];
    return [.. (await DevCliTests.TemplatePackageFiles.ReadAsync(root))
      .Where(file => file.Relative.EndsWith(".cs", StringComparison.Ordinal) ||
        file.Relative.EndsWith(".razor", StringComparison.Ordinal))
      .Where(file => !patterns.Any(regex => regex.IsMatch(file.Relative)))
      .Select(file => file.FullPath)];
  }

  private static string GlobBody(string pattern)
  {
    StringBuilder globStringBuilder = new();
    for (int index = 0; index < pattern.Length; index++)
    {
      char character = pattern[index];
      if (character == '*')
      {
        bool starStar = index + 1 < pattern.Length && pattern[index + 1] == '*';
        if (starStar)
        {
          bool slashAfter = index + 2 < pattern.Length && pattern[index + 2] == '/';
          if (slashAfter)
          {
            globStringBuilder.Append("(?:.*/)?");
            index += 2;
            continue;
          }

          globStringBuilder.Append(".*");
          index += 1;
          continue;
        }

        globStringBuilder.Append("[^/]*");
        continue;
      }

      if (character == '?')
      {
        globStringBuilder.Append("[^/]");
        continue;
      }

      globStringBuilder.Append(Regex.Escape(character.ToString()));
    }

    return globStringBuilder.ToString();
  }
}
