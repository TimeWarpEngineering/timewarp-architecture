#region Purpose
// Template smoke: platform CPM pin rewrite/equality and sourceName rewrite asserts.
#endregion
#region Design
// Task 115 / 131-003: template sourceName is TimeWarp.Architecture, so package-id literals
// TimeWarp.Architecture.* would rewrite to SmokeDefault.* and break restore. The monorepo scan finds
// unsafe literals before packing; the generated-app scans find rewritten ids afterwards. Suffix sets
// come from the props SSOT; extension and root tables from SourceNameLiteralScanSets.
// Task 621: AssertPinsIgnoreAppVersionAsync bumps the generated app's own <Version> line, evaluates
// the app's PackageVersion items with MSBuild before and after, and fails when a pin at the platform
// version moved, then puts the line back. That is the proof that the stamped literals do not follow
// the app's version; the text check (PlatformPinRules.Report) runs first.
// AssertAppBuildPropsIsTheApps (review M1) fails when the generated source/Directory.Build.props still
// says the platform pins read its <Version> line (PlatformPinRules.FindAppBuildPropsErrors).
#endregion

namespace DevCli.Services;

using static DevCli.Services.SourceNameLiteralScanSets;

internal sealed partial class TemplateSmokePlatformPins
{
  private readonly ITerminal Terminal;
  private readonly string RepoRoot;
  private readonly TemplateSmokeArchitectureSuffixes TemplateSmokeArchitectureSuffixes;

  public TemplateSmokePlatformPins(ITerminal terminal, string repoRoot, TemplateSmokeArchitectureSuffixes templateSmokeArchitectureSuffixes)
  {
    Terminal = terminal;
    RepoRoot = repoRoot;
    TemplateSmokeArchitectureSuffixes = templateSmokeArchitectureSuffixes;
  }

  public bool RewriteCpmPins(string outputDir, string targetVersion)
  {
    string packagesProps = Path.Combine(outputDir, "Directory.Packages.props");
    if (!File.Exists(packagesProps))
    {
      Terminal.WriteErrorLine($"Missing {packagesProps}.".Red());
      return false;
    }

    string text = File.ReadAllText(packagesProps);
    string original = text;

    text = PlatformPinRules.RewritePins(text, targetVersion);

    if (text == original)
    {
      Terminal.WriteErrorLine(
        "Directory.Packages.props: no platform PackageVersion pins rewritten — pattern mismatch?".Red());
      return false;
    }

    File.WriteAllText(packagesProps, text);
    Terminal.WriteLine($"Rewrote platform CPM pins → {targetVersion}.");
    return true;
  }

  public bool AssertPlatformPinsEqualVersion(string outputDir, string? expectedVersion) =>
    PlatformPinRules.Report(Terminal, Path.Combine(outputDir, PlatformPinRules.PackagesPropsFileName), expectedVersion);

  public bool AssertAppBuildPropsIsTheApps(string outputDir)
  {
    string appBuildProps = Path.Combine(outputDir, "source", "Directory.Build.props");
    if (!File.Exists(appBuildProps))
    {
      Terminal.WriteErrorLine($"Missing {appBuildProps}.".Red());
      return false;
    }

    IReadOnlyList<string> errors = PlatformPinRules.FindAppBuildPropsErrors(File.ReadAllText(appBuildProps));
    if (errors.Count > 0)
    {
      Terminal.WriteErrorLine($"{appBuildProps} carries the template repository's version rule:".Red());
      foreach (string error in errors)
        Terminal.WriteErrorLine($"  {error}");
      Terminal.WriteErrorLine("Keep that text in a templateRepository region of source/Directory.Build.props.".Red());
      return false;
    }

    Terminal.WriteLine("Generated source/Directory.Build.props describes the app's own <Version>.");
    return true;
  }

