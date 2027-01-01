#region Purpose
// The scope and object name a slice passes to its own blob store.
#endregion

#region Design
// The store owns the slice segment and prefixes it. A caller cannot name another slice's key.
// Each segment is one lowercase token, so a dotted namespace is not a path. The full key is
// three segments and is write-once: a second put of the same name is a rejection, because a
// receipt names those exact bytes. The default value is not a name. ThrowIfUninitialized
// rejects it before any store builds a key, and every adapter calls that method.
#endregion

namespace TimeWarp.Architecture.Blobs;

public readonly record struct BlobName
{
  public const int MaxScopeLength = 64;

  public const int MaxNameLength = 64;

  public string Scope { get; }

  public string Name { get; }

  private BlobName(string scope, string name)
  {
    Scope = scope;
    Name = name;
  }

  public static BlobName Create(string scope, string name)
  {
    if (!IsSegment(scope, MaxScopeLength))
    {
      throw new ArgumentException("Scope must be a lowercase token.", nameof(scope));
    }

    if (!IsSegment(name, MaxNameLength))
    {
      throw new ArgumentException("Name must be a lowercase token.", nameof(name));
    }

    return new BlobName(scope, name);
  }

  public static void ThrowIfUninitialized(BlobName blobName)
  {
    if (IsSegment(blobName.Scope, MaxScopeLength) && IsSegment(blobName.Name, MaxNameLength))
    {
      return;
    }

    throw new ArgumentException("Blob name must come from BlobName.Create.", nameof(blobName));
  }

  internal static bool IsSegment(string? value, int maxLength)
  {
    if (string.IsNullOrEmpty(value) || value.Length > maxLength)
    {
      return false;
    }

    if (value[0] == '-' || value[^1] == '-')
    {
      return false;
    }

    foreach (char character in value)
    {
      if (character is not (>= 'a' and <= 'z' or >= '0' and <= '9' or '-'))
      {
        return false;
      }
    }

    return true;
  }
}
