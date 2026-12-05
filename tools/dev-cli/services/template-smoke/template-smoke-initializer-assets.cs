#region Purpose
// Host-free template-smoke gate: generated SPA initializer static `_content` imports exist in the NuGet cache.
#endregion

#region Design
// Task 240: a PascalCase `_content` specifier 404s the whole Blazor JS initializer. The runtime
// HTTP smoke lives in web-server-integration-tests; this check runs after each generated app
// build with no server. Root-relative `/_content/<segment>/...` maps through
// TemplateSmokeContentAssets (Directory.Packages.props versions, NuGet staticwebassets).
// Recurses one level. Relative specifiers are skipped (same rule as the HTTP smoke).
// Task 564: a specifier resolves under NUGET_PACKAGES (the run folder) or a NUGET_FALLBACK_PACKAGES
// folder (the user cache), the same folders restore read the package from.
#endregion

namespace DevCli.Services;

internal sealed partial class TemplateSmokeInitializerAssets
{
  private readonly ITerminal Terminal;

  public TemplateSmokeInitializerAssets(ITerminal terminal)
  {
    Terminal = terminal;
  }

  [GeneratedRegex(@"^import\s+.+?\s+from\s+""([^""]+)""", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
  private static partial Regex ImportFromSpecifier();

  [GeneratedRegex(@"^import\s+""([^""]+)""", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
  private static partial Regex SideEffectImportSpecifier();

  [GeneratedRegex(@"from\s+""([^""]+)""", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
  private static partial Regex FromSpecifier();

  public bool AssertInitializerImportGraphResolves(string outputDir)
  {
    string webFamilyDir = Path.Combine(outputDir, "source", "container-apps", "web");
    if (!Directory.Exists(webFamilyDir))
    {
      Terminal.WriteLine("Skipping initializer import-graph check (web family absent).");
      return true;
    }

    string emitPath = Path.Combine(
      webFamilyDir,
      "projects",
      "web-spa",
      "wwwroot",
      "js",
      "web.spa.lib.module.js");
    if (!File.Exists(emitPath))
    {
      Terminal.WriteErrorLine(
        $"Generated web-spa initializer emit missing at {emitPath}. The solution build must run tsc.".Red());
      return false;
    }

    Dictionary<string, string> packageVersions = LoadPackageVersions(outputDir);
    if (packageVersions.Count == 0)
    {
      Terminal.WriteErrorLine(
        $"No PackageVersion entries under {outputDir}. Cannot resolve _content imports.".Red());
      return false;
    }

    IReadOnlyList<string> packagesRoots = TemplateSmokePackageCache.PackagesRoots(
      Environment.GetEnvironmentVariable(TemplateSmokePackageCache.PackagesVariable),
      Environment.GetEnvironmentVariable(TemplateSmokePackageCache.FallbackPackagesVariable),
      Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
    HashSet<string> checkedFiles = new(StringComparer.OrdinalIgnoreCase);
    List<string> missing = [];
    int contentImports = 0;

    Queue<string> pending = new();
    pending.Enqueue(emitPath);

    while (pending.Count > 0)
    {
      string file = pending.Dequeue();
      if (!checkedFiles.Add(file))
        continue;

      if (!File.Exists(file))
      {
        missing.Add(file);
        continue;
      }

      bool isEmitRoot = string.Equals(file, emitPath, StringComparison.OrdinalIgnoreCase);
      foreach (string specifier in ParseStaticImportSpecifiers(File.ReadAllText(file)))
      {
        if (!TryResolve(specifier, packageVersions, packagesRoots, out string? resolved, out string? error))
        {
          if (error is not null)
          {
            missing.Add(error);
          }

          continue;
        }

        contentImports++;
        if (isEmitRoot && resolved is not null)
        {
          pending.Enqueue(resolved);
        }
        else if (resolved is not null && !File.Exists(resolved))
        {
          missing.Add($"{specifier} → {resolved}");
        }
      }
    }

    if (contentImports == 0)
    {
      Terminal.WriteErrorLine(
        $"{emitPath} has no root-relative _content imports. The SPA initializer must import TimeWarp.State / State.Plus assets.".Red());
      return false;
    }

    if (missing.Count > 0)
    {
      Terminal.WriteErrorLine("Initializer import graph is missing NuGet static web assets:".Red());
      foreach (string item in missing.Distinct(StringComparer.OrdinalIgnoreCase))
        Terminal.WriteErrorLine($"  {item}".Red());
      return false;
    }

    Terminal.WriteLine(
      $"Initializer import graph OK ({contentImports} _content specifier(s) resolved under {string.Join(", ", packagesRoots)}).");
    return true;
  }

  private static bool TryResolve(
    string specifier,
    IReadOnlyDictionary<string, string> packageVersions,
    IReadOnlyList<string> packagesRoots,
    out string? resolved,
    out string? error)
  {
    resolved = null;
    error = null;
    List<string> errors = [];
    foreach (string packagesRoot in packagesRoots)
    {
      if (TemplateSmokeContentAssets.TryResolve(specifier, packageVersions, packagesRoot, out resolved, out string? rootError))
      {
        error = null;
        return true;
      }

      if (rootError is null)
        return false;

      errors.Add(rootError);
    }

    error = errors.Count == 0 ? null : string.Join("; ", errors);
    return false;
  }

  private static Dictionary<string, string> LoadPackageVersions(string outputDir)
  {
    Dictionary<string, string> versions = new(StringComparer.OrdinalIgnoreCase);
    foreach (string props in Directory.EnumerateFiles(outputDir, "Directory.Packages.props", SearchOption.AllDirectories))
    {
      if (TemplateSmokePaths.IsBinObjOrArtifacts(outputDir, props))
        continue;

      var xDocument = XDocument.Load(props);
      foreach (XElement xElement in xDocument.Descendants("PackageVersion"))
      {
        string? packageId = (string?)xElement.Attribute("Include");
        string? version = (string?)xElement.Attribute("Version");
        if (!string.IsNullOrWhiteSpace(packageId) && !string.IsNullOrWhiteSpace(version))
          versions[packageId] = version;
      }
    }

    return versions;
  }

  private static IReadOnlyList<string> ParseStaticImportSpecifiers(string source)
  {
    HashSet<string> specifiers = new(StringComparer.Ordinal);
    AddMatches(specifiers, ImportFromSpecifier(), source);
    AddMatches(specifiers, SideEffectImportSpecifier(), source);
    AddMatches(specifiers, FromSpecifier(), source);
    return [.. specifiers];
  }

  private static void AddMatches(HashSet<string> specifiers, Regex regex, string source)
  {
    foreach (Match match in regex.Matches(source))
    {
      if (match.Success && match.Groups.Count > 1 && !string.IsNullOrWhiteSpace(match.Groups[1].Value))
        specifiers.Add(match.Groups[1].Value);
    }
  }
}
