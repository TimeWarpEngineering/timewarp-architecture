#region Purpose
// page_context facts for the page that declares Profile.UpdateProfile.
#endregion

#region Design
// UpdateProfile replaces the whole record, so the agent must echo the current values of every
// field it does not change. hasSnapshot is false until fetch has stored a GetProfile.Response.
#endregion

namespace TimeWarp.Architecture.Features.Profiles;

partial class ProfileState : IAgentPageFacts
{
  public void AddAgentPageFacts(JsonObject documentJsonObject, string path)
  {
    ArgumentNullException.ThrowIfNull(documentJsonObject);
    GetProfile.Response? profileResponse = ProfileResponse;
    documentJsonObject["hasSnapshot"] = profileResponse is not null;
    documentJsonObject["profile"] = new JsonObject
    {
      ["displayName"] = profileResponse?.DisplayName,
      ["email"] = profileResponse?.Email,
      ["language"] = profileResponse?.Language,
      ["region"] = profileResponse?.Region,
      ["theme"] = profileResponse?.Theme,
      ["notifications"] = profileResponse?.Notifications,
    };
  }
}
