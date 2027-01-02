#region Purpose
// Package-mode and mock-auth asserts on a freshly generated smoke app.
#endregion
#region Design
// Post-generate: no vendored platform trees; removed *Packages symbols gone; belt-and-suspenders scan
// for rewritten {appName}.(Analyzers|Generators|Attributes|TypedIds) including .cs. Suffixes come from
// TemplateSmokeArchitectureSuffixes (props SSOT derivation).
// Task 145-009 / 373: Production cannot activate mock auth via config alone, and the fail-closed
// registration helper must still exist in the generated SPA tree. The web family's mock-auth surfaces
// exist only with web on, so the runner skips the mock-auth assert for a web-off entry.
// AssertMockAuthFailClosedSurfaces fails on an active DefineConstants entry. A comment
// that still names the old symbol is not a failure.
#endregion

namespace DevCli.Services;

using static DevCli.Services.TemplateSmokeMatrix;

internal sealed partial class TemplateSmokeGeneratedAppChecks
{
  private readonly ITerminal Terminal;
  private readonly TemplateSmokePlatformPins TemplateSmokePlatformPins;

  public TemplateSmokeGeneratedAppChecks(ITerminal terminal, TemplateSmokePlatformPins templateSmokePlatformPins)
  {
    Terminal = terminal;
    TemplateSmokePlatformPins = templateSmokePlatformPins;
  }

  [GeneratedRegex(@"""UseMock""\s*:\s*true", RegexOptions.IgnoreCase)]
  private static partial Regex UseMockTrueInJson();

  [GeneratedRegex(@"DefineConstants[^>]*MOCK_AUTHENTICATION", RegexOptions.IgnoreCase)]
  private static partial Regex MockAuthenticationInDefineConstants();

  public bool AssertGeneratedAppPackageMode(string appName, string outputDir)
  {
    List<string> failures = [];

    foreach (string relativeTree in AnalyzerExceptionInventory.VendoredPlatformRelativeTrees)
    {
      string path = Path.Combine(outputDir, relativeTree.Replace('/', Path.DirectorySeparatorChar));
      if (Directory.Exists(path))
        failures.Add($"vendored platform tree present: {relativeTree}");
    }

    string tenancySkill = Path.Combine(outputDir, "skills", "tw-tenancy", "SKILL.md");
    if (!File.Exists(tenancySkill)
      || !File.ReadAllText(tenancySkill).Contains("`tenancy` bool defaults to false", StringComparison.Ordinal)
      || !File.ReadAllText(tenancySkill).Contains("`SmokeTenancy` passes `--tenancy true`", StringComparison.Ordinal))
    {
      failures.Add("Generated tw-tenancy skill must describe the opt-in template switch and smoke variant.");
    }

    string generatedTemplateJson = Path.Combine(outputDir, ".template.config", "template.json");
    if (File.Exists(generatedTemplateJson))
    {
      string templateText = File.ReadAllText(generatedTemplateJson);
      foreach (string symbol in RemovedTemplateSymbols)
      {
        if (templateText.Contains(symbol, StringComparison.Ordinal))
          failures.Add($".template.config/template.json still declares symbol '{symbol}'");
      }
    }

    failures.AddRange(TemplateSmokePlatformPins.CollectRewrittenPlatformTokenHits(appName, outputDir));

    if (failures.Count > 0)
    {
      Terminal.WriteErrorLine("Generated app is not clean package-mode:".Red());
      foreach (string failure in failures)
        Terminal.WriteErrorLine($"  {failure}");
      return false;
    }

    Terminal.WriteLine("Generated-app package-mode check passed (no vendored trees / removed symbols / rewritten namespaces).");
    return true;
  }

  public bool AssertMockAuthFailClosedSurfaces(string appName, string outputDir)
  {
    List<string> failures = [];

    string productionAppsettings = Path.Combine
    (
      outputDir,
      "source",
      "container-apps",
      "web",
      "projects",
      "web-server",
      "appsettings.Production.json"
    );
    if (File.Exists(productionAppsettings))
    {
      string text = File.ReadAllText(productionAppsettings);
      if (UseMockTrueInJson().IsMatch(text))
      {
        failures.Add("web-server appsettings.Production.json sets Authentication UseMock true");
      }
    }

    string registration = Path.Combine
    (
      outputDir,
      "source",
      "container-apps",
      "web",
      "projects",
      "web-spa",
      "services",
      "mocks",
      "mock-authentication-registration.cs"
    );
    if (!File.Exists(registration))
      failures.Add("generated SPA missing mock-authentication-registration.cs (fail-closed gate surface)");

    string spaCsproj = Path.Combine
    (
      outputDir,
      "source",
      "container-apps",
      "web",
      "projects",
      "web-spa",
      "web-spa.csproj"
    );
    if (File.Exists(spaCsproj))
    {
      string spaText = File.ReadAllText(spaCsproj);
      if (MockAuthenticationInDefineConstants().IsMatch(spaText))
      {
        failures.Add("web-spa.csproj still defines MOCK_AUTHENTICATION (should be runtime-gated only)");
      }
    }

    if (failures.Count > 0)
    {
      Terminal.WriteErrorLine($"{appName}: mock-auth fail-closed smoke failed:".Red());
      foreach (string failure in failures)
        Terminal.WriteErrorLine($"  {failure}");
      return false;
    }

    Terminal.WriteLine($"{appName}: mock-auth fail-closed surfaces OK.");
    return true;
  }
}
