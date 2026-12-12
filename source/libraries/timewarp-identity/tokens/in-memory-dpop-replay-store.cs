#region Purpose
// Thread-safe in-memory IDpopReplayStore for unit tests and single-instance hosts.
#endregion

#region Design
// Dictionary keyed by jti. TryAccept prunes expired entries, then TryAdd: a duplicate jti
// is a replay even if the first proof is still within MaxAge. Cap eviction drops the soonest
// expiry, same DoS posture as InMemoryAgentTokenStore. TimeProvider is injected so clock-skew
// tests can advance without waiting.
#endregion

namespace TimeWarp.Identity;

public sealed class InMemoryDpopReplayStore : IDpopReplayStore
{
  private readonly ConcurrentDictionary<string, DateTimeOffset> Entries = new(StringComparer.Ordinal);
  private readonly TimeProvider TimeProvider;
  private readonly int MaxEntries;

  public InMemoryDpopReplayStore(TimeProvider? timeProvider = null, int maxEntries = 100_000)
  {
    ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(maxEntries, 0);
    TimeProvider = timeProvider ?? TimeProvider.System;
    MaxEntries = maxEntries;
  }

  public bool TryAccept(string jti, DateTimeOffset expiresAt)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(jti);

    PruneExpired();

    if (Entries.Count >= MaxEntries)
    {
      EvictOldest();
    }

    return Entries.TryAdd(jti, expiresAt);
  }

  private void PruneExpired()
  {
    DateTimeOffset now = TimeProvider.GetUtcNow();
    foreach (KeyValuePair<string, DateTimeOffset> keyValuePair in Entries)
    {
      if (keyValuePair.Value <= now)
      {
        Entries.TryRemove(keyValuePair.Key, out _);
      }
    }
  }

  private void EvictOldest()
  {
    string? oldestKey = null;
    DateTimeOffset oldestExpiry = DateTimeOffset.MaxValue;
    foreach (KeyValuePair<string, DateTimeOffset> keyValuePair in Entries)
    {
      if (keyValuePair.Value < oldestExpiry)
      {
        oldestExpiry = keyValuePair.Value;
        oldestKey = keyValuePair.Key;
      }
    }

    if (oldestKey is not null)
    {
      Entries.TryRemove(oldestKey, out _);
    }
  }
}
