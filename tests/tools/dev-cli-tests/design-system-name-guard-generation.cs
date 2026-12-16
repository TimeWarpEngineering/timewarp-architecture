#region Purpose
// Generates a tiny template and strips template-repository regions for the name-guard tests.
#endregion

#region Design
// The probe template copies the design-system contract files and forces the template-repository
// symbol false, which is what generation does. The stripper used by the shipping scan drops the
// same region so a composed client name outside it fails the test. Directive spellings are built
// from pieces so this file does not contain a live conditional token.
#endregion

namespace DesignSystemNameGuardGeneration_;

internal static class NameGuardGeneration
{
  internal const string ShortName = "name-guard-probe";

  internal const string TestsFileName = "design-system-page-contract-tests.cs";

  internal const string FixtureFileName = "design-system-page-contract-test-fixture.cs";

  internal const string ProjectFileName = "web-spa-integration-tests.csproj";

  private static readonly string HashIf = string.Concat("#", "if");
  private static readonly string HashElse = string.Concat("#", "else");
  private static readonly string HashEndIf = string.Concat("#", "endif");
  private static readonly string XmlIf = string.Concat("<!--", "#", "if");
  private static readonly string XmlElse = string.Concat("<!--", "#", "else");
  private static readonly string XmlEndIf = string.Concat("<!--", "#", "endif");

  internal static readonly string CSharpDirective = string.Concat(HashIf, " templateRepository");

  internal static readonly string XmlDirective = string.Concat(XmlIf, " (templateRepository)-->");

  internal static readonly string[] ShippingRoots = ["source", "tests/container-apps", "tests/common"];

  private static readonly string[] ContractRelativePaths =
  [
    "tests/container-apps/web/web-spa-integration-tests/features/design-system/" + TestsFileName,
    "tests/container-apps/web/web-spa-integration-tests/features/design-system/" + FixtureFileName,
    "tests/container-apps/web/web-spa-integration-tests/" + ProjectFileName,
  ];

  internal static string RepoRoot()
  {
    string? directory = AppContext.BaseDirectory;
    while (directory is not null && !File.Exists(Path.Combine(directory, "timewarp-architecture.slnx")))
    {
      directory = Path.GetDirectoryName(directory);
    }

    directory.ShouldNotBeNull();
    return directory;
  }

  internal static bool GuardedName(string root, out string rejectedName)
  {
    rejectedName = "";
    if (!ClientNameScan.TryReadNames(root, out IReadOnlyList<string> names, out _))
    {
      return false;
    }

    string fixture = File.ReadAllText(Path.Combine(
      root,
      "tests/container-apps/web/web-spa-integration-tests/features/design-system",
      FixtureFileName));
    foreach (string composed in ComposedLiterals(fixture))
    {
      foreach (string name in names)
      {
        if (composed.Contains(name, StringComparison.OrdinalIgnoreCase))
        {
          rejectedName = name;
          return true;
        }
      }
    }

    return false;
  }

  internal static void WriteProbeTemplate(string root, string templateDir)
  {
    string configDir = Path.Combine(templateDir, ".template.config");
    Directory.CreateDirectory(configDir);
    File.WriteAllText(
      Path.Combine(configDir, "template.json"),
      """
      {
        "$schema": "http://json.schemastore.org/template",
        "author": "TimeWarp",
        "classifications": [ "Test" ],
        "identity": "TimeWarp.NameGuardProbe",
        "name": "Name Guard Probe",
        "shortName": "name-guard-probe",
        "sourceName": "TimeWarp.Architecture",
        "preferNameDirectory": false,
        "symbols": {
          "templateRepository": {
            "type": "computed",
            "datatype": "bool",
            "value": "(false)"
          }
        }
      }
      """);

    foreach (string relativePath in ContractRelativePaths)
    {
      string fileName = Path.GetFileName(relativePath);
      File.Copy(Path.Combine(root, relativePath), Path.Combine(templateDir, fileName), overwrite: true);
    }
  }

  internal static DotNetNewBuilder InHive(DotNetNewBuilder dotNetNewBuilder, string hive, string workingDirectory) =>
    dotNetNewBuilder
      .WithWorkingDirectory(workingDirectory)
      .WithEnvironmentVariable("DOTNET_CLI_HOME", hive)
      .WithEnvironmentVariable("DOTNET_SKIP_FIRST_TIME_EXPERIENCE", "1")
      .WithEnvironmentVariable("DOTNET_NOLOGO", "1")
      .WithEnvironmentVariable("DOTNET_CLI_TELEMETRY_OPTOUT", "1");

  internal static bool IsShippingSource(string file)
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

  internal static string WithoutTemplateRepository(string text)
  {
    StringBuilder keptStringBuilder = new();
    int skipDepth = 0;
    bool keepingElse = false;
    using StringReader lineStringReader = new(text);
    string? line;
    while ((line = lineStringReader.ReadLine()) is not null)
    {
      string trimmed = line.Trim();
      if (skipDepth > 0)
      {
        if (IsEndIf(trimmed))
        {
          skipDepth--;
          if (skipDepth == 0)
          {
            keepingElse = false;
          }
          else if (keepingElse)
          {
            keptStringBuilder.AppendLine(line);
          }

          continue;
        }

        if (IsElse(trimmed) && skipDepth == 1)
        {
          keepingElse = true;
          continue;
        }

        if (IsAnyIf(trimmed))
        {
          skipDepth++;
          if (keepingElse)
          {
            keptStringBuilder.AppendLine(line);
          }

          continue;
        }

        if (keepingElse)
        {
          keptStringBuilder.AppendLine(line);
        }

        continue;
      }

      if (IsTemplateRepositoryIf(trimmed))
      {
        skipDepth = 1;
        keepingElse = false;
        continue;
      }

      keptStringBuilder.AppendLine(line);
    }

    return keptStringBuilder.ToString();
  }

