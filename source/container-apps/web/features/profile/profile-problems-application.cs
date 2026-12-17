#region Purpose
// Shared SharedProblemDetails factories for profile application handlers.
#endregion

#region Design
// Slice-local (internal static) so other product slices cannot take a TWA0009 dependency on
// Profiles.Application. Unauthenticated is defense-in-depth: UpdateProfile is [EndpointAuthorize].
#endregion

namespace TimeWarp.Architecture.Features.Profiles.Application;

internal static class ProfileProblems
{
  public static SharedProblemDetails Unauthenticated() => new()
  {
    Title = "Unauthenticated",
    Status = 401,
    Detail = "No authenticated principal."
  };

  public static SharedProblemDetails Forbidden() => new()
  {
    Title = "Forbidden",
    Status = 403,
    Detail = "The caller may not read this profile."
  };

  public static SharedProblemDetails InvalidAvatar(string detail) => new()
  {
    Title = "Invalid avatar",
    Status = 400,
    Detail = detail
  };

  public static SharedProblemDetails AvatarTooLarge(string detail) => new()
  {
    Title = "Avatar too large",
    Status = 413,
    Detail = detail
  };

  public static SharedProblemDetails AvatarNotFound() => new()
  {
    Title = "Avatar not found",
    Status = 404,
    Detail = "This profile has no custom avatar."
  };
}
