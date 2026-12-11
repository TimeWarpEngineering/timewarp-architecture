#region Purpose
// Name and Data Protection purpose of one user's xAI API key.
#endregion

#region Design
// The row name sits beside site.chat.api-key on the same store. The purpose includes the user id
// so user A's ciphertext cannot be unprotected with user B's purpose. dotnet new rewrites the
// TimeWarp.Architecture literal with the generated app's name, same as the site purpose. The
// length bound is the site bound: the stored suffix must not be the whole secret. The id is the
// principal id in "D" form, which is lowercase.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

public static class UserChatTargetNames
{
  public const string PurposePrefix = "TimeWarp.Architecture.ChatApiKey.User:";

  public static string NameFor(PrincipalId principalId) => "user." + principalId.Value.ToString("D") + ".chat.api-key";

  public static string PurposeFor(PrincipalId principalId) => PurposePrefix + principalId.Value.ToString("D");
}
