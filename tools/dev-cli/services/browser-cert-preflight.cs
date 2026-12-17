#region Purpose
// Decides what `dev run` prints when a Chromium browser on Linux will not trust the ASP.NET dev certificate.
#endregion

#region Design
// Task 629. `aspire run` prints "Trusting certificates..." and trusts the ASP.NET dev certificate
// the dashboard and the ingress serve (CN=localhost, the one in the CurrentUser My store with the
// dev-cert marker extension). On Linux that trust is the OpenSSL directory
// ~/.aspnet/dev-certs/trust plus any NSS database that ALREADY exists (UnixCertificateManager
// GetNssDbs checks Directory.Exists for ~/.pki/nssdb, the snap Chromium path and Firefox
// profiles). Chromium browsers (Chrome, Brave, Edge) read only ~/.pki/nssdb. When that folder is
// missing the trust step skips it and its check still reports full trust, so the dashboard shows
// NET::ERR_CERT_AUTHORITY_INVALID. Checked against SDK 11.0.101 and Aspire CLI 17.0.1 on twe-002.
// dev run does not edit the user's certificate databases. It warns and prints the commands: create
// the database when it is missing, then import the PEM the trust step wrote
// (~/.aspnet/dev-certs/trust/aspnetcore-localhost-<thumbprint>.pem) under the nickname dotnet
// itself uses (aspnetcore-localhost-<thumbprint>) with trust "P,,", the flags dotnet's own import
// uses. The database counts as trusting the certificate only when
// `certutil -d sql:~/.pki/nssdb -V -u V -n <nickname>` succeeds (VerifyArguments): verify for SSL
// server use, the check UnixCertificateManager makes for Chromium. `-L -n` only proves the
// nickname is there, whatever its trust flags, and is dotnet's Firefox check. A missing PEM adds
// `dotnet dev-certs https --trust` first. DOTNET_DEV_CERTS_NSSDB_PATHS set means the user chose
// the databases, so dev run says nothing.
// The certificate is the newest-NotAfter one with DevCertificateOid, the one Kestrel picks. With
// no current one (a first Linux run, before `aspire run` creates it) there is no thumbprint to
// name, so NoCertificateLines prints the warning, `dotnet dev-certs https --trust`, and says the
// next dev run prints the certutil lines (task 629 review round 1 M2).
#endregion

namespace DevCli.Services;

internal static class BrowserCertPreflight
{
  internal const string DevCertificateOid = "1.3.6.1.4.1.311.84.1.1";

  internal const string NssDbPathsEnvironmentVariable = "DOTNET_DEV_CERTS_NSSDB_PATHS";

  internal const string Lead =
    "Warning: Chromium browsers (Chrome, Brave, Edge) will show ERR_CERT_AUTHORITY_INVALID for the dashboard: "
    + "the dev certificate is not in ~/.pki/nssdb (Aspire's \"Trusting certificates\" only covers an NSS database that already exists). "
    + "Run once, then restart the browser:";

  internal const string CertutilMissing =
    "certutil is not installed: install the NSS tools first (Arch: nss, Debian/Ubuntu: libnss3-tools, Fedora: nss-tools).";

  internal static string NssDbDirectory(string home) => Path.Combine(home, ".pki", "nssdb");

  internal static string Nickname(string thumbprint) => "aspnetcore-localhost-" + thumbprint.ToUpperInvariant();

  internal static string PemPath(string home, string thumbprint) =>
    Path.Combine(home, ".aspnet", "dev-certs", "trust", Nickname(thumbprint) + ".pem");

  internal static IReadOnlyList<string> NoCertificateLines =>
  [
    "Warning: Chromium browsers (Chrome, Brave, Edge) may show ERR_CERT_AUTHORITY_INVALID for the dashboard: "
      + "there is no current ASP.NET dev certificate yet, so dev run cannot check ~/.pki/nssdb. Run once:",
    "dotnet dev-certs https --trust",
    "The next dev run prints the certutil commands that add the certificate to ~/.pki/nssdb.",
  ];

  internal static string[] VerifyArguments(string nssDbDirectory, string thumbprint) =>
    ["-d", "sql:" + nssDbDirectory, "-V", "-u", "V", "-n", Nickname(thumbprint)];

  internal static IReadOnlyList<string> FixCommands(string thumbprint, bool nssDbExists, bool pemExists)
  {
    List<string> commands = [];
    if (!pemExists)
    {
      commands.Add("dotnet dev-certs https --trust");
    }

    if (!nssDbExists)
    {
      commands.Add("mkdir -p ~/.pki/nssdb && certutil -d sql:$HOME/.pki/nssdb -N --empty-password");
    }

    commands.Add(
      "certutil -d sql:$HOME/.pki/nssdb -A -n " + Nickname(thumbprint)
      + " -t \"P,,\" -i ~/.aspnet/dev-certs/trust/" + Nickname(thumbprint) + ".pem");
    return commands;
  }
}
