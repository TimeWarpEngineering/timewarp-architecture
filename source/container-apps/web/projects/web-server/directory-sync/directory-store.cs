#region Purpose
// Keep sync state, directory-owned fields and count-only run summaries separate from profiles.
#endregion

namespace TimeWarp.Architecture.Web.Server;

public sealed record DirectoryProfile(PrincipalId PrincipalId, string? DisplayName, string? Email,
  string? JobTitle, string? Department, string? Office, bool Included);

public interface IDirectoryProfiles
{
  Task<DirectoryProfile?> FindAsync(PrincipalId principalId, CancellationToken cancellationToken = default);
}

internal enum DirectoryPhase { Off, Waiting, Ready, On, PermissionLost, SecretExpired, Brake }

internal sealed record DirectoryRun(DateTimeOffset At, int Created, int Matched, int Skipped, int Locked,
  int Unlocked, int Refused, PrincipalId[] Accounts, string Outcome);

internal sealed class DirectorySnapshot
{
  public DirectoryPhase DirectoryPhase { get; set; }
  public DateTimeOffset Next { get; set; }
  public HashSet<Guid> Excluded { get; set; } = [];
  public Dictionary<Guid, DirectoryProfile> Profiles { get; set; } = [];
  public List<DirectoryRun> History { get; set; } = [];
  public string? Revision { get; set; }
  public PrincipalId[] Pending { get; set; } = [];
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
#if postgres
  private readonly PostgresDbContext? PostgresDbContext;
#endif

  public DirectoryStore(DirectoryMemory directoryMemory, IServiceProvider serviceProvider, IOptions<EntraAuthenticationOptions> options)
  {
    DirectoryMemory = directoryMemory;
    Tenant = options.Value.HomeTenantId.ToString()!;
#if postgres
    PostgresDbContext = serviceProvider.GetService<PostgresDbContext>();
#endif
  }

  private static DirectorySnapshot Decode(string? json) =>
    json is null ? new() : JsonSerializer.Deserialize<DirectorySnapshot>(json) ?? throw new JsonException();

  internal Task<DirectorySnapshot> ReadAsync(CancellationToken cancellationToken)
  {
#if postgres
    if (PostgresDbContext is not null) return ReadDatabaseAsync(PostgresDbContext);
    async Task<DirectorySnapshot> ReadDatabaseAsync(PostgresDbContext postgresDbContext) =>
      Decode(await postgresDbContext.ReadDirectoryAsync(Tenant, cancellationToken));
#endif
    return Task.FromResult(Decode(DirectoryMemory.Snapshots.GetValueOrDefault(Tenant)));
  }

  public async Task<DirectoryProfile?> FindAsync(PrincipalId principalId, CancellationToken cancellationToken = default) =>
    (await ReadAsync(cancellationToken)).Profiles.Values.Where(directoryProfile => directoryProfile.PrincipalId == principalId)
      .OrderByDescending(directoryProfile => directoryProfile.Included).FirstOrDefault();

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
    if (!await DirectoryMemory.SemaphoreSlim.WaitAsync(0, cancellationToken)) throw new InvalidOperationException("Busy");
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