  public async Task<bool> AssertPinsIgnoreAppVersionAsync(string outputDir, string expectedVersion, CancellationToken cancellationToken)
  {
    string appBuildProps = Path.Combine(outputDir, "source", "Directory.Build.props");
    string? project = Directory.Exists(Path.Combine(outputDir, "source"))
      ? Directory.EnumerateFiles(Path.Combine(outputDir, "source"), "*.csproj", SearchOption.AllDirectories)
          .Where(path => !TemplateSmokePaths.IsBinObjOrArtifacts(outputDir, path))
          .Order(StringComparer.Ordinal)
          .FirstOrDefault()
      : null;
    if (!File.Exists(appBuildProps) || project is null)
    {
      Terminal.WriteErrorLine($"Cannot prove the pins ignore the app version: missing {appBuildProps} or a source/**/*.csproj.".Red());
      return false;
    }

    string original = File.ReadAllText(appBuildProps);
    string bumped = AppVersionLine().Replace(original, $"<Version>{PlatformPinRules.AppVersionProbe}</Version>", 1);
    if (bumped == original)
    {
      Terminal.WriteErrorLine($"{appBuildProps}: no <Version> line to bump.".Red());
      return false;
    }

    IReadOnlyList<(string Id, string Version)>? before = await EvaluatePackageVersionsAsync(project, cancellationToken);
    IReadOnlyList<(string Id, string Version)>? after;
    try
    {
      File.WriteAllText(appBuildProps, bumped);
      after = await EvaluatePackageVersionsAsync(project, cancellationToken);
    }
    finally
    {
      File.WriteAllText(appBuildProps, original);
    }

    if (before is null || after is null)
      return false;

    IReadOnlyList<string> errors = PlatformPinRules.FindAppVersionDriftErrors(before, after, expectedVersion);
    if (errors.Count > 0)
    {
      Terminal.WriteErrorLine($"Platform pins moved when the generated app's <Version> changed to {PlatformPinRules.AppVersionProbe}:".Red());
      foreach (string error in errors)
        Terminal.WriteErrorLine($"  {error}");
      Terminal.WriteErrorLine($"The template pack ({PlatformPinRules.StampStep}) must write literal pins.".Red());
      return false;
    }

    Terminal.WriteLine($"Platform pins stay {expectedVersion} when the app's <Version> is {PlatformPinRules.AppVersionProbe}.");
    return true;
  }

  private async Task<IReadOnlyList<(string Id, string Version)>?> EvaluatePackageVersionsAsync(string project, CancellationToken cancellationToken)
  {
    CommandOutput commandOutput = await DotNet.Builder()
      .WithArguments("msbuild", project, "-nologo", "-nodeReuse:false", "-getItem:PackageVersion")
      .WithNoValidation()
      .CaptureAsync(cancellationToken);
    if (!commandOutput.Success)
    {
      Terminal.WriteErrorLine(commandOutput.Combined);
      Terminal.WriteErrorLine($"MSBuild could not evaluate PackageVersion items of {project}.".Red());
      return null;
    }

    return PlatformPinRules.ParsePackageVersionItems(commandOutput.Stdout);
  }

  [GeneratedRegex(@"<Version>[^<]*</Version>")]
  private static partial Regex AppVersionLine();

  public bool AssertNoUnsafePlatformNamespaceLiterals()
  {
    Terminal.WriteLine("Scanning monorepo template-shipped content for unsafe platform namespace literals...");

    if (!TemplateSmokeArchitectureSuffixes.TryEnsure(out IReadOnlyList<string> suffixes))
      return false;

    Terminal.WriteLine(
      $"Derived platform-namespace scan suffixes from timewarp-platform-packages.props: {string.Join(", ", suffixes)}");

    string alternation = string.Join(
      "|",
      suffixes.Select(static suffix => System.Text.RegularExpressions.Regex.Escape(suffix)));

    var unsafeLiteralRegex = new System.Text.RegularExpressions.Regex(
      $@"TimeWarp\.Architecture\.({alternation})\b",
      System.Text.RegularExpressions.RegexOptions.Compiled);

    List<string> hits = [];

    foreach (string relativeRoot in SourceNameLiteralScanRelativeRoots)
    {
      string root = Path.Combine(RepoRoot, relativeRoot);
      if (!Directory.Exists(root))
        continue;

      foreach (string file in Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories))
      {
        if (TemplateSmokePaths.IsBinObjOrArtifacts(RepoRoot, file))
          continue;

        if (!IsSourceNameLiteralScanExtension(file))
          continue;

        CollectUnsafeNamespaceHits(file, Path.GetRelativePath(RepoRoot, file), hits, unsafeLiteralRegex);
      }
    }

