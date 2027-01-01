#region Purpose
// Try to exclude competing work by name without waiting.
#endregion

#region Design
// Postgres requires the caller's open transaction and releases the lock at transaction end.
// Without Postgres the DI scope owns a process-local lock. It cannot exclude another process.
// Re-entering a name in the owning transaction or local scope succeeds without extending its lifetime.
// Manual directory sync still waits on DirectoryMemory in that configuration.
// Keep template names in AdvisoryLockNames. Older replicas lock DirectorySyncKey directly,
// so the directory name must always resolve to that same integer.
#endregion

namespace TimeWarp.Architecture.Persistence;

public interface IAdvisoryLock
{
  Task<bool> TryEnter(string name, CancellationToken cancellationToken = default);
}

public static class AdvisoryLockNames
{
  public const string DirectorySync = "directory-sync";
}

public static class AdvisoryLockKeys
{
  public const long DirectorySyncKey = 7831286459201;

  public static long For(string name)
  {
    ArgumentNullException.ThrowIfNull(name);
    if (name == AdvisoryLockNames.DirectorySync) return DirectorySyncKey;

    byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(name));
    return System.Buffers.Binary.BinaryPrimitives.ReadInt64BigEndian(hash);
  }
}
