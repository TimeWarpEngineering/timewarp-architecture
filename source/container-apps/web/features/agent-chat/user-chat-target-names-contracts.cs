#region Purpose
// Row name and Data Protection purpose of one user's chat target.
#endregion

#region Design
// The row name sits beside site.chat.api-key on the same store. The purpose includes the user id
// so user A's ciphertext cannot be unprotected with user B's purpose. dotnet new rewrites the
// TimeWarp.Architecture literal with the generated app's name, same as the site purpose. The id
// is the principal id in "D" form, which is lowercase.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

public static class UserChatTargetNames
{
  public const string PurposePrefix = "TimeWarp.Architecture.ChatApiKey.User:";

  private const string Prefix = "user.";
  private const string Suffix = ".chat.api-key";

  public static string NameFor(PrincipalId principalId) => Prefix + principalId.Value.ToString("D") + Suffix;

  public static bool TryGetOwner(string name, out PrincipalId principalId)
  {
    ArgumentNullException.ThrowIfNull(name);
    principalId = default;
    if (name.Length <= Prefix.Length + Suffix.Length || !name.StartsWith(Prefix, StringComparison.Ordinal)
      || !name.EndsWith(Suffix, StringComparison.Ordinal)
      || !Guid.TryParseExact(name.AsSpan(Prefix.Length..^Suffix.Length), "D", out Guid owner))
    {
      return false;
    }

    principalId = PrincipalId.From(owner);
    return name == NameFor(principalId);
  }

  public static string PurposeFor(PrincipalId principalId) => PurposePrefix + principalId.Value.ToString("D");
}