  internal static List<string> ComposedLiterals(string text)
  {
    List<string> composed = [];
    foreach (string line in text.Split('\n'))
    {
      CollectConcats(line, composed);
      CollectPlusChains(line, composed);
    }

    return composed;
  }

  private static void CollectConcats(string line, List<string> composed)
  {
    const string marker = "string.Concat(";
    int search = 0;
    while (search < line.Length)
    {
      int start = line.IndexOf(marker, search, StringComparison.Ordinal);
      if (start < 0)
      {
        return;
      }

      int open = start + marker.Length - 1;
      int close = FindClose(line, open);
      if (close < 0)
      {
        return;
      }

      if (TryComposeArguments(line[(open + 1)..close], out string value))
      {
        composed.Add(value);
      }

      search = close + 1;
    }
  }

  private static void CollectPlusChains(string line, List<string> composed)
  {
    int index = 0;
    while (index < line.Length)
    {
      if (line[index] != '"')
      {
        index++;
        continue;
      }

      if (!TryReadString(line, ref index, out string first))
      {
        return;
      }

      string joined = first;
      int parts = 1;
      int cursor = index;
      while (true)
      {
        int look = cursor;
        while (look < line.Length && char.IsWhiteSpace(line[look]))
        {
          look++;
        }

        if (look >= line.Length || line[look] != '+')
        {
          break;
        }

        look++;
        while (look < line.Length && char.IsWhiteSpace(line[look]))
        {
          look++;
        }

        if (look >= line.Length || line[look] != '"')
        {
          break;
        }

        if (!TryReadString(line, ref look, out string next))
        {
          break;
        }

        joined += next;
        parts++;
        cursor = look;
      }

      if (parts > 1)
      {
        composed.Add(joined);
      }

      index = cursor;
    }
  }

  private static bool TryComposeArguments(string args, out string composed)
  {
    composed = "";
    StringBuilder argumentStringBuilder = new();
    int index = 0;
    bool any = false;
    while (index < args.Length)
    {
      while (index < args.Length && (char.IsWhiteSpace(args[index]) || args[index] == ','))
      {
        index++;
      }

      if (index >= args.Length)
      {
        break;
      }

      if (args[index] == '"')
      {
        if (!TryReadString(args, ref index, out string value))
        {
          return false;
        }

        argumentStringBuilder.Append(value);
        any = true;
        continue;
      }

      if (args[index] == '\'')
      {
        if (!TryReadChar(args, ref index, out char value))
        {
          return false;
        }

        argumentStringBuilder.Append(value);
        any = true;
        continue;
      }

      return false;
    }

    composed = argumentStringBuilder.ToString();
    return any;
  }

  private static bool TryReadString(string text, ref int index, out string value)
  {
    value = "";
    if (index >= text.Length || text[index] != '"')
    {
      return false;
    }

    index++;
    StringBuilder valueStringBuilder = new();
    while (index < text.Length)
    {
      char character = text[index++];
      if (character == '\\')
      {
        if (index >= text.Length)
        {
          return false;
        }

        valueStringBuilder.Append(text[index++]);
        continue;
      }

      if (character == '"')
      {
        value = valueStringBuilder.ToString();
        return true;
      }

      valueStringBuilder.Append(character);
    }

    return false;
  }

  private static bool TryReadChar(string text, ref int index, out char value)
  {
    value = '\0';
    if (index >= text.Length || text[index] != '\'')
    {
      return false;
    }

    index++;
    if (index >= text.Length)
    {
      return false;
    }

    char character = text[index++];
    if (character == '\\')
    {
      if (index >= text.Length)
      {
        return false;
      }

      character = text[index++];
    }

    if (index >= text.Length || text[index] != '\'')
    {
      return false;
    }

    index++;
    value = character;
    return true;
  }

  private static int FindClose(string line, int open)
  {
    int depth = 0;
    for (int index = open; index < line.Length; index++)
    {
      if (line[index] == '(')
      {
        depth++;
      }
      else if (line[index] == ')')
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

  private static bool IsTemplateRepositoryIf(string trimmed)
  {
    if (!TryCondition(trimmed, out string condition))
    {
      return false;
    }

    return condition is "templateRepository" or "(templateRepository)";
  }

  private static bool TryCondition(string trimmed, out string condition)
  {
    condition = "";
    string rest;
    if (trimmed.StartsWith(HashIf, StringComparison.Ordinal))
    {
      rest = trimmed[HashIf.Length..].Trim();
    }
    else if (trimmed.StartsWith(XmlIf, StringComparison.Ordinal))
    {
      rest = trimmed[XmlIf.Length..].Trim();
      if (rest.EndsWith("-->", StringComparison.Ordinal))
      {
        rest = rest[..^3].Trim();
      }
    }
    else
    {
      return false;
    }

    condition = rest;
    return condition.Length > 0;
  }

  private static bool IsAnyIf(string trimmed) =>
    trimmed.StartsWith(HashIf, StringComparison.Ordinal) || trimmed.StartsWith(XmlIf, StringComparison.Ordinal);

  private static bool IsElse(string trimmed) =>
    trimmed.StartsWith(HashElse, StringComparison.Ordinal) || trimmed.StartsWith(XmlElse, StringComparison.Ordinal);

  private static bool IsEndIf(string trimmed) =>
    trimmed.StartsWith(HashEndIf, StringComparison.Ordinal) || trimmed.StartsWith(XmlEndIf, StringComparison.Ordinal);
}
