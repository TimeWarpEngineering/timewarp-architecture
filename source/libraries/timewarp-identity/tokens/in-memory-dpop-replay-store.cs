#region Purpose
// Thread-safe in-memory IDpopReplayStore for unit tests and single-instance hosts.
#endregion

#region Design
// Dictionary keyed by jti. TryAdd: a duplicate jti is a replay even if the first proof is still
// within MaxAge. An entry kept past its expiry only rejects a jti whose proof is already stale,
// so pruning is lazy: a full sweep runs at most once per PruneInterval, or when the store reaches
// MaxEntries, not on every request. Cap eviction (after that sweep) drops the soonest expiry,
// same DoS posture as InMemoryAgentTokenStore. TimeProvider is injected so clock-skew tests can
// advance without waiting.
#endregion

namespace TimeWarp.Identity;

public sealed class InMemoryDpopReplayStore : IDpopReplayStore
{
  private readonly ConcurrentDictionary<string, DateTimeOffset> Entries = new(StringComparer.Ordinal);
  private readonly TimeProvider TimeProvider;
  private readonly int MaxEntries;
  private long NextPruneTicks;

  public static readonly TimeSpan PruneInterval = TimeSpan.FromSeconds(30);

  public InMemoryDpopReplayStore(TimeProvider? timeProvider = null, int maxEntries = 100_000)
  {
    ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(maxEntries, 0);
    TimeProvider = timeProvider ?? TimeProvider.System;
    MaxEntries = maxEntries;
  }

  public bool TryAccept(string jti, DateTimeOffset expiresAt)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(jti);

    DateTimeOffset now = TimeProvider.GetUtcNow();
    long nextPruneTicks = Interlocked.Read(ref NextPruneTicks);
    bool atCapacity = Entries.Count >= MaxEntries;
    if ((atCapacity || now.UtcTicks >= nextPruneTicks)
      && Interlocked.CompareExchange(ref NextPruneTicks, (now + PruneInterval).UtcTicks, nextPruneTicks) == nextPruneTicks)
    {
      PruneExpired(now);
    }

    if (Entries.Count >= MaxEntries)
    {
      EvictOldest();
    }

    return Entries.TryAdd(jti, expiresAt);
  }

  private void PruneExpired(DateTimeOffset now)
  {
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
