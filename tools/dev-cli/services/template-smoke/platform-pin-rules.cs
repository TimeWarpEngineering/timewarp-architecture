#region Purpose
// Platform CPM pin matching: which PackageVersion includes are platform pins, equality evaluation, rewrite,
// and the committed-pin check that names every pin differing from the source <Version>.
#endregion
#region Design
// Task 131-003: platform CPM pin matching uses one PlatformPinIncludeFragments list (TwArchitecture* +
// Foundation/Modules/Identity). It is a hand list by design, not a full props derivation. Static and
// state-free so template-smoke, template-publish-smoke and tests share the same matcher.
// Task 619: the pins stay literal (root Directory.Packages.props says why) and must equal the one
// <Version> line in source/Directory.Build.props. FindPinErrors is the pure rule; Report prints it for
// the gates that read the committed pins: the ci (fast) leg of `dev workflow` (every pull request that
// runs CI, version and package-set paths included), the release pipeline beside check-version, and
// template-smoke on the generated app before it rewrites the pins to the smoke version. Zero matched
// pins is an error, so a fragment or pattern drift cannot pass as "no stale pins".
#endregion

namespace DevCli.Services;

internal static partial class PlatformPinRules
{
  public const string PackagesPropsFileName = "Directory.Packages.props";

  public static readonly string[] PlatformPinIncludeFragments =
  [
    "TwArchitectureAnalyzersPackageId",
    "TwArchitectureGeneratorsPackageId",
    "TwArchitectureAttributesPackageId",
    "TimeWarp.Foundation.",
    "TimeWarp.Modules",
    "TimeWarp.Identity",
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

    System.Text.RegularExpressions.MatchCollection matchCollection =
      PackageVersionIncludeVersion().Matches(packagesPropsText);

    foreach (System.Text.RegularExpressions.Match match in matchCollection)
    {
      string include = match.Groups[1].Value;
      string pinVersion = match.Groups[2].Value;
      if (!IsPlatformPinInclude(include))
        continue;

      pinCount++;
      if (!string.Equals(pinVersion, expectedVersion, StringComparison.Ordinal))
        failures.Add($"{include}: Version=\"{pinVersion}\" (expected \"{expectedVersion}\")");
    }

    return pinCount > 0 && failures.Count == 0;
  }

  public static IReadOnlyList<string> FindPinErrors(string packagesPropsText, string expectedVersion)
  {
    if (TryEvaluatePlatformPins(packagesPropsText, expectedVersion, out List<string> failures, out int pinCount))
      return [];

    return pinCount == 0
      ? ["zero platform PackageVersion pins matched — pattern/fragment drift?"]
      : failures;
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
        $"{PackagesPropsFileName}: every platform pin must equal <Version> {expectedVersion} from source/Directory.Build.props:".Red());
      foreach (string error in errors)
        terminal.WriteErrorLine($"  {error}");
      terminal.WriteErrorLine(
        $"Set each pin above to {expectedVersion} in the same commit as the version line.".Red());
      return false;
    }

    terminal.WriteLine($"Platform CPM pins == {expectedVersion} ({PlatformPinCount(packagesPropsText)} pins).");
    return true;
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

  private static int PlatformPinCount(string packagesPropsText) =>
    PackageVersionIncludeVersion().Matches(packagesPropsText).Count(match => IsPlatformPinInclude(match.Groups[1].Value));

  [GeneratedRegex(@"PackageVersion\s+Include=""([^""]+)""\s+Version=""([^""]+)""")]
  private static partial Regex PackageVersionIncludeVersion();

  [GeneratedRegex(@"PackageVersion\s+Include=""([^""]+)""\s+Version=""[^""]+""")]
  private static partial Regex PackageVersionIncludeAnyVersion();
}
