#region Purpose
// Keeps one live chat client per chat target and disposes a client only once no completion uses it.
#endregion

#region Design
// Clients are cached per endpoint, model, API key, EnableSensitiveTelemetry flag, and origin, up to
// MaxCachedClients, so two targets that share a key but not an endpoint or model get their own client.
// Origin is part of the key so a Host client never reuses a Site or User SSRF-guarded transport.
// A flag change rents a different client, so a span built with bodies off is not reused once
// bodies are on. Rent counts a use and stamps a logical clock; past the bound the least recently
// rented entry is evicted. An evicted client with no use is disposed at once. One still inside
// GetResponseAsync moves to IdleEvicted and is disposed by the Release that brings its use count
// to zero. Disposing it earlier would drop that call. Release of a client the cache does not hold
// is a no-op, so the caller may release any client it rented. Dispose disposes every live and
// evicted client outside the lock; a completion still in flight may already have finished.
// Clients come from IAiChatClientFactory so tests can see which target each client was built with.
// Keys are dictionary keys only and are never logged.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

internal sealed class AiChatClientCache : IDisposable
{
  internal const int MaxCachedClients = 8;

  private readonly IAiChatClientFactory AiChatClientFactory;
  private readonly Lock GateLock = new();
  private readonly Dictionary<ClientCacheKey, CachedChatClient> LiveClients = [];
  private readonly List<CachedChatClient> IdleEvicted = [];
  private long ClientClock;

  public AiChatClientCache(IAiChatClientFactory aiChatClientFactory)
  {
    AiChatClientFactory = aiChatClientFactory;
  }

  public IChatClient Rent(
    string apiKey,
    string endpoint,
    string model,
    bool enableSensitiveTelemetry,
    ChatTargetOrigin chatTargetOrigin)
  {
    lock (GateLock)
    {
      ClientClock++;
      ClientCacheKey clientCacheKey = new(endpoint, model, apiKey, enableSensitiveTelemetry, chatTargetOrigin);
      if (LiveClients.TryGetValue(clientCacheKey, out CachedChatClient? existingCachedChatClient))
      {
        existingCachedChatClient.Uses++;
        existingCachedChatClient.LastUsed = ClientClock;
        return existingCachedChatClient.ChatClient;
      }

      while (LiveClients.Count >= MaxCachedClients)
      {
        CachedChatClient oldestCachedChatClient = OldestLive();
        LiveClients.Remove(oldestCachedChatClient.ClientCacheKey);
        oldestCachedChatClient.Evicted = true;
        if (oldestCachedChatClient.Uses == 0)
        {
          oldestCachedChatClient.ChatClient.Dispose();
        }
        else
        {
          IdleEvicted.Add(oldestCachedChatClient);
        }
      }

      IChatClient createdChatClient = AiChatClientFactory.Create(
        apiKey,
        endpoint,
        model,
        enableSensitiveTelemetry,
        chatTargetOrigin);
      LiveClients.Add(
        clientCacheKey,
        new CachedChatClient
        {
          ClientCacheKey = clientCacheKey,
          ChatClient = createdChatClient,
          Uses = 1,
          LastUsed = ClientClock
        });
      return createdChatClient;
    }
  }

  public void Release(IChatClient chatClient)
  {
    lock (GateLock)
    {
      CachedChatClient? entryCachedChatClient = FindCached(chatClient);
      if (entryCachedChatClient is null)
      {
        return;
      }

      if (entryCachedChatClient.Uses > 0)
      {
        entryCachedChatClient.Uses--;
      }

      if (entryCachedChatClient.Evicted && entryCachedChatClient.Uses == 0)
      {
        IdleEvicted.Remove(entryCachedChatClient);
        entryCachedChatClient.ChatClient.Dispose();
      }
    }
  }

  public void Dispose()
  {
    IChatClient[] clients;
    lock (GateLock)
    {
      List<IChatClient> pending = [];
      foreach (CachedChatClient entryCachedChatClient in LiveClients.Values)
      {
        pending.Add(entryCachedChatClient.ChatClient);
      }

      foreach (CachedChatClient cachedChatClient in IdleEvicted)
      {
        pending.Add(cachedChatClient.ChatClient);
      }

      clients = [.. pending];
      LiveClients.Clear();
      IdleEvicted.Clear();
    }

    foreach (IChatClient chatClient in clients)
    {
      chatClient.Dispose();
    }
  }

  private CachedChatClient OldestLive()
  {
    CachedChatClient? oldestCachedChatClient = null;
    foreach (CachedChatClient candidateCachedChatClient in LiveClients.Values)
    {
      if (oldestCachedChatClient is null || candidateCachedChatClient.LastUsed < oldestCachedChatClient.LastUsed)
      {
        oldestCachedChatClient = candidateCachedChatClient;
      }
    }

    return oldestCachedChatClient ?? throw new InvalidOperationException("The chat client cache was empty.");
  }

  private CachedChatClient? FindCached(IChatClient chatClient)
  {
    foreach (CachedChatClient entryCachedChatClient in LiveClients.Values)
    {
      if (ReferenceEquals(entryCachedChatClient.ChatClient, chatClient))
      {
        return entryCachedChatClient;
      }
    }

    foreach (CachedChatClient cachedChatClient in IdleEvicted)
    {
      if (ReferenceEquals(cachedChatClient.ChatClient, chatClient))
      {
        return cachedChatClient;
      }
    }

    return null;
  }

  private sealed class CachedChatClient
  {
    public required ClientCacheKey ClientCacheKey { get; init; }

    public required IChatClient ChatClient { get; init; }

    public int Uses { get; set; }

    public bool Evicted { get; set; }

    public long LastUsed { get; set; }
  }

  private readonly record struct ClientCacheKey(
    string Endpoint,
    string Model,
    string ApiKey,
    bool EnableSensitiveTelemetry,
    ChatTargetOrigin ChatTargetOrigin)
  {
    public override string ToString() => Endpoint + " " + Model;
  }
}
