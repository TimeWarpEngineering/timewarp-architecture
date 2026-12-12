#region Purpose
// Platform agent-key stores: Windows CNG, macOS Keychain, Linux Secret Service, or unavailable.
#endregion

#region Design
// Windows creates a named ECDSA P-256 CNG key that is not exportable. macOS and Linux store
// PKCS#8 PEM in the user keychain / Secret Service (exportable: those APIs do not offer a
// non-exportable P-256 slot this CLI can use without extra native libraries). IsAvailable is
// false when the platform tool is missing so AgentKeyCustody can fall back to a 0600 file.
// TIMEWARP_AGENT_KEY_CUSTODY=file skips this store entirely (tests and operators who want PEM).
// The private key never goes on a command line, where any local process could read it from the
// process table. Linux pipes the PEM to secret-tool store on stdin. macOS sends the whole
// add-generic-password command to "security -i" on stdin (the base64 payload has no spaces to
// quote), and since interactive mode can exit 0 after a failed command, the write is confirmed
// by reading the item back. Windows CNG never exports the key at all.
// Windows: ECDsaCng(CngKey) duplicates the key handle, so the opened CngKey is disposed, and the
// ECDsaCng is handed to AgentKeyPair (which owns it) or disposed if that hand-off throws.
// Child processes run through TimeWarp.Amuru (Process is banned in this repo). The store
// interface is synchronous and this is a console CLI with no synchronization context, so
// OsStoreProcess blocks on CaptureAsync.
#endregion

namespace AgentIdentityCli.Services;

internal interface IOsAgentKeyStore
{
  bool IsAvailable { get; }

  bool TryCreate(string name, bool force, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out AgentKeyPair? agentKeyPair);

  bool TryOpen(string name, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out AgentKeyPair? agentKeyPair);
}

internal static class OsAgentKeyStores
{
  public const string DefaultName = "default";
  public const string ServiceName = "timewarp-agent-identity";

  public static IOsAgentKeyStore Create()
  {
    if (OperatingSystem.IsWindows())
    {
      return new WindowsCngAgentKeyStore();
    }

    if (OperatingSystem.IsMacOS())
    {
      return new MacOsKeychainAgentKeyStore();
    }

    if (OperatingSystem.IsLinux())
    {
      return new LinuxSecretServiceAgentKeyStore();
    }

    return new UnavailableOsAgentKeyStore();
  }
}

internal static class OsStoreProcess
{
  public static CommandOutput Capture(string executable, string[] arguments, string? standardInput = null)
  {
    ShellBuilder shellBuilder = Shell.Builder(executable)
      .WithArguments(arguments)
      .WithNoValidation();
    if (standardInput is not null)
    {
      shellBuilder = shellBuilder.WithStandardInput(standardInput);
    }

    return shellBuilder.CaptureAsync().GetAwaiter().GetResult();
  }
}

internal sealed class UnavailableOsAgentKeyStore : IOsAgentKeyStore
{
  public bool IsAvailable => false;

  public bool TryCreate(string name, bool force, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out AgentKeyPair? agentKeyPair)
  {
    agentKeyPair = null;
    return false;
  }

  public bool TryOpen(string name, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out AgentKeyPair? agentKeyPair)
  {
    agentKeyPair = null;
    return false;
  }
}

internal sealed class WindowsCngAgentKeyStore : IOsAgentKeyStore
{
  public bool IsAvailable => OperatingSystem.IsWindows();

  public bool TryCreate(string name, bool force, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out AgentKeyPair? agentKeyPair)
  {
    agentKeyPair = null;
    if (!OperatingSystem.IsWindows())
    {
      return false;
    }

    string keyName = KeyName(name);
    if (CngKey.Exists(keyName))
    {
      if (!force)
      {
        throw new InvalidOperationException($"OS key {keyName} already exists. Pass --force to overwrite.");
      }

      using var existingCngKey = CngKey.Open(keyName);
      existingCngKey.Delete();
    }

    var cngKeyCreationParameters = new CngKeyCreationParameters
    {
      ExportPolicy = CngExportPolicies.None,
      KeyUsage = CngKeyUsages.Signing,
      Provider = CngProvider.MicrosoftSoftwareKeyStorageProvider,
    };
    using var cngKey = CngKey.Create(CngAlgorithm.ECDsaP256, keyName, cngKeyCreationParameters);
    agentKeyPair = ToAgentKeyPair(cngKey);
    return true;
  }

  public bool TryOpen(string name, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out AgentKeyPair? agentKeyPair)
  {
    agentKeyPair = null;
    if (!OperatingSystem.IsWindows())
    {
      return false;
    }

    string keyName = KeyName(name);
    if (!CngKey.Exists(keyName))
    {
      return false;
    }

    using var cngKey = CngKey.Open(keyName);
    agentKeyPair = ToAgentKeyPair(cngKey);
    return true;
  }

