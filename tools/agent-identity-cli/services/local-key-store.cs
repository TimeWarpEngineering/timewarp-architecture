#region Purpose
// Sidecar JSON next to the PEM key file: principalId, keyId, last access token.
#endregion
#region Design
// Store path is derived from the key file (default.pem → default.store.json) so a
// single --key-file argument finds both materials. Never writes private key material
// into the store — only public ceremony outcomes (ids + bearer). File mode is
// owner-only where the platform allows (Unix 0600).
// TryRestrictPermissions ignores a chmod failure on a platform that has none.
// The store has no instance state: JSON goes through CliJsonContext, so the helpers are static.
#endregion

namespace AgentIdentityCli.Services;

internal static class LocalKeyStore
{
  public static AgentStoreRecord? TryLoad(string keyFilePath)
  {
    string storePath = PathDefaults.ResolveStorePath(keyFilePath);
    if (!File.Exists(storePath))
    {
      return null;
    }

    string text = File.ReadAllText(storePath);
    return CliJson.Deserialize(text, CliJsonContext.Default.AgentStoreRecord);
  }

  public static void Save(string keyFilePath, AgentStoreRecord agentStoreRecord)
  {
    ArgumentNullException.ThrowIfNull(agentStoreRecord);
    string storePath = PathDefaults.ResolveStorePath(keyFilePath);
    string? directory = Path.GetDirectoryName(storePath);
    if (!string.IsNullOrEmpty(directory))
    {
      Directory.CreateDirectory(directory);
    }

    string payload = CliJson.Serialize(agentStoreRecord, CliJsonContext.Default.AgentStoreRecord);
    File.WriteAllText(storePath, payload);
    TryRestrictPermissions(storePath);
  }

  public static void UpdateRegistration(string keyFilePath, string principalId, string keyId)
  {
    AgentStoreRecord agentStoreRecord = TryLoad(keyFilePath) ?? new AgentStoreRecord();
    agentStoreRecord.PrincipalId = principalId;
    agentStoreRecord.KeyId = keyId;
    Save(keyFilePath, agentStoreRecord);
  }

  public static void UpdateToken(string keyFilePath, string accessToken, string tokenType, int expiresInSeconds, IReadOnlyList<string> scopes, string? principalId = null)
  {
    AgentStoreRecord agentStoreRecord = TryLoad(keyFilePath) ?? new AgentStoreRecord();
    agentStoreRecord.AccessToken = accessToken;
    agentStoreRecord.TokenType = tokenType;
    agentStoreRecord.ExpiresAtUtc = DateTimeOffset.UtcNow.AddSeconds(expiresInSeconds);
    agentStoreRecord.Scopes = [.. scopes];
    if (!string.IsNullOrEmpty(principalId))
    {
      agentStoreRecord.PrincipalId = principalId;
    }

    Save(keyFilePath, agentStoreRecord);
  }

  private static void TryRestrictPermissions(string path)
  {
    if (!OperatingSystem.IsWindows())
    {
      try
      {
        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
      }
      catch (Exception exception)
      {
        _ = exception;
      }
    }
  }
}

internal sealed class AgentStoreRecord
{
  public string? PrincipalId { get; set; }
  public string? KeyId { get; set; }
  public string? AccessToken { get; set; }
  public string? TokenType { get; set; }
  public DateTimeOffset? ExpiresAtUtc { get; set; }
  public List<string> Scopes { get; set; } = [];
}
