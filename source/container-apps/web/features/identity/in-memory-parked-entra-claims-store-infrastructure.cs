#region Purpose
// In-memory IParkedEntraClaimsStore: 10-minute TTL, single-use consume, opaque id.
#endregion

#region Design
// ConcurrentDictionary keyed by a 32-byte random id (base64url). TryConsume removes first
// then checks expiry so a racy second consume never sees the payload. TryGet peeks without
// removing. Cap + prune-on-Park matches the WebAuthn challenge store.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Infrastructure;

public sealed class InMemoryParkedEntraClaimsStore : IParkedEntraClaimsStore
{
  private const int MaxEntries = 10_000;
  private static readonly TimeSpan TimeToLive = TimeSpan.FromMinutes(10);

  private readonly ConcurrentDictionary<string, Entry> Entries = new(StringComparer.Ordinal);
  private readonly TimeProvider TimeProvider;

  public InMemoryParkedEntraClaimsStore(TimeProvider? timeProvider = null)
  {
    TimeProvider = timeProvider ?? TimeProvider.System;
  }

  public string Park(ParkedEntraClaims parkedEntraClaims)
  {
    ArgumentNullException.ThrowIfNull(parkedEntraClaims);
    PruneExpired();
    if (Entries.Count >= MaxEntries)
    {
      EvictOldest();
    }

    string id = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    Entries[id] = new Entry(parkedEntraClaims, TimeProvider.GetUtcNow() + TimeToLive);
    return id;
  }

  public bool TryGet(string id, out ParkedEntraClaims? parkedEntraClaims)
  {
    parkedEntraClaims = null;
    if (string.IsNullOrEmpty(id) || !Entries.TryGetValue(id, out Entry entry))
    {
      return false;
    }

    if (entry.ExpiresAt <= TimeProvider.GetUtcNow())
    {
      Entries.TryRemove(id, out _);
      return false;
    }

    parkedEntraClaims = entry.ParkedEntraClaims;
    return true;
  }

  public bool TryConsume(string id, out ParkedEntraClaims? parkedEntraClaims)
  {
    parkedEntraClaims = null;
    if (string.IsNullOrEmpty(id) || !Entries.TryRemove(id, out Entry entry))
    {
      return false;
    }

    if (entry.ExpiresAt <= TimeProvider.GetUtcNow())
    {
      return false;
    }

    parkedEntraClaims = entry.ParkedEntraClaims;
    return true;
  }

  private void PruneExpired()
  {
    DateTimeOffset now = TimeProvider.GetUtcNow();
    foreach (KeyValuePair<string, Entry> keyValuePair in Entries)
    {
      if (keyValuePair.Value.ExpiresAt <= now)
      {
        Entries.TryRemove(keyValuePair.Key, out _);
      }
    }
  }

  private void EvictOldest()
  {
    string? oldestKey = null;
    DateTimeOffset oldestExpiry = DateTimeOffset.MaxValue;
    foreach (KeyValuePair<string, Entry> keyValuePair in Entries)
    {
      if (keyValuePair.Value.ExpiresAt < oldestExpiry)
      {
        oldestExpiry = keyValuePair.Value.ExpiresAt;
        oldestKey = keyValuePair.Key;
      }
    }

    if (oldestKey is not null)
    {
      Entries.TryRemove(oldestKey, out _);
    }
  }

  private readonly record struct Entry(ParkedEntraClaims ParkedEntraClaims, DateTimeOffset ExpiresAt);
}
