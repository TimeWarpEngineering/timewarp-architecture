#region Purpose
// Pins the two dev-run preflights task 629 added: the Ingress:PublicUrl line and the Chromium dev-certificate commands.
#endregion

#region Design
// PublicUrlPreflight duplicates the key and the AppHost user-secrets id from PasskeyHostDefaults
// and the AppHost csproj; the agreement fact reads both files so a drift fails here. The proxy
// target comes from the AppHost appsettings.Development.json, read the way dev run reads it.
// BrowserCertPreflight's commands use dotnet's own nickname and the PEM name its trust step writes;
// its check is certutil -V -u V (SSL server trust), not -L (nickname present).
#endregion

namespace PublicUrlPreflight_;

internal class Report_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Report_Given_>();

  public static Task SetUrl_Should_NameHostAndProxyTarget()
  {
    (string line, bool warning) = PublicUrlPreflight.Report("https://arch.example.test", 63620);

    warning.ShouldBeFalse();
    line.ShouldBe(
      "Public name: https://arch.example.test. Passkeys are allowed at arch.example.test. Point the proxy at http://localhost:63620 and forward X-Forwarded-Proto and X-Forwarded-Host.");
    return Task.CompletedTask;
  }

  public static Task UnsetUrl_Should_PrintTheOneLineCommand()
  {
    (string line, bool warning) = PublicUrlPreflight.Report(null, 63620);

    warning.ShouldBeFalse();
    line.ShouldContain(PublicUrlPreflight.ReadmeSection);
    line.ShouldEndWith(
      "dotnet user-secrets set \"Ingress:PublicUrl\" \"https://<public host>\" --id " + PublicUrlPreflight.AppHostUserSecretsId);
    return Task.CompletedTask;
  }

  public static Task RelativeOrLocalhostUrl_Should_Warn()
  {
    PublicUrlPreflight.Report("arch.example.test", 63620).Warning.ShouldBeTrue();
    PublicUrlPreflight.Report("https://localhost:63610", 63620).Warning.ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task IpLiteralUrl_Should_WarnAndAddNoPasskeyHost()
  {
    PublicUrlPreflight.PasskeyHost("https://203.0.113.10").ShouldBeNull();
    PublicUrlPreflight.PasskeyHost("https://[2001:db8::1]").ShouldBeNull();
    PublicUrlPreflight.Report("https://203.0.113.10", 63620).Warning.ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task UnreadableSecrets_Should_WarnAndPrintTheCommand()
  {
    (string line, bool warning) = PublicUrlPreflight.UnreadableSecretsReport("exit code 1");

    warning.ShouldBeTrue();
    line.ShouldStartWith("Warning: could not read the AppHost user secrets");
    line.ShouldContain("(exit code 1)");
    line.ShouldNotContain("No public name");
    line.ShouldEndWith(PublicUrlPreflight.SetupCommand(PublicUrlPreflight.HostPlaceholder));
    return Task.CompletedTask;
  }

  public static Task EnvironmentValue_Should_WinOverSecrets()
  {
    const string secretsList = "Other = 1\nIngress:PublicUrl = https://secret.example.test\n";

    PublicUrlPreflight.ReadPublicUrl(null, secretsList).ShouldBe("https://secret.example.test");
    PublicUrlPreflight.ReadPublicUrl(" https://env.example.test ", secretsList).ShouldBe("https://env.example.test");
    PublicUrlPreflight.ReadPublicUrl(null, "Ingress:PublicUrl =  ").ShouldBeNull();
    PublicUrlPreflight.ReadPublicUrl(null, null).ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task HttpPort_Should_ComeFromTheAppHostDevelopmentSettings()
  {
    string repositoryRoot = RepositoryRoot();
    string json = File.ReadAllText(Path.Combine(repositoryRoot, PublicUrlPreflight.AppHostDevelopmentSettingsFile));

    PublicUrlPreflight.ReadHttpPort(json).ShouldNotBeNull().ShouldBeGreaterThan(0);
    PublicUrlPreflight.ReadHttpPort("{ \"Ingress\": { \"HttpPort\": 1234 } }").ShouldBe(1234);
    PublicUrlPreflight.ReadHttpPort("not json").ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task KeyAndId_Should_MatchContractsAndAppHost()
  {
    string repositoryRoot = RepositoryRoot();
    string contracts = File.ReadAllText(Path.Combine(
      repositoryRoot, "source", "container-apps", "web", "features", "identity", "passkey-host-contracts.cs"));
    string appHostProject = File.ReadAllText(Path.Combine(repositoryRoot, "source", "container-apps", "aspire", "projects", "aspire-app-host", "aspire-app-host.csproj"));

    contracts.ShouldContain($"PublicUrlKey = \"{PublicUrlPreflight.PublicUrlName}\"");
    contracts.ShouldContain($"AppHostUserSecretsId = \"{PublicUrlPreflight.AppHostUserSecretsId}\"");
    appHostProject.ShouldContain($"<UserSecretsId>{PublicUrlPreflight.AppHostUserSecretsId}</UserSecretsId>");
    return Task.CompletedTask;
  }

  private static string RepositoryRoot()
  {
    string? directory = AppContext.BaseDirectory;
    while (directory is not null && !File.Exists(Path.Combine(directory, "timewarp-architecture.slnx")))
    {
      directory = Path.GetDirectoryName(directory);
    }

    return directory.ShouldNotBeNull();
  }
}

internal class FixCommands_Given_
{
  private const string Thumbprint = "FA9077E81937D26DE81079A07391610F5CC21892";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FixCommands_Given_>();

  public static Task MissingDatabase_Should_CreateItThenImport()
  {
    BrowserCertPreflight.FixCommands(Thumbprint, nssDbExists: false, pemExists: true).ShouldBe(
    [
      "mkdir -p ~/.pki/nssdb && certutil -d sql:$HOME/.pki/nssdb -N --empty-password",
      "certutil -d sql:$HOME/.pki/nssdb -A -n aspnetcore-localhost-" + Thumbprint
        + " -t \"P,,\" -i ~/.aspnet/dev-certs/trust/aspnetcore-localhost-" + Thumbprint + ".pem",
    ]);
    return Task.CompletedTask;
  }

  public static Task ExistingDatabase_Should_OnlyImport()
  {
    BrowserCertPreflight.FixCommands(Thumbprint, nssDbExists: true, pemExists: true).Count.ShouldBe(1);
    return Task.CompletedTask;
  }

  public static Task MissingPem_Should_TrustFirst()
  {
    BrowserCertPreflight.FixCommands(Thumbprint, nssDbExists: true, pemExists: false)[0].ShouldBe("dotnet dev-certs https --trust");
    return Task.CompletedTask;
  }

  public static Task NoCertificate_Should_PrintTrustCommandAndNameTheNextRun()
  {
    IReadOnlyList<string> lines = BrowserCertPreflight.NoCertificateLines;

    lines[0].ShouldStartWith("Warning: Chromium browsers");
    lines[1].ShouldBe("dotnet dev-certs https --trust");
    lines[2].ShouldContain("next dev run prints the certutil commands");
    return Task.CompletedTask;
  }

  public static Task Verify_Should_CheckSslServerTrustNotNicknamePresence()
  {
    BrowserCertPreflight.VerifyArguments("/home/user/.pki/nssdb", Thumbprint).ShouldBe(
      ["-d", "sql:/home/user/.pki/nssdb", "-V", "-u", "V", "-n", "aspnetcore-localhost-" + Thumbprint]);
    return Task.CompletedTask;
  }

  public static Task Paths_Should_UseDotnetNames()
  {
    BrowserCertPreflight.PemPath("/home/user", Thumbprint.ToLowerInvariant())
      .ShouldBe("/home/user/.aspnet/dev-certs/trust/aspnetcore-localhost-" + Thumbprint + ".pem");
    BrowserCertPreflight.NssDbDirectory("/home/user").ShouldBe("/home/user/.pki/nssdb");
    return Task.CompletedTask;
  }
}
