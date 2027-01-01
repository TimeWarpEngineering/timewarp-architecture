#region Purpose
// Hold process-local named locks until the owning service scope ends.
#endregion

namespace TimeWarp.Architecture.Persistence;

public sealed class AdvisoryLockRegistry : IDisposable
{
  private readonly ConcurrentDictionary<string, SemaphoreSlim> Gates = new(StringComparer.Ordinal);

  internal SemaphoreSlim Gate(string name) => Gates.GetOrAdd(name, static _ => new SemaphoreSlim(1, 1));

  public void Dispose()
  {
    foreach (SemaphoreSlim semaphoreSlim in Gates.Values) semaphoreSlim.Dispose();
  }
}

public sealed class InMemoryAdvisoryLock(AdvisoryLockRegistry advisoryLockRegistry) : IAdvisoryLock, IDisposable
{
  private readonly ConcurrentBag<SemaphoreSlim> Held = new();

  public Task<bool> TryEnter(string name, CancellationToken cancellationToken = default)
  {
    SemaphoreSlim semaphoreSlim = advisoryLockRegistry.Gate(name);
    if (!semaphoreSlim.Wait(0, cancellationToken)) return Task.FromResult(false);

    Held.Add(semaphoreSlim);
    return Task.FromResult(true);
  }

  public void Dispose()
  {
    while (Held.TryTake(out SemaphoreSlim? semaphoreSlim)) semaphoreSlim.Release();
  }
}
