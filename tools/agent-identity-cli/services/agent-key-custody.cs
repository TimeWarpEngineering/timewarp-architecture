#region Purpose
// Loads or creates the agent key from the OS keychain when possible, otherwise a 0600 PEM file.
#endregion

#region Design
// --key-file always uses a file (or stdin). With no --key-file, TIMEWARP_AGENT_KEY_CUSTODY=file
// forces the default PEM path so tests and operators can skip the keychain. Otherwise Create/Load
// try IOsAgentKeyStore and fall back to ~/.config/timewarp/agent-identity/default.pem with a
// warning. The sidecar token store still sits beside that default path even when the private key
// lives in the OS store, so whoami can find the bearer.
// AgentKeyLocation.Warning is the stderr line for a fallback, worded per path: Create says it is
// writing a PEM file (store unavailable, or the store write failed); Load says it is reading the
// PEM file (store unavailable, or the store has no key). An explicit --key-file or the env opt-out
// gets no warning. ReadEnvironmentVariable is init-settable so tests do not mutate process state.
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
  public AgentKeyLocation(AgentKeyCustodyKind agentKeyCustodyKind, string display, string storeKeyFilePath, string? warning)
  {
    AgentKeyCustodyKind = agentKeyCustodyKind;
    Display = display;
    StoreKeyFilePath = storeKeyFilePath;
    Warning = warning;
  }

  public AgentKeyCustodyKind AgentKeyCustodyKind { get; }

  public string Display { get; }

  public string StoreKeyFilePath { get; }

  public string? Warning { get; }

  public bool UsedFileFallback => Warning is not null;

  public bool UsesStore => AgentKeyCustodyKind != AgentKeyCustodyKind.StandardInput;
}

internal sealed class AgentKeyCustody
{
  public const string FileFallbackEnvironmentVariable = "TIMEWARP_AGENT_KEY_CUSTODY";
  public const string FileFallbackEnvironmentValue = "file";
  public const string CreateStoreUnavailableWarning =
    "OS keychain is not available; writing a PEM file with owner-only permissions. Set TIMEWARP_AGENT_KEY_CUSTODY=file to skip this warning.";
  public const string CreateStoreWriteFailedWarning =
    "OS keychain write failed; writing a PEM file with owner-only permissions.";
  public const string LoadStoreUnavailableWarning =
    "OS keychain is not available; reading the PEM key file. Set TIMEWARP_AGENT_KEY_CUSTODY=file to skip this warning.";
  public const string LoadStoreEmptyWarning =
    "No key in the OS keychain; reading the PEM key file. Run keygen to create a keychain key.";

  private readonly PathDefaults PathDefaults;
  private readonly IOsAgentKeyStore OsAgentKeyStore;

  public AgentKeyCustody(PathDefaults pathDefaults, IOsAgentKeyStore osAgentKeyStore)
  {
    PathDefaults = pathDefaults;
    OsAgentKeyStore = osAgentKeyStore;
  }

  public Func<string, string?> ReadEnvironmentVariable { get; init; } = Environment.GetEnvironmentVariable;

  public bool ForceFileFallback() =>
    string.Equals(
      ReadEnvironmentVariable(FileFallbackEnvironmentVariable),
      FileFallbackEnvironmentValue,
      StringComparison.OrdinalIgnoreCase);

  public AgentKeyPair Load(string? keyFileOption, Func<string?> readStandardInputLine, out AgentKeyLocation agentKeyLocation)
  {
    if (!string.IsNullOrWhiteSpace(keyFileOption) || ForceFileFallback())
    {
      string keyFile = string.IsNullOrWhiteSpace(keyFileOption) ? PathDefaults.DefaultKeyFilePath : keyFileOption;
      agentKeyLocation = LocationForFile(keyFile, warning: null);
      return AgentKeyFile.Load(keyFile, readStandardInputLine);
    }

    if (!OsAgentKeyStore.IsAvailable)
    {
      agentKeyLocation = LocationForFile(PathDefaults.DefaultKeyFilePath, LoadStoreUnavailableWarning);
      return AgentKeyFile.Load(PathDefaults.DefaultKeyFilePath, readStandardInputLine);
    }

    if (OsAgentKeyStore.TryOpen(OsAgentKeyStores.DefaultName, out AgentKeyPair? agentKeyPair))
    {
      agentKeyLocation = OsLocation();
      return agentKeyPair;
    }

    agentKeyLocation = LocationForFile(PathDefaults.DefaultKeyFilePath, LoadStoreEmptyWarning);
    return AgentKeyFile.Load(PathDefaults.DefaultKeyFilePath, readStandardInputLine);
  }

  public AgentKeyPair Create(string? keyFileOption, bool force, out AgentKeyLocation agentKeyLocation)
  {
    if (!string.IsNullOrWhiteSpace(keyFileOption) || ForceFileFallback())
    {
      string keyFile = string.IsNullOrWhiteSpace(keyFileOption) ? PathDefaults.DefaultKeyFilePath : keyFileOption;
      return CreateFile(keyFile, force, warning: null, out agentKeyLocation);
    }

    if (!OsAgentKeyStore.IsAvailable)
    {
      return CreateFile(PathDefaults.DefaultKeyFilePath, force, CreateStoreUnavailableWarning, out agentKeyLocation);
    }

    if (!OsAgentKeyStore.TryCreate(OsAgentKeyStores.DefaultName, force, out AgentKeyPair? agentKeyPair))
    {
      return CreateFile(PathDefaults.DefaultKeyFilePath, force, CreateStoreWriteFailedWarning, out agentKeyLocation);
    }

    agentKeyLocation = OsLocation();
    return agentKeyPair;
  }

  private static AgentKeyPair CreateFile(string keyFile, bool force, string? warning, out AgentKeyLocation agentKeyLocation)
  {
    using var generatedAgentKeyPair = AgentKeyPair.Generate();
    AgentKeyFile.Write(keyFile, generatedAgentKeyPair.ExportPkcs8Pem(), force);
    agentKeyLocation = LocationForFile(keyFile, warning);
    return AgentKeyFile.Load(keyFile, static () => null);
  }

  private AgentKeyLocation OsLocation() =>
    new(
      AgentKeyCustodyKind.OsKeychain,
      "OS keychain (" + OsAgentKeyStores.ServiceName + "/" + OsAgentKeyStores.DefaultName + ")",
      PathDefaults.DefaultKeyFilePath,
      warning: null);

  private static AgentKeyLocation LocationForFile(string keyFile, string? warning)
  {
    if (AgentKeyFile.IsStandardInput(keyFile))
    {
      return new AgentKeyLocation(AgentKeyCustodyKind.StandardInput, "standard input", keyFile, warning);
    }

    return new AgentKeyLocation(AgentKeyCustodyKind.File, Path.GetFullPath(keyFile), keyFile, warning);
  }
}
