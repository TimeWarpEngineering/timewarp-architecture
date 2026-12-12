#region Purpose
// Platform agent-key stores: Windows CNG, macOS Keychain, Linux Secret Service, or unavailable.
#endregion

#region Design
// Windows creates a named ECDSA P-256 CNG key that is not exportable. macOS and Linux store
// PKCS#8 PEM in the user keychain / Secret Service (exportable: those APIs do not offer a
// non-exportable P-256 slot this CLI can use without extra native libraries). IsAvailable is
// false when the platform tool is missing so AgentKeyCustody can fall back to a 0600 file.
// TIMEWARP_AGENT_KEY_CUSTODY=file skips this store entirely (tests and operators who want PEM).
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

      using CngKey existingCngKey = CngKey.Open(keyName);
      existingCngKey.Delete();
    }

    var cngKeyCreationParameters = new CngKeyCreationParameters
    {
      ExportPolicy = CngExportPolicies.None,
      KeyUsage = CngKeyUsages.Signing,
      Provider = CngProvider.MicrosoftSoftwareKeyStorageProvider,
    };
    CngKey cngKey = CngKey.Create(CngAlgorithm.ECDsaP256, keyName, cngKeyCreationParameters);
    agentKeyPair = AgentKeyPair.FromEcdsa(new ECDsaCng(cngKey));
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

    CngKey cngKey = CngKey.Open(keyName);
    agentKeyPair = AgentKeyPair.FromEcdsa(new ECDsaCng(cngKey));
    return true;
  }

  private static string KeyName(string name) => OsAgentKeyStores.ServiceName + "-" + name;
}

internal sealed class MacOsKeychainAgentKeyStore : IOsAgentKeyStore
{
  public bool IsAvailable => OperatingSystem.IsMacOS() && File.Exists("/usr/bin/security");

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

    AgentKeyPair createdAgentKeyPair = AgentKeyPair.Generate();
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
    return Run(
      "/usr/bin/security",
      ["add-generic-password", "-U", "-a", name, "-s", OsAgentKeyStores.ServiceName, "-w", payload],
      out _) == 0;
  }

  private static bool TryReadPem(string name, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? pem)
  {
    pem = null;
    if (Run("/usr/bin/security", ["find-generic-password", "-a", name, "-s", OsAgentKeyStores.ServiceName, "-w"], out string stdout) != 0)
    {
      return false;
    }

    try
    {
      pem = Encoding.UTF8.GetString(Convert.FromBase64String(stdout.Trim()));
      return pem.Contains("PRIVATE KEY", StringComparison.Ordinal);
    }
    catch (FormatException)
    {
      return false;
    }
  }

  private static int Run(string fileName, IReadOnlyList<string> arguments, out string stdout)
  {
    var processStartInfo = new ProcessStartInfo
    {
      FileName = fileName,
      RedirectStandardOutput = true,
      RedirectStandardError = true,
      UseShellExecute = false,
    };
    foreach (string argument in arguments)
    {
      processStartInfo.ArgumentList.Add(argument);
    }

    using var process = Process.Start(processStartInfo);
    if (process is null)
    {
      stdout = string.Empty;
      return 1;
    }

    stdout = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    return process.ExitCode;
  }
}

internal sealed class LinuxSecretServiceAgentKeyStore : IOsAgentKeyStore
{
  public bool IsAvailable => OperatingSystem.IsLinux() && OnPath("secret-tool");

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

    AgentKeyPair createdAgentKeyPair = AgentKeyPair.Generate();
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
    var processStartInfo = new ProcessStartInfo
    {
      FileName = "secret-tool",
      RedirectStandardInput = true,
      RedirectStandardOutput = true,
      RedirectStandardError = true,
      UseShellExecute = false,
    };
    processStartInfo.ArgumentList.Add("store");
    processStartInfo.ArgumentList.Add("--label=TimeWarp agent identity");
    processStartInfo.ArgumentList.Add("service");
    processStartInfo.ArgumentList.Add(OsAgentKeyStores.ServiceName);
    processStartInfo.ArgumentList.Add("account");
    processStartInfo.ArgumentList.Add(name);

    using var process = Process.Start(processStartInfo);
    if (process is null)
    {
      return false;
    }

    process.StandardInput.Write(pem);
    process.StandardInput.Close();
    process.WaitForExit();
    return process.ExitCode == 0;
  }

  private static bool TryReadPem(string name, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? pem)
  {
    pem = null;
    var processStartInfo = new ProcessStartInfo
    {
      FileName = "secret-tool",
      RedirectStandardOutput = true,
      RedirectStandardError = true,
      UseShellExecute = false,
    };
    processStartInfo.ArgumentList.Add("lookup");
    processStartInfo.ArgumentList.Add("service");
    processStartInfo.ArgumentList.Add(OsAgentKeyStores.ServiceName);
    processStartInfo.ArgumentList.Add("account");
    processStartInfo.ArgumentList.Add(name);

    using var process = Process.Start(processStartInfo);
    if (process is null)
    {
      return false;
    }

    string stdout = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    if (process.ExitCode != 0 || !stdout.Contains("PRIVATE KEY", StringComparison.Ordinal))
    {
      return false;
    }

    pem = stdout;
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
