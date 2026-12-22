#region Purpose
// The local key store saves and loads registration and token fields.
#endregion

namespace LocalKeyStore_;

internal class Sidecar_RoundTrip
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Sidecar_RoundTrip>();

  public static Task Save_and_load_preserves_registration_and_token_fields()
  {
    string tempDir = Path.Combine(Path.GetTempPath(), $"agent-store-{Guid.NewGuid():N}");
    Directory.CreateDirectory(tempDir);
    string keyFile = Path.Combine(tempDir, "default.pem");
    File.WriteAllText(keyFile, "placeholder");

    try
    {
      LocalKeyStore.UpdateRegistration(keyFile, principalId: "11111111-1111-1111-1111-111111111111", keyId: "abcKeyId");
      LocalKeyStore.UpdateToken(
        keyFile,
        accessToken: "tok-value",
        tokenType: "Bearer",
        expiresInSeconds: 3600,
        scopes: ["identity:read"],
        principalId: "11111111-1111-1111-1111-111111111111");

      AgentStoreRecord? loadedAgentStoreRecord = LocalKeyStore.TryLoad(keyFile);
      loadedAgentStoreRecord.ShouldNotBeNull();
      loadedAgentStoreRecord.PrincipalId.ShouldBe("11111111-1111-1111-1111-111111111111");
      loadedAgentStoreRecord.KeyId.ShouldBe("abcKeyId");
      loadedAgentStoreRecord.AccessToken.ShouldBe("tok-value");
      loadedAgentStoreRecord.TokenType.ShouldBe("Bearer");
      loadedAgentStoreRecord.Scopes.ShouldBe(["identity:read"]);
      loadedAgentStoreRecord.ExpiresAtUtc.ShouldNotBeNull();
      loadedAgentStoreRecord.ExpiresAtUtc.Value.ShouldBeGreaterThan(DateTimeOffset.UtcNow.AddMinutes(30));

      PathDefaults.ResolveStorePath(keyFile).ShouldBe(Path.Combine(tempDir, "default.store.json"));
      File.Exists(PathDefaults.ResolveStorePath(keyFile)).ShouldBeTrue();
    }
    finally
    {
      try
      {
        Directory.Delete(tempDir, recursive: true);
      }
      catch (IOException)
      {
      }
    }

    return Task.CompletedTask;
  }

  public static Task TryLoad_returns_null_when_missing()
  {
    string keyFile = Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.pem");
    LocalKeyStore.TryLoad(keyFile).ShouldBeNull();
    return Task.CompletedTask;
  }
}
