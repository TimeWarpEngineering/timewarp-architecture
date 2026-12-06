#region Purpose
// In-memory IProtectedSecretStore for browser tests that save an admin xAI key.
#endregion

#region Design
// The default test host has no durable secret store, so Admin → AI renders read-only. A test that
// saves a key registers this store in place of the real one. It keeps the plaintext and the record
// the real store would return (suffix, set time, setter), and a purpose mismatch reads as absent.
#endregion

namespace WebSpaPlaywright_;

internal sealed class MemoryProtectedSecretStore : IProtectedSecretStore
{
  private readonly Dictionary<string, (string Plaintext, ProtectedSecretRecord Record)> Rows = [];

  public bool StorageAvailable => true;

  public Task<ProtectedSecretRecord?> FindAsync(string name, CancellationToken cancellationToken)
  {
    cancellationToken.ThrowIfCancellationRequested();
    lock (Rows)
    {
      return Task.FromResult(Rows.TryGetValue(name, out (string Plaintext, ProtectedSecretRecord Record) row)
        ? row.Record
        : null);
    }
  }

  public Task<ProtectedSecretWrite> SetAsync(
    string name,
    string purpose,
    string plaintext,
    PrincipalId setByPrincipalId,
    DateTimeOffset setAt,
    CancellationToken cancellationToken)
  {
    cancellationToken.ThrowIfCancellationRequested();
    lock (Rows)
    {
      bool inserted = !Rows.ContainsKey(name);
      Rows[name] = (plaintext, new ProtectedSecretRecord(
        name,
        purpose,
        ProtectedSecretSuffix.From(plaintext),
        setAt,
        setByPrincipalId));
      return Task.FromResult(inserted ? ProtectedSecretWrite.Inserted : ProtectedSecretWrite.Replaced);
    }
  }

  public Task<string?> UnprotectAsync(string name, string purpose, CancellationToken cancellationToken)
  {
    cancellationToken.ThrowIfCancellationRequested();
    lock (Rows)
    {
      if (!Rows.TryGetValue(name, out (string Plaintext, ProtectedSecretRecord Record) row)
        || !string.Equals(row.Record.Purpose, purpose, StringComparison.Ordinal))
      {
        return Task.FromResult<string?>(null);
      }

      return Task.FromResult<string?>(row.Plaintext);
    }
  }

  public Task<bool> ClearAsync(string name, CancellationToken cancellationToken)
  {
    cancellationToken.ThrowIfCancellationRequested();
    lock (Rows)
    {
      return Task.FromResult(Rows.Remove(name));
    }
  }
}
