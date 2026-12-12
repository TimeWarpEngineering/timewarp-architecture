#region Purpose
// File-fallback and OS-store coordinator tests for AgentKeyCustody.
#endregion

#region Design
// A fake IOsAgentKeyStore stands in for the keychain so CI without Secret Service still proves
// every custody branch. Each test points PathDefaults.DefaultKeyFilePath at its own temp
// directory and injects ReadEnvironmentVariable, so no test touches the real home directory or
// process-wide environment. Branches: explicit --key-file (no warning), default path with the
// store unavailable (0600 PEM + create/load warnings), store available but the write fails
// (0600 PEM + write-failed warning), store available but empty on load (load warning), store
// used (no PEM written), and the TIMEWARP_AGENT_KEY_CUSTODY=file opt-out (PEM, no warning).
#endregion

namespace AgentKeyCustody_;

internal sealed class FakeOsAgentKeyStore : IOsAgentKeyStore
{
  private AgentKeyPair? StoredAgentKeyPair;

  public bool IsAvailable { get; set; }

  public bool FailWrites { get; set; }

  public bool TryCreate(string name, bool force, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out AgentKeyPair? agentKeyPair)
  {
    if (!IsAvailable || FailWrites)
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

internal sealed class CustodyScratch : IDisposable
{
  public CustodyScratch()
  {
    Directory = Path.Combine(Path.GetTempPath(), $"agent-custody-{Guid.NewGuid():N}");
    System.IO.Directory.CreateDirectory(Directory);
    DefaultKeyFilePath = Path.Combine(Directory, "default.pem");
  }

  public string Directory { get; }

  public string DefaultKeyFilePath { get; }

  public AgentKeyCustody Custody(IOsAgentKeyStore osAgentKeyStore, string? custodyEnvironmentValue = null) =>
    new(new PathDefaults { DefaultKeyFilePath = DefaultKeyFilePath }, osAgentKeyStore)
    {
      ReadEnvironmentVariable = name =>
        string.Equals(name, AgentKeyCustody.FileFallbackEnvironmentVariable, StringComparison.Ordinal) ? custodyEnvironmentValue : null,
    };

  public void Dispose() => System.IO.Directory.Delete(Directory, recursive: true);
}

internal class Create_And_Load
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Create_And_Load>();

  public static Task Explicit_key_file_writes_owner_only_pem_without_warning()
  {
    using var custodyScratch = new CustodyScratch();
    string keyFile = Path.Combine(custodyScratch.Directory, "named.pem");
    AgentKeyCustody agentKeyCustody = custodyScratch.Custody(new FakeOsAgentKeyStore { IsAvailable = false });

    using AgentKeyPair agentKeyPair = agentKeyCustody.Create(keyFile, force: false, out AgentKeyLocation agentKeyLocation);
    agentKeyLocation.AgentKeyCustodyKind.ShouldBe(AgentKeyCustodyKind.File);
    agentKeyLocation.UsedFileFallback.ShouldBeFalse();
    agentKeyLocation.Warning.ShouldBeNull();
    ShouldBeOwnerOnly(keyFile);

    using AgentKeyPair loadedAgentKeyPair = agentKeyCustody.Load(keyFile, static () => null, out AgentKeyLocation loadedAgentKeyLocation);
    loadedAgentKeyPair.KeyId.ShouldBe(agentKeyPair.KeyId);
    loadedAgentKeyLocation.AgentKeyCustodyKind.ShouldBe(AgentKeyCustodyKind.File);
    loadedAgentKeyLocation.Warning.ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Default_path_with_store_unavailable_falls_back_to_owner_only_pem()
  {
    using var custodyScratch = new CustodyScratch();
    AgentKeyCustody agentKeyCustody = custodyScratch.Custody(new FakeOsAgentKeyStore { IsAvailable = false });

    using AgentKeyPair agentKeyPair = agentKeyCustody.Create(keyFileOption: null, force: false, out AgentKeyLocation agentKeyLocation);
    agentKeyLocation.AgentKeyCustodyKind.ShouldBe(AgentKeyCustodyKind.File);
    agentKeyLocation.UsedFileFallback.ShouldBeTrue();
    agentKeyLocation.Warning.ShouldBe(AgentKeyCustody.CreateStoreUnavailableWarning);
    agentKeyLocation.StoreKeyFilePath.ShouldBe(custodyScratch.DefaultKeyFilePath);
    ShouldBeOwnerOnly(custodyScratch.DefaultKeyFilePath);

    using AgentKeyPair loadedAgentKeyPair = agentKeyCustody.Load(keyFileOption: null, static () => null, out AgentKeyLocation loadedAgentKeyLocation);
    loadedAgentKeyPair.KeyId.ShouldBe(agentKeyPair.KeyId);
    loadedAgentKeyLocation.Warning.ShouldBe(AgentKeyCustody.LoadStoreUnavailableWarning);
    return Task.CompletedTask;
  }

  public static Task Store_write_failure_falls_back_to_owner_only_pem()
  {
    using var custodyScratch = new CustodyScratch();
    var fakeOsAgentKeyStore = new FakeOsAgentKeyStore { IsAvailable = true, FailWrites = true };
    AgentKeyCustody agentKeyCustody = custodyScratch.Custody(fakeOsAgentKeyStore);

    using AgentKeyPair agentKeyPair = agentKeyCustody.Create(keyFileOption: null, force: false, out AgentKeyLocation agentKeyLocation);
    agentKeyLocation.AgentKeyCustodyKind.ShouldBe(AgentKeyCustodyKind.File);
    agentKeyLocation.UsedFileFallback.ShouldBeTrue();
    agentKeyLocation.Warning.ShouldBe(AgentKeyCustody.CreateStoreWriteFailedWarning);
    ShouldBeOwnerOnly(custodyScratch.DefaultKeyFilePath);

    using AgentKeyPair loadedAgentKeyPair = agentKeyCustody.Load(keyFileOption: null, static () => null, out AgentKeyLocation loadedAgentKeyLocation);
    loadedAgentKeyPair.KeyId.ShouldBe(agentKeyPair.KeyId);
    loadedAgentKeyLocation.AgentKeyCustodyKind.ShouldBe(AgentKeyCustodyKind.File);
    loadedAgentKeyLocation.Warning.ShouldBe(AgentKeyCustody.LoadStoreEmptyWarning);
    return Task.CompletedTask;
  }

  public static Task Os_store_is_used_when_available_and_no_key_file()
  {
    using var custodyScratch = new CustodyScratch();
    AgentKeyCustody agentKeyCustody = custodyScratch.Custody(new FakeOsAgentKeyStore { IsAvailable = true });

    using AgentKeyPair agentKeyPair = agentKeyCustody.Create(keyFileOption: null, force: false, out AgentKeyLocation agentKeyLocation);
    agentKeyLocation.AgentKeyCustodyKind.ShouldBe(AgentKeyCustodyKind.OsKeychain);
    agentKeyLocation.Warning.ShouldBeNull();
    File.Exists(custodyScratch.DefaultKeyFilePath).ShouldBeFalse();

    using AgentKeyPair loadedAgentKeyPair = agentKeyCustody.Load(keyFileOption: null, static () => null, out AgentKeyLocation loadedAgentKeyLocation);
    loadedAgentKeyPair.KeyId.ShouldBe(agentKeyPair.KeyId);
    loadedAgentKeyLocation.AgentKeyCustodyKind.ShouldBe(AgentKeyCustodyKind.OsKeychain);
    loadedAgentKeyLocation.Warning.ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Environment_opt_out_uses_default_pem_without_warning()
  {
    using var custodyScratch = new CustodyScratch();
    AgentKeyCustody agentKeyCustody = custodyScratch.Custody(
      new FakeOsAgentKeyStore { IsAvailable = true },
      AgentKeyCustody.FileFallbackEnvironmentValue);

    using AgentKeyPair agentKeyPair = agentKeyCustody.Create(keyFileOption: null, force: false, out AgentKeyLocation agentKeyLocation);
    agentKeyLocation.AgentKeyCustodyKind.ShouldBe(AgentKeyCustodyKind.File);
    agentKeyLocation.Warning.ShouldBeNull();
    ShouldBeOwnerOnly(custodyScratch.DefaultKeyFilePath);
    return Task.CompletedTask;
  }

  public static Task Explicit_key_file_skips_os_store()
  {
    using var custodyScratch = new CustodyScratch();
    string keyFile = Path.Combine(custodyScratch.Directory, "named.pem");
    AgentKeyCustody agentKeyCustody = custodyScratch.Custody(new FakeOsAgentKeyStore { IsAvailable = true });

    using AgentKeyPair agentKeyPair = agentKeyCustody.Create(keyFile, force: false, out AgentKeyLocation agentKeyLocation);
    agentKeyLocation.AgentKeyCustodyKind.ShouldBe(AgentKeyCustodyKind.File);
    File.Exists(keyFile).ShouldBeTrue();
    agentKeyPair.KeyId.ShouldNotBeNullOrEmpty();
    return Task.CompletedTask;
  }

  private static void ShouldBeOwnerOnly(string keyFile)
  {
    File.Exists(keyFile).ShouldBeTrue();
    if (!OperatingSystem.IsWindows())
    {
      File.GetUnixFileMode(keyFile).ShouldBe(UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }
  }
}
