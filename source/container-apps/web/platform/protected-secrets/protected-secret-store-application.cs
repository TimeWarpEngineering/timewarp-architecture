#region Purpose
// Named secret port: ciphertext stays in the store, callers see status or plaintext only.
#endregion

#region Design
// The site chat target is one row here. Each user's target is another row, named
// user.{id}.chat.api-key with a purpose that includes that id, not a second table. The record has
// no ciphertext and no plaintext: Find is the admin status, Unprotect is the server-side read.
// StorageAvailable is false when this process has no durable ring (postgres off, or no connection
// string). The unavailable implementation is that case. The EF implementation is registered only
// beside PersistKeysToDbContext. The caller passes the suffix, so admin can say "ends in …xxxx"
// without unprotecting even when the plaintext is a JSON payload whose last characters are not
// the key's (task 454). ProtectedSecretSuffix.From is the last four characters of a key. The
// purpose string is stored with the row and must match on unprotect, so a row protected for one
// purpose cannot be opened with another.
// StorageAvailable: False when this host cannot store a secret that survives a restart.
#endregion

namespace TimeWarp.Architecture.Secrets;

public sealed record ProtectedSecretRecord(
  string Name,
  string Purpose,
  string Suffix,
  DateTimeOffset SetAt,
  PrincipalId SetByPrincipalId);

public static class ProtectedSecretSuffix
{
  public const int Length = 4;

  public static string From(string plaintext)
  {
    ArgumentNullException.ThrowIfNull(plaintext);
    string trimmed = plaintext.Trim();
    return trimmed.Length <= Length ? trimmed : trimmed[^Length..];
  }
}

public enum ProtectedSecretWrite
{
  Inserted,

  Replaced
}

public interface IProtectedSecretStore
{
  bool StorageAvailable { get; }

  Task<ProtectedSecretRecord?> FindAsync(string name, CancellationToken cancellationToken);

  Task<ProtectedSecretWrite> SetAsync(
    string name,
    string purpose,
    string plaintext,
    string suffix,
    PrincipalId setByPrincipalId,
    DateTimeOffset setAt,
    CancellationToken cancellationToken);

  Task<string?> UnprotectAsync(string name, string purpose, CancellationToken cancellationToken);

  Task<bool> ClearAsync(string name, CancellationToken cancellationToken);
}
