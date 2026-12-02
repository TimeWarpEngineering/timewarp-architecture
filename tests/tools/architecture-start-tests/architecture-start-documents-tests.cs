#region Purpose
// Locks the bootstrap skill and the root readme to the install facts the use case model names.
#endregion

namespace ArchitectureStartDocuments_;

public class Skill_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Skill_Given_>();

  public static async Task Text_Should_StateTheBootstrapFlow()
  {
    string skill = await File.ReadAllTextAsync(Path.Combine(RepoRoot(), "skills", "tw-architecture-start", "SKILL.md"));
    string[] phrases =
    [
      "https://timewarp.software/architecture/start/",
      "global.json",
      "11.0.100",
      "dotnetup sdk install",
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
  }

  private static string RepoRoot()
  {
    string? root = AppContext.BaseDirectory;
    while (root is not null && !File.Exists(Path.Combine(root, "timewarp-architecture.slnx")))
    {
      root = Path.GetDirectoryName(root);
    }

    root.ShouldNotBeNull();
    return root;
  }
}

public class Readme_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Readme_Given_>();

  public static async Task InstallSection_Should_NameThePrereleaseTemplate()
  {
    string readme = await File.ReadAllTextAsync(Path.Combine(RepoRoot(), "readme.md"));
    readme.ShouldContain("badge/dotnet-11.0-blue");
    readme.ShouldNotContain("badge/dotnet-10.0-blue");
    readme.ShouldNotContain("dotnet new --install");
    string[] phrases =
    [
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
  }

  private static string RepoRoot()
  {
    string? root = AppContext.BaseDirectory;
    while (root is not null && !File.Exists(Path.Combine(root, "timewarp-architecture.slnx")))
    {
      root = Path.GetDirectoryName(root);
    }

    root.ShouldNotBeNull();
    return root;
  }
}
