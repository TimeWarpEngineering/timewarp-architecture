#region Purpose
// Shared template smoke/publish-smoke harness: composes the smoke helpers over one repo root.
#endregion
#region Design
// Task 131-003 / F-007: collapse duplication between template-smoke and template-publish-smoke.
// Task 469-002: each responsibility is its own type, built once here so they share the suffix cache:
// TemplateSmokeArchitectureSuffixes (props SSOT derivation), TemplateSmokePlatformPins (rewrite and
// namespace-literal asserts), TemplateSmokeGeneratedContent (skills, kanban, deploy parameters,
// ingress port), TemplateSmokeTestRuns (co-located tests, Jaribu aggregators, generated suites),
// TemplateSmokeGeneration (generate + SmokeOneAsync + environment), and
// TemplateSmokeInitializerAssets (host-free import-graph check), and TemplateSmokeBrandSurfaces
// (task 513: configuration-only rebrand leaves no template brand), and TemplateSmokeDevCli (task 530:
// the generated app's dev CLI ships, lists the app commands, and runs `dev build`), and
// TemplateSmokeCiWorkflow (task 531: the generated app's CI workflow and setup-ci ship), and
// TemplateSmokeUserSecretsIds (task 622: each generated app has its own UserSecretsId values).
#endregion

namespace DevCli.Services;

internal sealed class TemplateSmokeHarness
{
  public TemplateSmokeHarness(ITerminal terminal, string repoRoot)
  {
    TemplateSmokeArchitectureSuffixes = new TemplateSmokeArchitectureSuffixes(terminal, repoRoot);
    TemplateSmokePlatformPins = new TemplateSmokePlatformPins(terminal, repoRoot, TemplateSmokeArchitectureSuffixes);
    TemplateSmokeGeneratedContent = new TemplateSmokeGeneratedContent(terminal, repoRoot);
    TemplateSmokeTestRuns = new TemplateSmokeTestRuns(terminal, repoRoot);
    TemplateSmokeGeneration = new TemplateSmokeGeneration(terminal, repoRoot, TemplateSmokePlatformPins);
    TemplateSmokeInitializerAssets = new TemplateSmokeInitializerAssets(terminal);
    TemplateSmokeBrandSurfaces = new TemplateSmokeBrandSurfaces(terminal);
    TemplateSmokeDevCli = new TemplateSmokeDevCli(terminal, repoRoot);
    TemplateSmokeCiWorkflow = new TemplateSmokeCiWorkflow(terminal, repoRoot);
    TemplateSmokeUserSecretsIds = new TemplateSmokeUserSecretsIds(terminal, repoRoot);
  }

  public TemplateSmokeArchitectureSuffixes TemplateSmokeArchitectureSuffixes { get; }

  public TemplateSmokePlatformPins TemplateSmokePlatformPins { get; }

  public TemplateSmokeGeneratedContent TemplateSmokeGeneratedContent { get; }

  public TemplateSmokeTestRuns TemplateSmokeTestRuns { get; }

  public TemplateSmokeGeneration TemplateSmokeGeneration { get; }

  public TemplateSmokeInitializerAssets TemplateSmokeInitializerAssets { get; }

  public TemplateSmokeBrandSurfaces TemplateSmokeBrandSurfaces { get; }

  public TemplateSmokeDevCli TemplateSmokeDevCli { get; }

  public TemplateSmokeCiWorkflow TemplateSmokeCiWorkflow { get; }

  public TemplateSmokeUserSecretsIds TemplateSmokeUserSecretsIds { get; }
}
