#region Purpose
// Loads or creates the agent key from the OS keychain when possible, otherwise a 0600 PEM file.
#endregion

#region Design
// --key-file always uses a file (or stdin). With no --key-file, TIMEWARP_AGENT_KEY_CUSTODY=file
// forces the default PEM path so tests and operators can skip the keychain. Otherwise Create/Load
// try IOsAgentKeyStore and fall back to ~/.config/timewarp/agent-identity/default.pem with a
// warning. The sidecar token store still sits beside that default path even when the private key
// lives in the OS store, so whoami can find the bearer.
#endregion

namespace AgentIdentityCli.Services;

internal enum AgentKeyCustodyKind
{
  File,
  StandardInput,
  OsKeychain,
}

internal sealed class AgentKeyLocation
{
  public AgentKeyLocation(AgentKeyCustodyKind agentKeyCustodyKind, string display, string storeKeyFilePath, bool usedFileFallback)
  {
    AgentKeyCustodyKind = agentKeyCustodyKind;
    Display = display;
    StoreKeyFilePath = storeKeyFilePath;
    UsedFileFallback = usedFileFallback;
  }

  public AgentKeyCustodyKind AgentKeyCustodyKind { get; }

  public string Display { get; }

  public string StoreKeyFilePath { get; }

  public bool UsedFileFallback { get; }

  public bool UsesStore => AgentKeyCustodyKind != AgentKeyCustodyKind.StandardInput;
}

internal sealed class AgentKeyCustody
{
  public const string FileFallbackEnvironmentVariable = "TIMEWARP_AGENT_KEY_CUSTODY";
  public const string FileFallbackEnvironmentValue = "file";
  public const string FileFallbackWarning =
    "OS keychain is not available; writing a PEM file with owner-only permissions. Set TIMEWARP_AGENT_KEY_CUSTODY=file to skip this warning.";

  private readonly PathDefaults PathDefaults;
  private readonly IOsAgentKeyStore OsAgentKeyStore;

  public AgentKeyCustody(PathDefaults pathDefaults, IOsAgentKeyStore osAgentKeyStore)
  {
    PathDefaults = pathDefaults;
    OsAgentKeyStore = osAgentKeyStore;
  }

  public static bool ForceFileFallback() =>
    string.Equals(
      Environment.GetEnvironmentVariable(FileFallbackEnvironmentVariable),
      FileFallbackEnvironmentValue,
      StringComparison.OrdinalIgnoreCase);

  public AgentKeyPair Load(string? keyFileOption, Func<string?> readStandardInputLine, out AgentKeyLocation agentKeyLocation)
  {
    if (!string.IsNullOrWhiteSpace(keyFileOption) || ForceFileFallback() || !OsAgentKeyStore.IsAvailable)
    {
      string keyFile = string.IsNullOrWhiteSpace(keyFileOption) ? PathDefaults.DefaultKeyFilePath : keyFileOption;
      agentKeyLocation = LocationForFile(keyFile, usedFileFallback: string.IsNullOrWhiteSpace(keyFileOption) && !ForceFileFallback());
      return AgentKeyFile.Load(keyFile, readStandardInputLine);
    }

    if (OsAgentKeyStore.TryOpen(OsAgentKeyStores.DefaultName, out AgentKeyPair? agentKeyPair))
    {
      agentKeyLocation = OsLocation();
      return agentKeyPair;
    }

    string fallbackFile = PathDefaults.DefaultKeyFilePath;
    agentKeyLocation = LocationForFile(fallbackFile, usedFileFallback: true);
    return AgentKeyFile.Load(fallbackFile, readStandardInputLine);
  }

  public AgentKeyPair Create(string? keyFileOption, bool force, out AgentKeyLocation agentKeyLocation)
  {
    if (!string.IsNullOrWhiteSpace(keyFileOption) || ForceFileFallback() || !OsAgentKeyStore.IsAvailable)
    {
      string keyFile = string.IsNullOrWhiteSpace(keyFileOption) ? PathDefaults.DefaultKeyFilePath : keyFileOption;
      bool usedFileFallback = string.IsNullOrWhiteSpace(keyFileOption) && !ForceFileFallback() && !OsAgentKeyStore.IsAvailable;
      using AgentKeyPair generatedAgentKeyPair = AgentKeyPair.Generate();
      AgentKeyFile.Write(keyFile, generatedAgentKeyPair.ExportPkcs8Pem(), force);
      agentKeyLocation = LocationForFile(keyFile, usedFileFallback);
      return AgentKeyFile.Load(keyFile, static () => null);
    }

    if (!OsAgentKeyStore.TryCreate(OsAgentKeyStores.DefaultName, force, out AgentKeyPair? agentKeyPair))
    {
      string keyFile = PathDefaults.DefaultKeyFilePath;
      using AgentKeyPair generatedAgentKeyPair = AgentKeyPair.Generate();
      AgentKeyFile.Write(keyFile, generatedAgentKeyPair.ExportPkcs8Pem(), force);
      agentKeyLocation = LocationForFile(keyFile, usedFileFallback: true);
      return AgentKeyFile.Load(keyFile, static () => null);
    }

    agentKeyLocation = OsLocation();
    return agentKeyPair;
  }

  private AgentKeyLocation OsLocation() =>
    new(
      AgentKeyCustodyKind.OsKeychain,
      "OS keychain (" + OsAgentKeyStores.ServiceName + "/" + OsAgentKeyStores.DefaultName + ")",
      PathDefaults.DefaultKeyFilePath,
      usedFileFallback: false);

  private AgentKeyLocation LocationForFile(string keyFile, bool usedFileFallback)
  {
    if (AgentKeyFile.IsStandardInput(keyFile))
    {
      return new AgentKeyLocation(AgentKeyCustodyKind.StandardInput, "standard input", keyFile, usedFileFallback);
    }

    return new AgentKeyLocation(AgentKeyCustodyKind.File, Path.GetFullPath(keyFile), keyFile, usedFileFallback);
  }
}
