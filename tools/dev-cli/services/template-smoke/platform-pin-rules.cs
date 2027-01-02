#region Purpose
// Platform CPM pin matching: which PackageVersion includes are platform pins, the two committed-pin
// checks (this repository's pins read the one version property; a generated app's pins are the literal
// release version), and the smoke's rewrite of those literals.
#endregion
#region Design
// Task 131-003: platform CPM pin matching uses one PlatformPinIncludeFragments list (TwArchitecture* +
// Foundation/Modules/Identity). It is a hand list by design, not a full props derivation. Static and
// state-free so template-smoke, template-publish-smoke and tests share the same matcher.
// Task 621 (replacing 619's literal pins): the version is set in one place, <Version> in
// source/Directory.Build.props. In this repository every platform pin reads PinPropertyReference, and
// the property reads that line (PinPropertyDefinition, in a templateRepository region). The template
// pack writes the literal into each pin of the shipped file (TimeWarpStampPlatformPins in the template
// csproj), so a generated app's pins are literals that do not follow the app's own <Version>.
// FindRepositoryPinErrors / ReportRepository check this repository: ci (fast) of `dev workflow` and the
// release pipeline. FindPinErrors / Report check a generated app: template-smoke before it rewrites the
// pins to the smoke version, and template-publish-smoke on the published template. Their failure text
// names the pack step, since nobody edits pins by hand any more. Zero matched pins is an error in both,
// so a fragment or pattern drift cannot pass as "no stale pins". FindAppVersionDriftErrors compares a
// generated app's MSBuild-evaluated PackageVersion items before and after template-smoke bumps the
// app's own <Version> to AppVersionProbe: no item at the platform version may move.
// FindAppBuildPropsErrors (review M1): the generated app's source/Directory.Build.props is the file an
// app author edits for the app's own version, so it must not carry the template repository's rule that
// the pins read that line. Its template-repository comment sits in a templateRepository region and
// names the read (TemplateRepositoryVersionMarkers); any marker left in the generated file fails.
#endregion

namespace DevCli.Services;

internal static partial class PlatformPinRules
{
  public const string PackagesPropsFileName = "Directory.Packages.props";
  public const int PlatformPinCount = 13;
  public const string AppVersionProbe = "9.9.9-app.621";
  public const string PinPropertyReference = "$(TimeWarpPlatformVersion)";
  public const string PinPropertyDefinition = "<TimeWarpPlatformVersion>$(TimeWarpSourceVersion)</TimeWarpPlatformVersion>";
  public const string StampStep = "TimeWarpStampPlatformPins in timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj";

  private const string ZeroPinsError = "zero platform PackageVersion pins matched — pattern/fragment drift?";

  private static readonly string[] VersionReadProperties = ["TimeWarpPlatformVersion", "TimeWarpSourceVersion"];

  private static readonly string[] TemplateRepositoryVersionMarkers = ["timewarp-source-version.props", .. VersionReadProperties];

  public static readonly string[] PlatformPinIncludeFragments =
  [
    "TwArchitectureAnalyzersPackageId",
    "TwArchitectureGeneratorsPackageId",
    "TwArchitectureAttributesPackageId",
    "TimeWarp.Foundation.",
    "TimeWarp.Modules",
    "TimeWarp.Identity",
    "TimeWarp.Mail",
    "TimeWarp.402",
  ];

  public static bool IsPlatformPinInclude(string include) =>
    PlatformPinIncludeFragments.Any(fragment =>
      include.Contains(fragment, StringComparison.Ordinal));

  public static bool TryEvaluatePlatformPins(
    string packagesPropsText,
    string expectedVersion,
    out List<string> failures,
    out int pinCount)
  {
    failures = [];
    pinCount = 0;

    foreach ((string include, string pinVersion) in PlatformPins(packagesPropsText))
    {
      pinCount++;
      if (!string.Equals(pinVersion, expectedVersion, StringComparison.Ordinal))
        failures.Add($"{include}: Version=\"{pinVersion}\" (expected \"{expectedVersion}\")");
    }

    return pinCount > 0 && failures.Count == 0;
  }

  public static IReadOnlyList<string> FindRepositoryPinErrors(string packagesPropsText)
  {
    ArgumentNullException.ThrowIfNull(packagesPropsText);

    bool pinsReadTheProperty = TryEvaluatePlatformPins(packagesPropsText, PinPropertyReference, out List<string> failures, out int pinCount);
    if (pinCount == 0)
      return [ZeroPinsError];

    List<string> errors = pinsReadTheProperty ? [] : failures;
    if (!packagesPropsText.Contains(PinPropertyDefinition, StringComparison.Ordinal))
      errors.Add($"missing {PinPropertyDefinition}: the pins must take <Version> from source/Directory.Build.props");

    return errors;
  }

  public static IReadOnlyList<string> FindPinErrors(string packagesPropsText, string expectedVersion)
  {
    ArgumentNullException.ThrowIfNull(packagesPropsText);

    bool literalPins = TryEvaluatePlatformPins(packagesPropsText, expectedVersion, out List<string> failures, out int pinCount);
    if (pinCount == 0)
      return [ZeroPinsError];

    List<string> errors = literalPins ? [] : failures;
    foreach (string property in VersionReadProperties)
    {
      if (packagesPropsText.Contains(property, StringComparison.Ordinal))
        errors.Add($"{property} is still in the generated app: its pins must not read a version property");
    }

    return errors;
  }