  [System.Runtime.Versioning.SupportedOSPlatform("windows")]
  private static AgentKeyPair ToAgentKeyPair(CngKey cngKey)
  {
    ECDsaCng? ecDsaCng = null;
    try
    {
      ecDsaCng = new ECDsaCng(cngKey);
      var agentKeyPair = AgentKeyPair.FromEcdsa(ecDsaCng);
      ecDsaCng = null;
      return agentKeyPair;
    }
    finally
    {
      ecDsaCng?.Dispose();
    }
  }

  private static string KeyName(string name) => OsAgentKeyStores.ServiceName + "-" + name;
}

internal sealed class MacOsKeychainAgentKeyStore : IOsAgentKeyStore
{
  private const string SecurityPath = "/usr/bin/security";

  public bool IsAvailable => OperatingSystem.IsMacOS() && File.Exists(SecurityPath);

  public bool TryCreate(string name, bool force, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out AgentKeyPair? agentKeyPair)
  {
    agentKeyPair = null;
    if (!IsAvailable)
    {
      return false;
    }

    if (!force && TryReadPem(name, out _))
    {
      throw new InvalidOperationException($"OS keychain item {OsAgentKeyStores.ServiceName}/{name} already exists. Pass --force to overwrite.");
    }

    var createdAgentKeyPair = AgentKeyPair.Generate();
    if (!TryWritePem(name, createdAgentKeyPair.ExportPkcs8Pem()))
    {
      createdAgentKeyPair.Dispose();
      return false;
    }

    agentKeyPair = createdAgentKeyPair;
    return true;
  }

  public bool TryOpen(string name, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out AgentKeyPair? agentKeyPair)
  {
    agentKeyPair = null;
    if (!IsAvailable || !TryReadPem(name, out string? pem))
    {
      return false;
    }

    agentKeyPair = AgentKeyPair.FromPem(pem);
    return true;
  }

  private static bool TryWritePem(string name, string pem)
  {
    string payload = Convert.ToBase64String(Encoding.UTF8.GetBytes(pem));
    string command = $"add-generic-password -U -a {name} -s {OsAgentKeyStores.ServiceName} -w {payload}\n";
    if (!OsStoreProcess.Capture(SecurityPath, ["-i"], command).Success)
    {
      return false;
    }

    return TryReadPem(name, out string? storedPem) && string.Equals(storedPem, pem, StringComparison.Ordinal);
  }

  private static bool TryReadPem(string name, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? pem)
  {
    pem = null;
    CommandOutput commandOutput = OsStoreProcess.Capture(
      SecurityPath,
      ["find-generic-password", "-a", name, "-s", OsAgentKeyStores.ServiceName, "-w"]);
    if (!commandOutput.Success)
    {
      return false;
    }

    try
    {
      pem = Encoding.UTF8.GetString(Convert.FromBase64String(commandOutput.Stdout.Trim()));
      return pem.Contains("PRIVATE KEY", StringComparison.Ordinal);
    }
    catch (FormatException)
    {
      return false;
    }
  }
}

internal sealed class LinuxSecretServiceAgentKeyStore : IOsAgentKeyStore
{
  private const string SecretToolName = "secret-tool";

  public bool IsAvailable => OperatingSystem.IsLinux() && OnPath(SecretToolName);

  public bool TryCreate(string name, bool force, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out AgentKeyPair? agentKeyPair)
  {
    agentKeyPair = null;
    if (!IsAvailable)
    {
      return false;
    }

    if (!force && TryReadPem(name, out _))
    {
      throw new InvalidOperationException($"OS secret {OsAgentKeyStores.ServiceName}/{name} already exists. Pass --force to overwrite.");
    }

    var createdAgentKeyPair = AgentKeyPair.Generate();
    if (!TryWritePem(name, createdAgentKeyPair.ExportPkcs8Pem()))
    {
      createdAgentKeyPair.Dispose();
      return false;
    }

    agentKeyPair = createdAgentKeyPair;
    return true;
  }

  public bool TryOpen(string name, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out AgentKeyPair? agentKeyPair)
  {
    agentKeyPair = null;
    if (!IsAvailable || !TryReadPem(name, out string? pem))
    {
      return false;
    }

    agentKeyPair = AgentKeyPair.FromPem(pem);
    return true;
  }

  private static bool TryWritePem(string name, string pem) =>
    OsStoreProcess.Capture(
      SecretToolName,
      ["store", "--label=TimeWarp agent identity", "service", OsAgentKeyStores.ServiceName, "account", name],
      pem).Success;

  private static bool TryReadPem(string name, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? pem)
  {
    pem = null;
    CommandOutput commandOutput = OsStoreProcess.Capture(
      SecretToolName,
      ["lookup", "service", OsAgentKeyStores.ServiceName, "account", name]);
    if (!commandOutput.Success || !commandOutput.Stdout.Contains("PRIVATE KEY", StringComparison.Ordinal))
    {
      return false;
    }

    pem = commandOutput.Stdout;
    return true;
  }

  private static bool OnPath(string fileName)
  {
    string? path = Environment.GetEnvironmentVariable("PATH");
    if (string.IsNullOrEmpty(path))
    {
      return false;
    }

    foreach (string directory in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
    {
      if (File.Exists(Path.Combine(directory, fileName)))
      {
        return true;
      }
    }

    return false;
  }
}
