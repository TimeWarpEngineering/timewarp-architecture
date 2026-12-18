#region Purpose
// Locks the bootstrap skill and the root readme to the install facts the use case model names.
#endregion

#region Design
// SDK pin, feature band, and install command are read from ArchitectureStartUseCases, so a
// global.json bump that updates SdkVersion fails here until the skill and the readme match.
// "`<pin>` or later" locks the latestFeature rule: an older SDK in the band does not satisfy it.
// The flag table's ingress sentences follow ingress-resource.cs: web-server owns each
// WebServerApiRoutePrefixes prefix, so the skill may not say /api/* routes to the api app.
#endregion

namespace ArchitectureStartDocuments_;

internal class Skill_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Skill_Given_>();

  public static async Task Text_Should_StateTheBootstrapFlow()
  {
    string skill = await File.ReadAllTextAsync(Path.Combine(ArchitectureStartRepo.RepoRoot(), "skills", "tw-architecture-start", "SKILL.md"));
    string[] phrases =
    [
      "https://timewarp.software/architecture/start/",
      "global.json",
      ArchitectureStartUseCases.SdkVersion,
      $"`{ArchitectureStartUseCases.SdkFeatureBand}`",
      $"`{ArchitectureStartUseCases.SdkVersion}` or later",
      ArchitectureStartUseCases.SdkInstallCommand,
      "git init",
      "Git.FindRoot()",
      "AspireVersion",
      "aspire setup",
      "Docker",
      "Podman",
      "dotnet dev-certs https --trust",
      "dotnet new install TimeWarp.Architecture --prerelease",
      "1.0.15",
      "--api",
      "--grpc",
      "--web",
      "--yarp",
      "--postgres",
      "dotnet run --file tools/dev-cli/dev.cs -- self-install",
      "https://timewarp.software/skills/",
      "dnx TimeWarp.Skills",
      "npx skills",
      "./skills/",
      "tw-brand",
      "tw-slice-isolation",
      "tw-feature-placement",
      "tw-web-api-contracts",
      "tw-aggregate-pattern",
      "tw-blazor",
      "dev build",
      "dev test",
      "dev run",
    ];

    foreach (string phrase in phrases)
    {
      skill.ShouldContain(phrase);
    }

    skill.ShouldContain("`web-server` owns the hosted API routes: each `/api/<segment>/*` prefix");
    skill.ShouldContain("`WebServerApiRoutePrefixes`");
    skill.ShouldContain("The remaining `/api/*` catch-all goes to `api`");
    skill.ShouldNotContain("routes `/api/*` to");
  }
}

internal class Readme_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Readme_Given_>();

  public static async Task InstallSection_Should_NameThePrereleaseTemplate()
  {
    string readme = await File.ReadAllTextAsync(Path.Combine(ArchitectureStartRepo.RepoRoot(), "readme.md"));
    string band = ArchitectureStartUseCases.SdkFeatureBand.TrimEnd('.');
    readme.ShouldContain($"badge/dotnet-{band}-blue");
    readme.ShouldNotContain("badge/dotnet-10.0-blue");
    readme.ShouldNotContain("dotnet new --install");
    string[] phrases =
    [
      ArchitectureStartUseCases.SdkVersion,
      $"`{ArchitectureStartUseCases.SdkFeatureBand}`",
      $"`{ArchitectureStartUseCases.SdkVersion}` or later",
      ArchitectureStartUseCases.SdkInstallCommand,
      "global.json",
      "dotnet new install TimeWarp.Architecture --prerelease",
      "1.0.15",
      "--api",
      "--grpc",
      "--web",
      "--yarp",
      "--postgres",
      "dotnetup",
      "git init",
      "aspire setup",
      "https://timewarp.software/architecture/start/",
    ];

    foreach (string phrase in phrases)
    {
      readme.ShouldContain(phrase);
    }

    readme.ShouldNotContain($"Any installed `{ArchitectureStartUseCases.SdkFeatureBand}` SDK");
  }
}
