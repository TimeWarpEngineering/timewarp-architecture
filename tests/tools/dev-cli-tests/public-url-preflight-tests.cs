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

  public static async Task Profile_Should_RespectLegacyAndNeverShadowModern()
  {
    DirectoryInfo homeDirectoryInfo = Directory.CreateTempSubdirectory();
    try
    {
      string legacy = Path.Combine(homeDirectoryInfo.FullName, ".pki", "nssdb");
      string data = Path.Combine(homeDirectoryInfo.FullName, "custom data");
      string modern = Path.Combine(data, "pki", "nssdb");
      Task<string?> Resolve(int? major) =>
        BrowserCertPreflight.ResolveAsync(homeDirectoryInfo.FullName, data, null, () => Task.FromResult(major));

      (await Resolve(145)).ShouldBe(legacy);
      (await Resolve(146)).ShouldBe(modern);
      (await Resolve(null)).ShouldBe(modern);
      (await BrowserCertPreflight.ResolveAsync(homeDirectoryInfo.FullName, null, null, () => Task.FromResult<int?>(159)))
        .ShouldBe(Path.Combine(homeDirectoryInfo.FullName, ".local", "share", "pki", "nssdb"));
      (await BrowserCertPreflight.ResolveAsync(homeDirectoryInfo.FullName, data, "custom", () => throw new InvalidOperationException()))
        .ShouldBeNull();

      Directory.CreateDirectory(modern);
      (await Resolve(159)).ShouldBe(modern);
      Directory.Exists(legacy).ShouldBeFalse();
      Directory.CreateDirectory(legacy);
      (await Resolve(159)).ShouldBe(legacy);
      Directory.Delete(modern);
      (await Resolve(159)).ShouldBe(legacy);
    }
    finally
    {
      homeDirectoryInfo.Delete(recursive: true);
    }
  }

  public static Task Repairs_Should_UseOneQuotedDatabaseAndPreserveExistingTrust()
  {
    const string database = "/custom data/pki/nssdb";
    BrowserCertPreflight.FixCommands(database, Thumbprint, nssDbExists: false, pemExists: true).ShouldBe(
    [
      "mkdir -p '/custom data/pki/nssdb' && certutil -d sql:'/custom data/pki/nssdb' -N --empty-password",
      "certutil -d sql:'/custom data/pki/nssdb' -A -n aspnetcore-localhost-" + Thumbprint
        + " -t \"P,,\" -i \"$HOME/.aspnet/dev-certs/trust/aspnetcore-localhost-" + Thumbprint + ".pem\"",
    ]);
    BrowserCertPreflight.FixCommands(database, Thumbprint, true, true).Count.ShouldBe(1);
    BrowserCertPreflight.FixCommands(database, Thumbprint, true, false)[0].ShouldBe("dotnet dev-certs https --trust");
    IReadOnlyList<string> lines = BrowserCertPreflight.NoCertificateLines(database);
    lines[0].ShouldContain(database);
    lines[1].ShouldBe("dotnet dev-certs https --trust");
    lines[2].ShouldContain(database);
    BrowserCertPreflight.PemPath("/home/user", Thumbprint.ToLowerInvariant())
      .ShouldBe("/home/user/.aspnet/dev-certs/trust/aspnetcore-localhost-" + Thumbprint + ".pem");
    return Task.CompletedTask;
  }

  public static async Task IsolatedNss_Should_RequireCurrentFingerprintAndServerTrust()
  {
    if (!OperatingSystem.IsLinux() || !File.Exists("/usr/bin/certutil")) return;

    DirectoryInfo databaseDirectoryInfo = Directory.CreateTempSubdirectory();
    try
    {
      using RSA rsa = RSA.Create(2048);
      var certificateRequest = new System.Security.Cryptography.X509Certificates.CertificateRequest(
        "CN=localhost", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
      using System.Security.Cryptography.X509Certificates.X509Certificate2 x509Certificate2 = certificateRequest.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddDays(1));
      string pem = Path.Combine(databaseDirectoryInfo.FullName, "test.pem");
      await File.WriteAllTextAsync(pem, x509Certificate2.ExportCertificatePem());
      string nickname = BrowserCertPreflight.Nickname(x509Certificate2.Thumbprint);
      async Task Certutil(params string[] arguments)
      {
        CommandOutput commandOutput = await Shell.Builder("certutil").WithArguments(["-d", "sql:" + databaseDirectoryInfo.FullName, .. arguments])
          .WithNoValidation().CaptureAsync();
        commandOutput.Success.ShouldBeTrue(commandOutput.Stderr);
      }

      Task<bool> Trusted(string fingerprint) =>
        BrowserCertPreflight.IsTrustedAsync(databaseDirectoryInfo.FullName, fingerprint, CancellationToken.None);

      await Certutil("-N", "--empty-password");
      (await Trusted(x509Certificate2.Thumbprint)).ShouldBeFalse();
      await Certutil("-A", "-n", nickname, "-t", ",,", "-i", pem);
      (await Trusted(x509Certificate2.Thumbprint)).ShouldBeFalse();
      await Certutil("-M", "-n", nickname, "-t", "P,,");
      (await Trusted(x509Certificate2.Thumbprint)).ShouldBeTrue();
      await Certutil("-D", "-n", nickname);
      await Certutil("-A", "-n", BrowserCertPreflight.Nickname(Thumbprint), "-t", "P,,", "-i", pem);
      (await Trusted(Thumbprint)).ShouldBeFalse();
    }
    finally
    {
      databaseDirectoryInfo.Delete(recursive: true);
    }
  }
}
