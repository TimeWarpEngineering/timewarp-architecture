#region Purpose
// Process-local Suppression records. A durable host can replace this store after MailModule registration.
#endregion

namespace TimeWarp.Mail;

public interface IEmailSuppressionStore
{
  bool IsDurable { get; }
  Task<bool> IsSuppressedAsync(string address, CancellationToken cancellationToken = default);
  Task SuppressAsync(string address, CancellationToken cancellationToken = default);
  Task RecordBounceAsync(string address, bool permanent, CancellationToken cancellationToken = default) =>
    permanent ? SuppressAsync(address, cancellationToken) : Task.CompletedTask;
  Task RecordComplaintAsync(string address, CancellationToken cancellationToken = default) =>
    SuppressAsync(address, cancellationToken);
}

public sealed class InMemoryEmailSuppressionStore : IEmailSuppressionStore
{
  private readonly ConcurrentDictionary<string, byte> Addresses = new(StringComparer.OrdinalIgnoreCase);

  public bool IsDurable => false;

  public Task<bool> IsSuppressedAsync(string address, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(address);
    cancellationToken.ThrowIfCancellationRequested();
    return Task.FromResult(Addresses.ContainsKey(address.Trim()));
  }

  public Task SuppressAsync(string address, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(address);
    cancellationToken.ThrowIfCancellationRequested();
    Addresses.TryAdd(address.Trim(), 0);
    return Task.CompletedTask;
  }
}
