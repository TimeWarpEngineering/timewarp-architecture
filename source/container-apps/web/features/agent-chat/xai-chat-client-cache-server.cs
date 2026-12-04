#region Purpose
// Keeps one live xAI chat client per API key and disposes a client only once no completion uses it.
#endregion

#region Design
// Clients are cached per API key and EnableSensitiveTelemetry flag, up to MaxCachedClients.
// A flag change rents a different client, so a span built with bodies off is not reused once
// bodies are on. Rent counts a use and stamps a logical clock; past the bound the least recently
// rented entry is evicted. An evicted client with no use is disposed at once. One still inside
// GetResponseAsync moves to IdleEvicted and is disposed by the Release that brings its use count
// to zero. Disposing it earlier would drop that call. Release of a client the cache does not hold
// is a no-op, so the caller may release any client it rented. Dispose disposes every live and
// evicted client outside the lock; a completion still in flight may already have finished.
// Clients come from IXaiChatClientFactory so tests can see which key each client was built with.
// Keys are dictionary keys only and are never logged.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

using Microsoft.Extensions.AI;

internal sealed class XaiChatClientCache : IDisposable
{
  internal const int MaxCachedClients = 8;

  private readonly IXaiChatClientFactory Clients;
  private readonly Lock Gate = new();
  private readonly Dictionary<ClientCacheKey, CachedChatClient> LiveClients = [];
  private readonly List<CachedChatClient> IdleEvicted = [];
  private long ClientClock;

  public XaiChatClientCache(IXaiChatClientFactory clients)
  {
    Clients = clients;
  }

  public IChatClient Rent(string apiKey, string endpoint, string model, bool enableSensitiveTelemetry)
  {
    lock (Gate)
    {
      ClientClock++;
      ClientCacheKey key = new(apiKey, enableSensitiveTelemetry);
      if (LiveClients.TryGetValue(key, out CachedChatClient? existing))
      {
        existing.Uses++;
        existing.LastUsed = ClientClock;
        return existing.Client;
      }

      while (LiveClients.Count >= MaxCachedClients)
      {
        CachedChatClient oldest = OldestLive();
        LiveClients.Remove(oldest.Key);
        oldest.Evicted = true;
        if (oldest.Uses == 0)
        {
          oldest.Client.Dispose();
        }
        else
        {
          IdleEvicted.Add(oldest);
        }
      }

      IChatClient created = Clients.Create(apiKey, endpoint, model, enableSensitiveTelemetry);
      LiveClients.Add(
        key,
        new CachedChatClient
        {
          Key = key,
          Client = created,
          Uses = 1,
          LastUsed = ClientClock
        });
      return created;
    }
  }

  public void Release(IChatClient client)
  {
    lock (Gate)
    {
      CachedChatClient? entry = FindCached(client);
      if (entry is null)
      {
        return;
      }

      if (entry.Uses > 0)
      {
        entry.Uses--;
      }

      if (entry.Evicted && entry.Uses == 0)
      {
        IdleEvicted.Remove(entry);
        entry.Client.Dispose();
      }
    }
  }

  public void Dispose()
  {
    IChatClient[] clients;
    lock (Gate)
    {
      List<IChatClient> pending = [];
      foreach (CachedChatClient entry in LiveClients.Values)
      {
        pending.Add(entry.Client);
      }

      foreach (CachedChatClient entry in IdleEvicted)
      {
        pending.Add(entry.Client);
      }

      clients = [.. pending];
      LiveClients.Clear();
      IdleEvicted.Clear();
    }

    foreach (IChatClient client in clients)
    {
      client.Dispose();
    }
  }

  private CachedChatClient OldestLive()
  {
    CachedChatClient? oldest = null;
    foreach (CachedChatClient candidate in LiveClients.Values)
    {
      if (oldest is null || candidate.LastUsed < oldest.LastUsed)
      {
        oldest = candidate;
      }
    }

    return oldest ?? throw new InvalidOperationException("The chat client cache was empty.");
  }

  private CachedChatClient? FindCached(IChatClient client)
  {
    foreach (CachedChatClient entry in LiveClients.Values)
    {
      if (ReferenceEquals(entry.Client, client))
      {
        return entry;
      }
    }

    foreach (CachedChatClient entry in IdleEvicted)
    {
      if (ReferenceEquals(entry.Client, client))
      {
        return entry;
      }
    }

    return null;
  }

  private sealed class CachedChatClient
  {
    public required ClientCacheKey Key { get; init; }

    public required IChatClient Client { get; init; }

    public int Uses { get; set; }

    public bool Evicted { get; set; }

    public long LastUsed { get; set; }
  }

  private readonly record struct ClientCacheKey(string ApiKey, bool EnableSensitiveTelemetry);
}
