#region Purpose
// Lists the .cs and .razor files generation keeps, for the name-guard shipping scan.
#endregion

#region Design
// .template.config/template.json sources name no narrower root, so the content root is this
// repository. Modifiers whose condition is (true) list the paths generation always removes.
// A flag-conditioned exclude stays in the scan, because that file ships when the flag is on.
// A glob's ** crosses segments and a single * stays inside one segment, which is how those
// excludes are written. bin, obj, and .git are skipped while walking so the scan does not
// read build output.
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

  internal static List<string> ShippingSources(string root, IReadOnlyList<string> excludes)
  {
    Regex[] patterns =
    [
      .. excludes.Select(exclude => new Regex(
        "^" + GlobBody(exclude) + "$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled)),
    ];
    List<string> files = [];
    Collect(root, root, excludes, patterns, files);
    return files;
  }

  private static void Collect(
    string root,
    string directory,
    IReadOnlyList<string> excludes,
    Regex[] patterns,
    List<string> files)
  {
    foreach (string subdirectory in Directory.EnumerateDirectories(directory))
    {
      string name = Path.GetFileName(subdirectory);
      if (name is "bin" or "obj" or ".git")
      {
        continue;
      }

      if (PruneDirectory(Path.GetRelativePath(root, subdirectory), excludes))
      {
        continue;
      }

      Collect(root, subdirectory, excludes, patterns, files);
    }

    foreach (string file in Directory.EnumerateFiles(directory))
    {
      if (!IsSourceFile(file))
      {
        continue;
      }

      string relative = Path.GetRelativePath(root, file).Replace('\\', '/');
      if (patterns.Any(pattern => pattern.IsMatch(relative)))
      {
        continue;
      }

      files.Add(file);
    }
  }

  private static bool IsSourceFile(string file)
  {
    if (!file.EndsWith(".cs", StringComparison.Ordinal) && !file.EndsWith(".razor", StringComparison.Ordinal))
    {
      return false;
    }

    foreach (string part in file.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
    {
      if (part is "bin" or "obj")
      {
        return false;
      }
    }

    return true;
  }

  private static bool PruneDirectory(string relativeDirectory, IReadOnlyList<string> excludes)
  {
    string directory = relativeDirectory.Replace('\\', '/').TrimEnd('/');
    foreach (string exclude in excludes)
    {
      if (!exclude.EndsWith("/**", StringComparison.Ordinal))
      {
        continue;
      }

      string stem = exclude[..^3];
      if (stem.Contains('*', StringComparison.Ordinal) || stem.Contains('?', StringComparison.Ordinal))
      {
        continue;
      }

      if (directory.Equals(stem, StringComparison.Ordinal) || directory.StartsWith(stem + "/", StringComparison.Ordinal))
      {
        return true;
      }
    }

    return false;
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
