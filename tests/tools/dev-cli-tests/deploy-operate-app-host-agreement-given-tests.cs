#region Purpose
// Gates agreement with the AppHost's resource names and its committed ingress-port parameter.
#endregion

namespace DeployOperate_;

internal partial class AppHostAgreement_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AppHostAgreement_Given_>();

  public static Task ResourceNames_Should_EqualTheAppHostConstants()
  {
    string appHost = AppHostDirectory();
    Dictionary<string, string> constants = ConstantPattern()
      .Matches(File.ReadAllText(Path.Combine(appHost, "constants.cs")))
      .ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value);

    constants["YarpResourceName"].ShouldBe(DeployOperate.IngressResourceName);
    constants["PostgresResourceName"].ShouldBe(DeployOperate.PostgresResourceName);
    constants["PostgresDatabaseResourceName"].ShouldBe(DeployOperate.PostgresDatabaseName);
    constants["IngressPortParameterName"].ShouldBe(DeployOperate.IngressPortParameter);
    constants["PasskeyRpHostParameterName"].ShouldBe(AspireDeployParameters.PasskeyRpHostParameter);
    constants["PasskeyRpIdParameterName"].ShouldBe(AspireDeployParameters.PasskeyRpIdParameter);
    constants["PasskeyOriginsParameterName"].ShouldBe(AspireDeployParameters.PasskeyOriginsParameter);
    constants["EntraClientIdParameterName"].ShouldBe(AspireDeployParameters.EntraClientIdParameter);
    constants["EntraTenantIdParameterName"].ShouldBe(AspireDeployParameters.EntraTenantIdParameter);
    constants["EntraPublicOriginParameterName"].ShouldBe(AspireDeployParameters.EntraPublicOriginParameter);
    constants["EntraClientSecretParameterName"].ShouldBe(AspireDeployParameters.EntraClientSecretParameter);
    DeployOperate.PostgresStatefulSet.ShouldBe($"statefulset/{constants["PostgresResourceName"]}-statefulset");

    File.ReadAllText(Path.Combine(appHost, "constants.cs"))
      .ShouldContain("WebServerProjectResourceName = ServiceNames.WebServiceName;");
    string serviceNames = File.ReadAllText(Path.GetFullPath(Path.Combine(
      appHost, "..", "..", "..", "..", "foundation", "foundation-contracts", "configuration", "service-names.cs")));
    ConstantPattern().Matches(serviceNames)
      .Single(match => match.Groups[1].Value == "WebServiceName")
      .Groups[2].Value.ShouldBe(DeployOperate.WebServerResourceName);
    return Task.CompletedTask;
  }

  public static Task ReleaseGuide_Should_List_Deploy_Variables()
  {
    string root = Path.GetFullPath(Path.Combine(AppHostDirectory(), "..", "..", "..", "..", ".."));
    string workflow = File.ReadAllText(Path.Combine(root, ".github", "app-workflows", "workflow.yml"));
    string guide = File.ReadAllText(Path.Combine(root, "skills", "tw-deploy", "references", "release-deploy.md"));
    string deploy = workflow[workflow.IndexOf("client-id: ${{ vars.AZURE_CLIENT_ID", StringComparison.Ordinal)..];
    foreach (System.Text.RegularExpressions.Match match in VariablePattern().Matches(deploy))
    {
      guide.ShouldContain($"`{match.Groups[1].Value}`");
    }

    return Task.CompletedTask;
  }

  [System.Text.RegularExpressions.GeneratedRegex(@"vars\.([A-Z_0-9]+)")]
  private static partial System.Text.RegularExpressions.Regex VariablePattern();

  public static Task IngressPort_Should_BeTheCommittedParameterNotACodeLiteral()
  {
    string appHost = AppHostDirectory();
    string? committed = AspireDeployParameters.ParseAppSettingsParameter(
      File.ReadAllText(Path.Combine(appHost, AspireDeployParameters.AppSettingsFileName)), DeployOperate.IngressPortParameter);
    committed.ShouldNotBeNull();
    DeployKubernetes.ParsePort(committed, "Parameters:ingress-port").Error.ShouldBeNull();

    string program = AppHostSource(appHost);
    program.ShouldContain("builder.Configuration[$\"Parameters:{IngressPortParameterName}\"]");
    IngressPortLiteralPattern().IsMatch(program).ShouldBeFalse("the AppHost passes a literal to AddParameter(IngressPortParameterName, …)");
    program.ShouldContain("WebAuthnOptions__AllowedRpIds__");
    program.ShouldContain("GetOutput(");
    program.ShouldContain("AZURE_CONTAINER_APPS_ENVIRONMENT_DEFAULT_DOMAIN");
    program.ShouldNotContain("ContainerAppDomain");
    program.ShouldContain("PasskeyRpHostParameterName");
    return Task.CompletedTask;
  }

  public static Task SourceMigrations_Should_BeTheFolderTheAppHostTellsEfToWriteTo()
  {
    string appHost = AppHostDirectory();
    string repoRoot = Path.GetFullPath(Path.Combine(appHost, "..", "..", "..", "..", ".."));
    string[] folders = DeployStaleScript.FindSourceMigrationFolders(Path.Combine(appHost, "aspire-app-host.csproj"), repoRoot);

    string program = AppHostSource(appHost);
    program.ShouldContain(".WithMigrationOutputDirectory(\"../../platform/postgres/migrations\")");
    folders.ShouldBe([Path.GetFullPath(Path.Combine(appHost, "..", "..", "..", "web", DeployStaleScript.SourceMigrationsSubpath))]);
    DeployStaleScript.ParseSourceMigrationIds(Directory.EnumerateFiles(folders[0])).ShouldNotBeEmpty();
    return Task.CompletedTask;
  }

  [System.Text.RegularExpressions.GeneratedRegex(@"AddParameter\(\s*IngressPortParameterName\s*,\s*""")]
  private static partial System.Text.RegularExpressions.Regex IngressPortLiteralPattern();

  [System.Text.RegularExpressions.GeneratedRegex(@"const\s+string\s+(\w+)\s*=\s*""([^""]*)""")]
  private static partial System.Text.RegularExpressions.Regex ConstantPattern();

  private static string AppHostSource(string appHostDirectory) =>
    string.Concat(
      Directory.EnumerateFiles(appHostDirectory, "*.cs", SearchOption.TopDirectoryOnly)
        .Order(StringComparer.Ordinal)
        .Select(File.ReadAllText));

  private static string AppHostDirectory()
  {
    for (DirectoryInfo? directoryInfo = new(AppContext.BaseDirectory); directoryInfo is not null; directoryInfo = directoryInfo.Parent)
    {
      string candidate = Path.Combine(directoryInfo.FullName, "source", "container-apps", "aspire", "projects", "aspire-app-host");
      if (File.Exists(Path.Combine(candidate, "constants.cs")))
      {
        return candidate;
      }
    }

    throw new DirectoryNotFoundException("aspire-app-host not found above the test output directory.");
  }
}
