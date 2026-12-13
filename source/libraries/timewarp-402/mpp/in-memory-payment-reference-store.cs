#region Purpose
// Thread-safe in-memory consume-once store for tests, demos, and single-process hosts.
#endregion

#region Design
// ConcurrentDictionary.TryAdd is the atomic check-and-record. Keys are kept for the process
// lifetime, like InMemoryCreditLedger's applied receipts.
#endregion

namespace TimeWarp.X402;

public sealed class InMemoryPaymentReferenceStore : IPaymentReferenceStore
{
  private readonly ConcurrentDictionary<string, byte> ConsumedReferences = new(StringComparer.Ordinal);

  public Task<bool> IsConsumedAsync(string reference, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    ArgumentException.ThrowIfNullOrWhiteSpace(reference);
    return Task.FromResult(ConsumedReferences.ContainsKey(reference));
  }

  public Task<bool> TryConsumeAsync(string reference, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    ArgumentException.ThrowIfNullOrWhiteSpace(reference);
    return Task.FromResult(ConsumedReferences.TryAdd(reference, 0));
  }
}
