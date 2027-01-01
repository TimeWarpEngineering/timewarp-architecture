#region Purpose
// Keep permanent suppression and voluntary opt-out independent and idempotent across replicas.
#endregion

namespace TimeWarp.Architecture.Persistence;

public sealed class EfMailPreferences(PostgresDbContext postgresDbContext) : IEmailSuppressionStore, IEmailOptOutStore
{
  public bool IsDurable => true;

  public Task<bool> IsSuppressedAsync(string address, CancellationToken cancellationToken = default) =>
    ContainsAsync(address, false, cancellationToken);

  public Task<bool> IsOptedOutAsync(string address, CancellationToken cancellationToken = default) =>
    ContainsAsync(address, true, cancellationToken);

  public Task SuppressAsync(string address, CancellationToken cancellationToken = default) =>
    AddAsync(address, false, cancellationToken);

  public Task OptOutAsync(string address, CancellationToken cancellationToken = default) =>
    AddAsync(address, true, cancellationToken);

  private Task<bool> ContainsAsync(string address, bool optOut, CancellationToken cancellationToken)
  {
    string normalized = Normalize(address);
    return postgresDbContext.Set<Dictionary<string, object>>("MailPreference")
      .AnyAsync(row => EF.Property<string>(row, "address") == normalized && EF.Property<bool>(row, "opt_out") == optOut, cancellationToken);
  }

  private Task<int> AddAsync(string address, bool optOut, CancellationToken cancellationToken) =>
    postgresDbContext.Database.ExecuteSqlAsync(
      $"INSERT INTO mail.preferences (address, opt_out) VALUES ({Normalize(address)}, {optOut}) ON CONFLICT DO NOTHING",
      cancellationToken);

  private static string Normalize(string address)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(address);
    return address.Trim().ToUpperInvariant();
  }
}