    foreach (string relativeFile in SourceNameLiteralScanRelativeFiles)
    {
      string file = Path.Combine(RepoRoot, relativeFile);
      if (!File.Exists(file))
        continue;

      CollectUnsafeNamespaceHits(file, relativeFile, hits, unsafeLiteralRegex);
    }

    if (hits.Count > 0)
    {
      Terminal.WriteErrorLine(
        "Unsafe platform namespace literals (sourceName-rewritable) in template-shipped content:".Red());
      foreach (string hit in hits)
        Terminal.WriteErrorLine($"  {hit}");
      Terminal.WriteErrorLine(
        "Use composed properties from msbuild/timewarp-platform-packages.props (or MSBuild <Using>) instead.".Red());
      Environment.ExitCode = 1;
      return false;
    }

    Terminal.WriteLine("Unsafe platform namespace literal scan passed.");
    return true;
  }

  private static void CollectUnsafeNamespaceHits(
    string file,
    string relativeDisplay,
    List<string> hits,
    System.Text.RegularExpressions.Regex unsafePlatformNamespaceLiteralRegex)
  {
    string text = File.ReadAllText(file);
    foreach (System.Text.RegularExpressions.Match match in unsafePlatformNamespaceLiteralRegex.Matches(text))
    {
      hits.Add($"{relativeDisplay}: '{match.Value}'");
    }
  }

  public bool AssertPackageIdsNotRewritten(string appName, string outputDir)
  {
    IReadOnlyList<string> fragments = TemplateSmokeArchitectureSuffixes.GetForbiddenRewrittenFragments();
    if (fragments.Count == 0)
      return false;

    string[] forbidden = fragments.Select(suffix => appName + suffix).ToArray();

    List<string> hits = [];
    foreach (string file in Directory.EnumerateFiles(outputDir, "*.*", SearchOption.AllDirectories))
    {
      if (TemplateSmokePaths.IsBinObjOrArtifacts(outputDir, file))
        continue;

      string extension = Path.GetExtension(file);
      if (!PackageIdRewriteScanExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        continue;

      string text = File.ReadAllText(file);
      string relative = Path.GetRelativePath(outputDir, file);
      foreach (string token in forbidden)
      {
        if (text.Contains(token, StringComparison.Ordinal))
          hits.Add($"{relative}: contains '{token}'");
      }
    }

    string platformProps = Path.Combine(outputDir, "msbuild", "timewarp-platform-packages.props");
    if (!File.Exists(platformProps))
    {
      Terminal.WriteErrorLine(
        $"Missing {platformProps} — platform package ID composition file not in template output.".Red());
      return false;
    }

    string propsText = File.ReadAllText(platformProps);
    if (!propsText.Contains("_TwPlatformVendor", StringComparison.Ordinal)
        || !propsText.Contains("TwArchitectureAnalyzersPackageId", StringComparison.Ordinal))
    {
      Terminal.WriteErrorLine("timewarp-platform-packages.props missing expected property names.".Red());
      return false;
    }

    if (hits.Count > 0)
    {
      Terminal.WriteErrorLine("Platform package IDs were rewritten by template sourceName:".Red());
      foreach (string hit in hits)
        Terminal.WriteErrorLine($"  {hit}");
      return false;
    }

    Terminal.WriteLine("Package ID rewrite check passed.");
    return true;
  }

  public List<string> CollectRewrittenPlatformTokenHits(string appName, string root)
  {
    IReadOnlyList<string> fragments = TemplateSmokeArchitectureSuffixes.GetForbiddenRewrittenFragments();
    if (fragments.Count == 0)
      return ["(suffix derivation failed)"];

    string[] rewrittenTokens = fragments.Select(suffix => appName + suffix).ToArray();
    List<string> hits = [];

    foreach (string file in Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories))
    {
      if (TemplateSmokePaths.IsBinObjOrArtifacts(root, file))
        continue;

      if (!IsSourceNameLiteralScanExtension(file))
        continue;

      string text = File.ReadAllText(file);
      string relative = Path.GetRelativePath(root, file);
      foreach (string token in rewrittenTokens)
      {
        if (text.Contains(token, StringComparison.Ordinal))
          hits.Add($"{relative}: contains rewritten '{token}'");
      }
    }

    return hits;
  }
}
