#region Purpose
// In-memory store of agentic checkout sessions with expiry and a size cap.
#endregion

#region Design
// Singleton: sessions must outlive the request that created them. A session that is still
// ReadyForPayment after its expiry is treated as gone (TryGet false) and removed; completed and
// canceled sessions stay readable until the store purges them one day after expiry, so an agent
// can read its receipt. TryAdd purges first, then refuses when MaxOpenSessions sessions are
// already held (the service answers 503 checkout_busy). No persistence: a restart drops open
// carts, which an agent recreates; a completed purchase's durable effect is the ledger credit and
// the x402 settlement, not this store.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout.Application;

public interface ICheckoutSessionStore
{
  bool TryAdd(CheckoutSession checkoutSession, int maxOpenSessions, DateTimeOffset now);

  CheckoutSession? Find(CheckoutSessionId checkoutSessionId, DateTimeOffset now);
}

public sealed class InMemoryCheckoutSessionStore : ICheckoutSessionStore
{
  private static readonly TimeSpan FinishedRetention = TimeSpan.FromDays(1);

  private readonly ConcurrentDictionary<CheckoutSessionId, CheckoutSession> Sessions = new();

  public bool TryAdd(CheckoutSession checkoutSession, int maxOpenSessions, DateTimeOffset now)
  {
    ArgumentNullException.ThrowIfNull(checkoutSession);
    Purge(now);
    if (Sessions.Count >= maxOpenSessions)
    {
      return false;
    }

    return Sessions.TryAdd(checkoutSession.CheckoutSessionId, checkoutSession);
  }

  public CheckoutSession? Find(CheckoutSessionId checkoutSessionId, DateTimeOffset now)
  {
    if (!Sessions.TryGetValue(checkoutSessionId, out CheckoutSession? checkoutSession))
    {
      return null;
    }

    if (checkoutSession.IsExpired(now))
    {
      Sessions.TryRemove(checkoutSessionId, out _);
      return null;
    }

    return checkoutSession;
  }

  private void Purge(DateTimeOffset now)
  {
    foreach (KeyValuePair<CheckoutSessionId, CheckoutSession> sessionKeyValuePair in Sessions)
    {
      CheckoutSession checkoutSession = sessionKeyValuePair.Value;
      if (checkoutSession.IsExpired(now) || now - checkoutSession.ExpiresAt > FinishedRetention)
      {
        Sessions.TryRemove(sessionKeyValuePair.Key, out _);
      }
    }
  }
}
