#region Purpose
// Share avatar column limits between web-contracts and web-domain through their common web-ids reference.
#endregion

namespace TimeWarp.Architecture.Features.Profiles;

public static class ProfileAvatarLimits
{
  public const int HashHexLength = 16;

  public const int ContentTypeMaxLength = 32;
}
