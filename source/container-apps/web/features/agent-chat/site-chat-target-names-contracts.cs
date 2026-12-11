#region Purpose
// Row name and Data Protection purpose of the site chat target.
#endregion

#region Design
// The purpose is specific to this secret. dotnet new rewrites the TimeWarp.Architecture literal
// with the generated app's name, same as the Data Protection application name, so two apps do not
// share a purpose string. The user target uses a different name and purpose on the same store.
// The protected payload is ChatTarget JSON (endpoint, model, api key), not the bare key (task 454).
// Rows written under earlier names and purposes are not read.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

public static class SiteChatTargetNames
{
  public const string Name = "site.chat.api-key";

  public const string Purpose = "TimeWarp.Architecture.ChatApiKey";
}
