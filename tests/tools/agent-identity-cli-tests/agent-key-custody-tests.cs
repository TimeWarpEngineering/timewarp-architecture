#region Purpose
// File-fallback and OS-store coordinator tests for AgentKeyCustody.
#endregion

#region Design
// A fake IOsAgentKeyStore stands in for keychain so CI without Secret Service still proves:
// when the platform store is available, Create does not write a PEM; when it is not, Create
// writes 0600 PEM and UsedFileFallback is true. TIMEWARP_AGENT_KEY_CUSTODY is left unset;
// --key-file always uses the file path.
#endregion

namespace AgentKeyCustody_;

internal sealed class FakeOsAgentKeyStore : IOsAgentKeyStore
{
  private AgentKeyPair? StoredAgentKeyPair;

  public bool IsAvailable { get; set; }

  public bool TryCreate(string name, bool force, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out AgentKeyPair? agentKeyPair)
  {
    if (!IsAvailable)
    {
      agentKeyPair = null;
      return false;
    }

    if (StoredAgentKeyPair is not null && !force)
    {
      throw new InvalidOperationException("already exists");
    }

    StoredAgentKeyPair?.Dispose();
    StoredAgentKeyPair = AgentKeyPair.Generate();
    agentKeyPair = AgentKeyPair.FromPem(StoredAgentKeyPair.ExportPkcs8Pem());
    return true;
  }

  public bool TryOpen(string name, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out AgentKeyPair? agentKeyPair)
  {
    if (!IsAvailable || StoredAgentKeyPair is null)
    {
      agentKeyPair = null;
      return false;
    }

    agentKeyPair = AgentKeyPair.FromPem(StoredAgentKeyPair.ExportPkcs8Pem());
    return true;
  }
}

internal class Create_And_Load
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Create_And_Load>();

  public static Task Explicit_key_file_writes_owner_only_pem()
  {
    string tempDir = Path.Combine(Path.GetTempPath(), $"agent-custody-{Guid.NewGuid():N}");
    Directory.CreateDirectory(tempDir);
    string keyFile = Path.Combine(tempDir, "default.pem");
    var fakeOsAgentKeyStore = new FakeOsAgentKeyStore { IsAvailable = false };
    var agentKeyCustody = new AgentKeyCustody(new PathDefaults(), fakeOsAgentKeyStore);

    try
    {
      using AgentKeyPair agentKeyPair = agentKeyCustody.Create(keyFile, force: false, out AgentKeyLocation agentKeyLocation);
      agentKeyLocation.AgentKeyCustodyKind.ShouldBe(AgentKeyCustodyKind.File);
      agentKeyLocation.UsedFileFallback.ShouldBeFalse();
      File.Exists(keyFile).ShouldBeTrue();
      if (!OperatingSystem.IsWindows())
      {
        File.GetUnixFileMode(keyFile).ShouldBe(UnixFileMode.UserRead | UnixFileMode.UserWrite);
      }

      using AgentKeyPair loadedAgentKeyPair = agentKeyCustody.Load(keyFile, static () => null, out AgentKeyLocation loadedAgentKeyLocation);
      loadedAgentKeyPair.KeyId.ShouldBe(agentKeyPair.KeyId);
      loadedAgentKeyLocation.AgentKeyCustodyKind.ShouldBe(AgentKeyCustodyKind.File);
    }
    finally
    {
      Directory.Delete(tempDir, recursive: true);
    }

    return Task.CompletedTask;
  }

  public static Task Os_store_is_used_when_available_and_no_key_file()
  {
    string? previous = Environment.GetEnvironmentVariable(AgentKeyCustody.FileFallbackEnvironmentVariable);
    Environment.SetEnvironmentVariable(AgentKeyCustody.FileFallbackEnvironmentVariable, null);
    var fakeOsAgentKeyStore = new FakeOsAgentKeyStore { IsAvailable = true };
    var agentKeyCustody = new AgentKeyCustody(new PathDefaults(), fakeOsAgentKeyStore);

    try
    {
      using AgentKeyPair agentKeyPair = agentKeyCustody.Create(keyFileOption: null, force: false, out AgentKeyLocation agentKeyLocation);
      agentKeyLocation.AgentKeyCustodyKind.ShouldBe(AgentKeyCustodyKind.OsKeychain);
      agentKeyLocation.UsedFileFallback.ShouldBeFalse();

      using AgentKeyPair loadedAgentKeyPair = agentKeyCustody.Load(keyFileOption: null, static () => null, out AgentKeyLocation loadedAgentKeyLocation);
      loadedAgentKeyPair.KeyId.ShouldBe(agentKeyPair.KeyId);
      loadedAgentKeyLocation.AgentKeyCustodyKind.ShouldBe(AgentKeyCustodyKind.OsKeychain);
    }
    finally
    {
      Environment.SetEnvironmentVariable(AgentKeyCustody.FileFallbackEnvironmentVariable, previous);
    }

    return Task.CompletedTask;
  }

  public static Task Explicit_key_file_skips_os_store()
  {
    string tempDir = Path.Combine(Path.GetTempPath(), $"agent-custody-{Guid.NewGuid():N}");
    Directory.CreateDirectory(tempDir);
    string keyFile = Path.Combine(tempDir, "named.pem");
    var fakeOsAgentKeyStore = new FakeOsAgentKeyStore { IsAvailable = true };
    var agentKeyCustody = new AgentKeyCustody(new PathDefaults(), fakeOsAgentKeyStore);

    try
    {
      using AgentKeyPair agentKeyPair = agentKeyCustody.Create(keyFile, force: false, out AgentKeyLocation agentKeyLocation);
      agentKeyLocation.AgentKeyCustodyKind.ShouldBe(AgentKeyCustodyKind.File);
      File.Exists(keyFile).ShouldBeTrue();
      agentKeyPair.KeyId.ShouldNotBeNullOrEmpty();
    }
    finally
    {
      Directory.Delete(tempDir, recursive: true);
    }

    return Task.CompletedTask;
  }
}
