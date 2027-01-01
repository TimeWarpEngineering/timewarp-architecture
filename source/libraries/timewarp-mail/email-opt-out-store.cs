#region Purpose
// Process-local OptOut records. A durable host can replace this store after MailModule registration.
#endregion

namespace TimeWarp.Mail;

public interface IEmailOptOutStore
{
  bool IsDurable { get; }
  Task<bool> IsOptedOutAsync(string address, CancellationToken cancellationToken = default);
  Task OptOutAsync(string address, CancellationToken cancellationToken = default);
}

public sealed class InMemoryEmailOptOutStore : IEmailOptOutStore
{
  private readonly ConcurrentDictionary<string, byte> Addresses = new(StringComparer.OrdinalIgnoreCase);

  public bool IsDurable => false;

  public Task<bool> IsOptedOutAsync(string address, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(address);
    cancellationToken.ThrowIfCancellationRequested();
    return Task.FromResult(Addresses.ContainsKey(address.Trim()));
  }

  public Task OptOutAsync(string address, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(address);
    cancellationToken.ThrowIfCancellationRequested();
    Addresses.TryAdd(address.Trim(), 0);
    return Task.CompletedTask;
  }
}
