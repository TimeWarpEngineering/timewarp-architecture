#region Purpose
// Reads an avatar upload under the size cap and checks it with ProfileAvatarValidator.
#endregion

#region Design
// The stream can be read once, so FluentValidation does not touch it. A body past MaxBytes
// stops at MaxBytes + 1. When that read also saw end-of-stream, the problem names the exact
// count. When more bytes remain, it says "at least". Empty, format, dimension, and truncated
// failures are 400. Too large is 413. The canonical content type on the accepted value comes
// from the header sniff.
#endregion

namespace TimeWarp.Architecture.Features.Profiles.Application;

public readonly record struct ProfileAvatarAccepted(byte[] Bytes, ProfileAvatarVerdict ProfileAvatarVerdict);

public static class ProfileAvatarContent
{
  public static async Task<OneOf<ProfileAvatarAccepted, SharedProblemDetails>> ReadAsync(
    Stream contentStream,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(contentStream);
    await using MemoryStream memoryStream = new();
    byte[] buffer = new byte[81920];
    long total = 0;
    while (true)
    {
      int read = await contentStream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
      if (read == 0)
      {
        break;
      }

      long room = ProfileAvatarRules.MaxBytes + 1L - total;
      if (read > room)
      {
        return ProfileProblems.AvatarTooLarge(
          ProfileAvatarRules.TooLargeAtLeastDetail(ProfileAvatarRules.MaxBytes + 1L));
      }

      total += read;
      if (total > ProfileAvatarRules.MaxBytes)
      {
        int extra = await contentStream.ReadAsync(buffer.AsMemory(0, 1), cancellationToken).ConfigureAwait(false);
        return extra == 0
          ? ProfileProblems.AvatarTooLarge(ProfileAvatarRules.TooLargeDetail(total))
          : ProfileProblems.AvatarTooLarge(
            ProfileAvatarRules.TooLargeAtLeastDetail(ProfileAvatarRules.MaxBytes + 1L));
      }

      await memoryStream.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
    }

    byte[] bytes = memoryStream.ToArray();
    OneOf<ProfileAvatarVerdict, ProfileAvatarFailure> inspected = ProfileAvatarValidator.Inspect(bytes);
    if (inspected.TryPickT1(out ProfileAvatarFailure profileAvatarFailure, out ProfileAvatarVerdict profileAvatarVerdict))
    {
      return profileAvatarFailure.ProfileAvatarFailureKind == ProfileAvatarFailureKind.TooLarge
        ? ProfileProblems.AvatarTooLarge(profileAvatarFailure.Detail)
        : ProfileProblems.InvalidAvatar(profileAvatarFailure.Detail);
    }

    return new ProfileAvatarAccepted(bytes, profileAvatarVerdict);
  }
}

public static class ProfileAvatarHash
{
  public static string Compute(ReadOnlySpan<byte> bytes)
  {
    Span<byte> hash = stackalloc byte[SHA256.HashSizeInBytes];
    SHA256.HashData(bytes, hash);
    return Convert.ToHexStringLower(hash[..(ProfileAvatarRules.HashHexLength / 2)]);
  }
}
