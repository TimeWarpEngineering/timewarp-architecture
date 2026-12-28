#region Purpose
// Keep manual selections, directory-owned fields and count-only run summaries separate from profiles.
#endregion

namespace TimeWarp.Architecture.Web.Server;

internal sealed record DirectoryRun(DateTimeOffset At, PrincipalId ActorPrincipalId, PrincipalId[] Created,
  PrincipalId[] Updated, PrincipalId[] Locked, PrincipalId[] Unlocked, int Skipped, int Refused);

internal sealed class DirectorySnapshot
{
  public HashSet<Guid> OmitNew { get; set; } = [];
  public HashSet<Guid> OmitLock { get; set; } = [];
  public Dictionary<Guid, DirectoryProfile> Profiles { get; set; } = [];
  public List<DirectoryRun> History { get; set; } = [];
}

internal sealed class DirectoryMemory : IDisposable
{
  internal SemaphoreSlim SemaphoreSlim { get; } = new(1);
  internal System.Collections.Concurrent.ConcurrentDictionary<string, string> Snapshots { get; } = new();
  public void Dispose() => SemaphoreSlim.Dispose();
}

internal sealed class DirectoryStore : IDirectoryProfiles
{
  private readonly DirectoryMemory DirectoryMemory;
  private readonly string Tenant;
  private readonly IPrincipalStore PrincipalStore;
#if postgres
  private readonly PostgresDbContext? PostgresDbContext;
#endif

  public DirectoryStore(DirectoryMemory directoryMemory, IPrincipalStore principalStore, IServiceProvider serviceProvider, IOptions<EntraAuthenticationOptions> options)
  {
    ArgumentNullException.ThrowIfNull(serviceProvider);
    DirectoryMemory = directoryMemory;
    PrincipalStore = principalStore;
    Tenant = options.Value.HomeTenantId.ToString()!;
#if postgres
    PostgresDbContext = serviceProvider.GetService<PostgresDbContext>();
#endif
  }

  private static DirectorySnapshot Decode(string? json) =>
    json is null ? new() : JsonSerializer.Deserialize<DirectorySnapshot>(json) ?? throw new JsonException();

  internal Task<DirectorySnapshot> ReadAsync(CancellationToken cancellationToken)
  {
    cancellationToken.ThrowIfCancellationRequested();
#if postgres
    if (PostgresDbContext is not null) return ReadDatabaseAsync(PostgresDbContext);
    async Task<DirectorySnapshot> ReadDatabaseAsync(PostgresDbContext postgresDbContext) =>
      Decode(await postgresDbContext.ReadDirectoryAsync(Tenant, cancellationToken));
#endif
    return Task.FromResult(Decode(DirectoryMemory.Snapshots.GetValueOrDefault(Tenant)));
  }

  public async Task<DirectoryProfile?> FindAsync(PrincipalId principalId, CancellationToken cancellationToken = default)
  {
    DirectorySnapshot directorySnapshot = await ReadAsync(cancellationToken);
    IReadOnlyDictionary<PrincipalId, PrincipalId> survivors = await PrincipalStore.ResolveSuccessorsAsync(
      [.. directorySnapshot.Profiles.Values.Select(directoryProfile => directoryProfile.PrincipalId).Distinct()], cancellationToken);
    DirectoryProfile? matchDirectoryProfile = directorySnapshot.Profiles.Values
      .Where(directoryProfile => survivors[directoryProfile.PrincipalId] == principalId)
      .OrderByDescending(directoryProfile => directoryProfile.Included).FirstOrDefault();
    return matchDirectoryProfile is null ? null : matchDirectoryProfile with { PrincipalId = principalId };
  }

  internal async Task RunAsync(Func<DirectorySnapshot, Task<bool>> action, CancellationToken cancellationToken)
  {
    async Task<string?> Run(string? json)
    {
      DirectorySnapshot directorySnapshot = Decode(json);
      return await action(directorySnapshot) ? JsonSerializer.Serialize(directorySnapshot) : null;
    }

#if postgres
    if (PostgresDbContext is not null)
    {
      await PostgresDbContext.RunDirectoryAsync(Tenant, Run, cancellationToken);
      return;
    }

#endif
    await DirectoryMemory.SemaphoreSlim.WaitAsync(cancellationToken);
    try
    {
      if (await Run(DirectoryMemory.Snapshots.GetValueOrDefault(Tenant)) is { } json) DirectoryMemory.Snapshots[Tenant] = json;
    }
    finally
    {
      DirectoryMemory.SemaphoreSlim.Release();
    }
  }
}
