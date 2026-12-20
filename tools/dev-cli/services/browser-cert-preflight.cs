#region Purpose
// Check Chromium's Linux trust for the ASP.NET certificate served by the dashboard and app.
#endregion

#region Design
// Chromium crypto/nss_util.cc and docs/linux/cert_management.md (146+) prefer an existing
// ~/.pki/nssdb directory, then XDG_DATA_HOME/pki/nssdb. Only probe the installed Chromium
// version for a fresh profile. Unknown versions default to modern to avoid shadowing XDG.
// SDK 11.0.101 dev-certs --trust skips modern NSS. Setting DOTNET_DEV_CERTS_NSSDB_PATHS
// on Aspire replaces default discovery (including Firefox), so leave it to the caller.
// To match Kestrel, select the unexpired certificate with DevCertificateOid and the latest NotAfter.
// Import with dotnet's NSS nickname aspnetcore-localhost-<THUMBPRINT> and trust flags "P,,".
// A stale entry can verify, so compare thumbprints first. UnixCertificateManager uses certutil -V -u V
// for Chromium SSL server trust. A successful -L -n alone only confirms the nickname exists.
// With no certificate, NoCertificateLines prints dotnet dev-certs https --trust and explains that
// the next dev run will print any needed certutil commands. Preflight never applies the repairs.
#endregion

namespace DevCli.Services;

internal static class BrowserCertPreflight
{
  internal const string DevCertificateOid = "1.3.6.1.4.1.311.84.1.1";
  internal const string NssDbPathsEnvironmentVariable = "DOTNET_DEV_CERTS_NSSDB_PATHS";

  internal const string CertutilMissing =
    "certutil is not installed: install the NSS tools first (Arch: nss, Debian/Ubuntu: libnss3-tools, Fedora: nss-tools).";

  internal static async Task<string?> ResolveAsync(string home, string? dataHome, string? paths, Func<Task<int?>> readMajor)
  {
    if (!string.IsNullOrWhiteSpace(paths)) return null;
    string legacy = Path.Combine(home, ".pki", "nssdb");
    if (Directory.Exists(legacy)) return legacy;

    string data = Path.IsPathFullyQualified(dataHome ?? "") ? dataHome! : Path.Combine(home, ".local", "share");
    string modern = Path.Combine(data, "pki", "nssdb");
    if (Directory.Exists(modern)) return modern;
    return await readMajor() is > 0 and < 146 ? legacy : modern;
  }

  internal static async Task<int?> ChromiumMajorAsync(CancellationToken cancellationToken)
  {
    try
    {
      CommandOutput versionCommandOutput = await Shell.Builder("chromium").WithArguments("--version")
        .WithNoValidation().CaptureAsync(cancellationToken);
      string[] parts = versionCommandOutput.Stdout.Split(' ', StringSplitOptions.RemoveEmptyEntries);
      if (versionCommandOutput.Success && parts.Length >= 2 && int.TryParse(parts[1].Split('.')[0], out int major)) return major;
    }
    catch (System.ComponentModel.Win32Exception)
    {
      return null;
    }

    return null;
  }

  internal static string Nickname(string thumbprint) => "aspnetcore-localhost-" + thumbprint.ToUpperInvariant();

  internal static string PemPath(string home, string thumbprint) =>
    Path.Combine(home, ".aspnet", "dev-certs", "trust", Nickname(thumbprint) + ".pem");

  internal static IReadOnlyList<string> NoCertificateLines(string database) =>
  [
    $"Warning: Chromium browsers may reject dashboard and app HTTPS. No current ASP.NET dev certificate to check in {database}. Run once:",
    "dotnet dev-certs https --trust",
    $"The next dev run prints the certutil commands if needed for {database}.",
  ];

  internal static async Task<bool> IsTrustedAsync(string database, string thumbprint, CancellationToken cancellationToken)
  {
    string nickname = Nickname(thumbprint);
    CommandOutput exportCommandOutput = await Shell.Builder("certutil")
      .WithArguments("-d", "sql:" + database, "-L", "-n", nickname, "-a")
      .WithNoValidation().CaptureAsync(cancellationToken);
    if (!exportCommandOutput.Success) return false;

    using var x509Certificate2 = System.Security.Cryptography.X509Certificates.X509Certificate2.CreateFromPem(exportCommandOutput.Stdout);
    if (!x509Certificate2.Thumbprint.Equals(thumbprint, StringComparison.OrdinalIgnoreCase)) return false;

    CommandOutput verifyCommandOutput = await Shell.Builder("certutil")
      .WithArguments("-d", "sql:" + database, "-V", "-u", "V", "-n", nickname)
      .WithNoValidation().CaptureAsync(cancellationToken);
    return verifyCommandOutput.Success;
  }

  internal static IReadOnlyList<string> FixCommands(string database, string thumbprint, bool nssDbExists, bool pemExists)
  {
    List<string> commands = [];
    if (!pemExists) commands.Add("dotnet dev-certs https --trust");

    string quoted = "'" + database.Replace("'", "'\\''", StringComparison.Ordinal) + "'";
    if (!nssDbExists)
    {
      commands.Add($"mkdir -p {quoted} && certutil -d sql:{quoted} -N --empty-password");
    }

    string nickname = Nickname(thumbprint);
    commands.Add($"certutil -d sql:{quoted} -A -n {nickname} -t \"P,,\" -i \"$HOME/.aspnet/dev-certs/trust/{nickname}.pem\"");
    return commands;
  }
}