  public static bool ReportRepository(ITerminal terminal, string packagesPropsPath)
  {
    ArgumentNullException.ThrowIfNull(terminal);

    if (!File.Exists(packagesPropsPath))
    {
      terminal.WriteErrorLine($"Missing {packagesPropsPath}.".Red());
      return false;
    }

    string packagesPropsText = File.ReadAllText(packagesPropsPath);
    IReadOnlyList<string> errors = FindRepositoryPinErrors(packagesPropsText);
    if (errors.Count > 0)
    {
      terminal.WriteErrorLine(
        $"{PackagesPropsFileName}: every platform pin must read Version=\"{PinPropertyReference}\", the one <Version> line in source/Directory.Build.props:".Red());
      foreach (string error in errors)
        terminal.WriteErrorLine($"  {error}");
      terminal.WriteErrorLine(
        $"Write Version=\"{PinPropertyReference}\" on each pin above, not a literal. The template pack ({StampStep}) writes the literal into generated apps.".Red());
      return false;
    }

    terminal.WriteLine($"Platform CPM pins read {PinPropertyReference} ({PlatformPins(packagesPropsText).Count()} pins).");
    return true;
  }

  public static bool Report(ITerminal terminal, string packagesPropsPath, string? expectedVersion)
  {
    ArgumentNullException.ThrowIfNull(terminal);

    if (string.IsNullOrWhiteSpace(expectedVersion))
    {
      terminal.WriteErrorLine("Could not read <Version> from source/Directory.Build.props, so the platform pins cannot be checked.".Red());
      return false;
    }

    if (!File.Exists(packagesPropsPath))
    {
      terminal.WriteErrorLine($"Missing {packagesPropsPath}.".Red());
      return false;
    }

    string packagesPropsText = File.ReadAllText(packagesPropsPath);
    IReadOnlyList<string> errors = FindPinErrors(packagesPropsText, expectedVersion);
    if (errors.Count > 0)
    {
      terminal.WriteErrorLine(
        $"{PackagesPropsFileName}: every platform pin in the generated app must be the literal {expectedVersion} that the template pack writes:".Red());
      foreach (string error in errors)
        terminal.WriteErrorLine($"  {error}");
      terminal.WriteErrorLine(
        $"Fix the template pack step ({StampStep}) and repack the template. Do not edit pins by hand.".Red());
      return false;
    }

    terminal.WriteLine($"Platform CPM pins == {expectedVersion} ({PlatformPins(packagesPropsText).Count()} pins).");
    return true;
  }

  public static IReadOnlyList<string> FindAppVersionDriftErrors(
    IReadOnlyList<(string Id, string Version)> before,
    IReadOnlyList<(string Id, string Version)> after,
    string expectedVersion)
  {
    ArgumentNullException.ThrowIfNull(before);
    ArgumentNullException.ThrowIfNull(after);

    List<(string Id, string Version)> platformPins = [.. before.Where(pin => pin.Version == expectedVersion)];
    if (platformPins.Count < PlatformPinCount)
      return [$"{platformPins.Count} evaluated PackageVersion items at {expectedVersion}; expected at least {PlatformPinCount}"];

    var afterVersions = after.ToDictionary(pin => pin.Id, pin => pin.Version, StringComparer.OrdinalIgnoreCase);
    return
    [
      .. platformPins
        .Where(pin => !afterVersions.TryGetValue(pin.Id, out string? version) || version != expectedVersion)
        .Select(pin => $"{pin.Id}: {expectedVersion} -> {(afterVersions.TryGetValue(pin.Id, out string? version) ? version : "(missing)")}"),
    ];
  }

  public static IReadOnlyList<string> FindAppBuildPropsErrors(string appBuildPropsText)
  {
    ArgumentNullException.ThrowIfNull(appBuildPropsText);

    return
    [
      .. TemplateRepositoryVersionMarkers
        .Where(marker => appBuildPropsText.Contains(marker, StringComparison.Ordinal))
        .Select(marker => $"mentions {marker}: the generated app's <Version> is the app's own and no platform pin reads it"),
    ];
  }

  public static IReadOnlyList<(string Id, string Version)> ParsePackageVersionItems(string getItemJson)
  {
    using var jsonDocument = JsonDocument.Parse(getItemJson);
    return
    [
      .. jsonDocument.RootElement.GetProperty("Items").GetProperty("PackageVersion").EnumerateArray()
        .Select(item => (
          Id: item.GetProperty("Identity").GetString() ?? string.Empty,
          Version: item.TryGetProperty("Version", out JsonElement version) ? version.GetString() ?? string.Empty : string.Empty)),
    ];
  }

  public static string RewritePins(string packagesPropsText, string targetVersion) =>
    PackageVersionIncludeAnyVersion().Replace(
      packagesPropsText,
      match =>
      {
        string include = match.Groups[1].Value;
        if (!IsPlatformPinInclude(include))
          return match.Value;
        return $"PackageVersion Include=\"{include}\" Version=\"{targetVersion}\"";
      });

  private static IEnumerable<(string Include, string Version)> PlatformPins(string packagesPropsText) =>
    PackageVersionIncludeVersion()
      .Matches(packagesPropsText)
      .Select(match => (Include: match.Groups[1].Value, Version: match.Groups[2].Value))
      .Where(pin => IsPlatformPinInclude(pin.Include));

  [GeneratedRegex(@"PackageVersion\s+Include=""([^""]+)""\s+Version=""([^""]+)""")]
  private static partial Regex PackageVersionIncludeVersion();

  [GeneratedRegex(@"PackageVersion\s+Include=""([^""]+)""\s+Version=""[^""]+""")]
  private static partial Regex PackageVersionIncludeAnyVersion();
}
