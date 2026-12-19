#region Purpose
// Stored custom avatar for one profile: media type, content hash, and bytes.
#endregion

#region Design
// ProfilesModel generates the row and its EF mapping. The profile id is both keys, so deleting the
// profile removes the avatar. Bytes stay on this row so a profile query does not load them.
// Replace is the upsert write. Callers pass a canonical content type and a 16-character hash.
#endregion

namespace TimeWarp.Architecture.Features.Profiles.Infrastructure;

public sealed partial class ProfileAvatar
{
  public static ProfileAvatar Create(
    Domain.ProfileId profileId,
    string contentType,
    string hash,
    byte[] bytes,
    DateTimeOffset updatedAtUtc)
  {
    ArgumentNullException.ThrowIfNull(bytes);
    return new ProfileAvatar(profileId, RequireText(contentType), RequireText(hash), bytes, updatedAtUtc);
  }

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
