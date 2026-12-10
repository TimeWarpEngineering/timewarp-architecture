#region Purpose
// Public avatar problem the HTTP endpoint can write when the host rejects the body first.
#endregion

#region Design
// ProfileProblems is internal to this assembly. The upload endpoint lives in Web.Server, so the
// Kestrel 413 path calls this public wrapper. The detail matches a body the handler never saw:
// larger than the one-byte-over cap.
#endregion

namespace TimeWarp.Architecture.Features.Profiles.Application;

public static class ProfileAvatarHttp
{
  public static SharedProblemDetails TooLarge() =>
    ProfileProblems.AvatarTooLarge(
      ProfileAvatarRules.TooLargeAtLeastDetail(ProfileAvatarRules.MaxBytes + 1L));
}
