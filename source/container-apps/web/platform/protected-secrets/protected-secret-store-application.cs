#region Purpose
// Named secret port: ciphertext stays in the store, callers see status or plaintext only.
#endregion

#region Design
// Task 398 stores the site xAI API key here. Task 399 stores each user's key as another row,
// named user.{id}.chat.api-key with a purpose that includes that id, not a second table. The record has no ciphertext and no
// plaintext: Find is the admin status, Unprotect is the server-side read. StorageAvailable is
// false when this process has no durable ring (postgres off, or no connection string). The
// unavailable implementation is that case. The EF implementation is registered only beside
// PersistKeysToDbContext. A suffix is the last four characters, kept so admin can say
// "ends in …xxxx" without unprotecting. The purpose string is stored with the row and must match
// on unprotect, so a row protected for one purpose cannot be opened with another.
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
    PrincipalId setByPrincipalId,
    DateTimeOffset setAt,
    CancellationToken cancellationToken);

  Task<string?> UnprotectAsync(string name, string purpose, CancellationToken cancellationToken);

  Task<bool> ClearAsync(string name, CancellationToken cancellationToken);
}
