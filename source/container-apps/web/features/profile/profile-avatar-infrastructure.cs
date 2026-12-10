#region Purpose
// Stored custom avatar for one profile: media type, content hash, and bytes.
#endregion

#region Design
// Not an aggregate. The profile id is the primary key and the foreign key, so deleting the
// profile removes the avatar. Bytes stay on this row so a profile query does not load them.
// Replace is the upsert write. Callers pass a canonical content type and a 16-character hash.
#endregion

namespace TimeWarp.Architecture.Features.Profiles.Infrastructure;

public sealed class ProfileAvatar
{
  public ProfileAvatar(
    ProfileId profileId,
    string contentType,
    string hash,
    byte[] bytes,
    DateTimeOffset updatedAtUtc)
  {
    ArgumentNullException.ThrowIfNull(bytes);
    ProfileId = profileId;
    ContentType = RequireText(contentType);
    Hash = RequireText(hash);
    Bytes = bytes;
    UpdatedAtUtc = updatedAtUtc;
  }

  public ProfileId ProfileId { get; }

  public string ContentType { get; private set; }

  public string Hash { get; private set; }

  public byte[] Bytes { get; private set; }

  public DateTimeOffset UpdatedAtUtc { get; private set; }

  public void Replace(string contentType, string hash, byte[] bytes, DateTimeOffset updatedAtUtc)
  {
    ArgumentNullException.ThrowIfNull(bytes);
    ContentType = RequireText(contentType);
    Hash = RequireText(hash);
    Bytes = bytes;
    UpdatedAtUtc = updatedAtUtc;
  }

  private static string RequireText(string value)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(value);
    return value;
  }
}
