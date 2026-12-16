#region Purpose
// Pins template-smoke's UserSecretsId check: a generated app with the template's id fails, and every
// template UserSecretsId is in template.json guids.
#endregion

#region Design
// Task 622. The generated-tree cases build a small tree in a temp folder: a csproj with the template
// id, a file that keeps the id in the 32-digit form, and a clean tree with a new id. The agreement
// case reads this repository's own template.json and csproj files, so a new project with user
// secrets that is not listed in guids fails here before any template smoke runs.
#endregion

namespace TemplateSmokeUserSecretsIds_;

internal class GeneratedIdProblems_Given_
{
  private const string TemplateId = "0e53fdd3-6f93-4d5a-9c86-040621f7929e";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<GeneratedIdProblems_Given_>();

  public static Task TemplateIdInCsproj_Should_Fail() =>
    InTempTree(
      root =>
      {
        WriteProject(root, "web-server.csproj", TemplateId);
        TemplateSmokeUserSecretsIds.GeneratedIdProblems(root, [TemplateId])
          .ShouldContain(problem => problem.Contains("web-server.csproj: UserSecretsId " + TemplateId + " is the template's"));
      });

  public static Task TemplateIdLeftInAnotherFile_Should_Fail() =>
    InTempTree(
      root =>
      {
        WriteProject(root, "web-server.csproj", Guid.NewGuid().ToString());
        File.WriteAllText(Path.Combine(root, "readme.md"), "--id " + TemplateId.Replace("-", "", StringComparison.Ordinal).ToUpperInvariant());
        TemplateSmokeUserSecretsIds.GeneratedIdProblems(root, [TemplateId])
          .ShouldContain(problem => problem.StartsWith("readme.md holds the template's GUID", StringComparison.Ordinal));
      });

  public static Task NewIdsOnly_Should_Pass() =>
    InTempTree(
      root =>
      {
        string id = Guid.NewGuid().ToString();
        WriteProject(root, "web-server.csproj", id);
        File.WriteAllText(Path.Combine(root, "readme.md"), "--id " + id);
        TemplateSmokeUserSecretsIds.GeneratedIdProblems(root, [TemplateId]).ShouldBeEmpty();
      });

  public static Task NoUserSecretsId_Should_Fail() =>
    InTempTree(
      root =>
        TemplateSmokeUserSecretsIds.GeneratedIdProblems(root, [TemplateId])
          .ShouldBe(["no generated csproj has a <UserSecretsId>"]));

  private static void WriteProject(string root, string fileName, string id) =>
    File.WriteAllText(
      Path.Combine(root, fileName),
      $"<Project Sdk=\"Microsoft.NET.Sdk.Web\">\n  <PropertyGroup>\n    <UserSecretsId>{id}</UserSecretsId>\n  </PropertyGroup>\n</Project>\n");

  private static Task InTempTree(Action<string> body)
  {
    DirectoryInfo rootDirectoryInfo = Directory.CreateTempSubdirectory("user-secrets-ids-");
    try
    {
      body(rootDirectoryInfo.FullName);
    }
    finally
    {
      rootDirectoryInfo.Delete(recursive: true);
    }

    return Task.CompletedTask;
  }
}

internal class TemplateRepository_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<TemplateRepository_Given_>();

  public static Task EveryUserSecretsId_Should_BeInTemplateGuids()
  {
    string? directory = AppContext.BaseDirectory;
    while (directory is not null && !File.Exists(Path.Combine(directory, "timewarp-architecture.slnx")))
    {
      directory = Path.GetDirectoryName(directory);
    }

    directory.ShouldNotBeNull();
    IReadOnlyList<string> templateGuids =
      TemplateSmokeUserSecretsIds.TemplateGuids(File.ReadAllText(Path.Combine(directory, ".template.config", "template.json")));

    templateGuids.ShouldContain(AiPreflight.UserSecretsId);
    TemplateSmokeUserSecretsIds.UserSecretsIds(directory).Count.ShouldBeGreaterThanOrEqualTo(2);
    TemplateSmokeUserSecretsIds.UnlistedTemplateIds(directory, templateGuids).ShouldBeEmpty();
    return Task.CompletedTask;
  }
}
