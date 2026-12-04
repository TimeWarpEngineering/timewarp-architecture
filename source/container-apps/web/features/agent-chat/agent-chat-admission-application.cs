#region Purpose
// Per-principal concurrency and rate limit for the chat relay, so the endpoint is not an open proxy.
#endregion

#region Design
// Two concurrent calls and thirty per minute, matching CompleteAgentChat's constants. The rate
// permit is consumed at admission; the semaphore is held until the caller disposes the lease.
// WaitAsync is required: a synchronous SemaphoreSlim.Wait faults single-threaded WASM, and this
// type must not grow that pattern even though it runs on the server. The gate dictionary grows
// with distinct principals and is acceptable for the template.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

using static TimeWarp.Architecture.Features.AgentChats.CompleteAgentChat;

public sealed class AgentChatAdmission : IDisposable
{
  private readonly ConcurrentDictionary<string, PrincipalGate> Gates = new(StringComparer.Ordinal);

  public async ValueTask<AdmissionLease> TryAdmitAsync
  (
    string principalId,
    CancellationToken cancellationToken
  )
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(principalId);
    PrincipalGate principalGate = Gates.GetOrAdd(principalId, static _ => new PrincipalGate());
    if (!await principalGate.ConcurrencySemaphoreSlim.WaitAsync(0, cancellationToken).ConfigureAwait(false))
    {
      return new AdmissionLease(null);
    }

    RateLimitLease rateLimitLease;
    try
    {
      rateLimitLease = await principalGate.FixedWindowRateLimiter.AcquireAsync(1, cancellationToken).ConfigureAwait(false);
    }
    catch
    {
      principalGate.ConcurrencySemaphoreSlim.Release();
      throw;
    }

    if (!rateLimitLease.IsAcquired)
    {
      rateLimitLease.Dispose();
      principalGate.ConcurrencySemaphoreSlim.Release();
      return new AdmissionLease(null);
    }

    rateLimitLease.Dispose();
    return new AdmissionLease(principalGate.ConcurrencySemaphoreSlim);
  }

  public void Dispose()
  {
    foreach (PrincipalGate principalGate in Gates.Values)
    {
      principalGate.Dispose();
    }

    Gates.Clear();
  }

  public sealed class AdmissionLease : IDisposable
  {
    private SemaphoreSlim? SemaphoreSlim;

    internal AdmissionLease(SemaphoreSlim? semaphoreSlim)
    {
      SemaphoreSlim = semaphoreSlim;
    }

    public bool Admitted => SemaphoreSlim is not null;

    public void Dispose()
    {
      SemaphoreSlim? semaphoreSlim = Interlocked.Exchange(ref SemaphoreSlim, null);
      semaphoreSlim?.Release();
    }
  }

  private sealed class PrincipalGate : IDisposable
  {
    public SemaphoreSlim ConcurrencySemaphoreSlim { get; } = new(MaxConcurrentPerPrincipal, MaxConcurrentPerPrincipal);

    public FixedWindowRateLimiter FixedWindowRateLimiter { get; } = new
    (
      new FixedWindowRateLimiterOptions
      {
        PermitLimit = MaxRequestsPerMinute,
        Window = TimeSpan.FromMinutes(1),
        QueueLimit = 0,
        AutoReplenishment = true
      }
    );

    public void Dispose()
    {
      ConcurrencySemaphoreSlim.Dispose();
      FixedWindowRateLimiter.Dispose();
    }
  }
}
