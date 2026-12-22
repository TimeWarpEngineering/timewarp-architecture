#region Purpose
// page_context facts for pages that declare credentials actions (Settings, Passkeys).
#endregion

#region Design
// The agent revokes and renames by id and must know which rows the server allows it to touch, so
// each credential carries its id, type, nickname, label and the server's flags (CanRevoke,
// CanRename); canLinkMicrosoft365 is the server's link flag. These are the values the page's own
// buttons read. Nothing here is computed on the client.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

partial class CredentialsState : IAgentPageFacts
{
  public void AddAgentPageFacts(JsonObject documentJsonObject, string path)
  {
    ArgumentNullException.ThrowIfNull(documentJsonObject);
    JsonArray credentialsJsonArray = [];
    foreach (GetCredentials.CredentialSummary credentialSummary in Credentials ?? [])
    {
      credentialsJsonArray.Add
      (
        (JsonNode?)new JsonObject
        {
          ["id"] = credentialSummary.CredentialId.Value.ToString("D"),
          ["type"] = credentialSummary.CredentialType.ToString(),
          ["nickname"] = credentialSummary.Nickname,
          ["label"] = credentialSummary.Label,
          ["isActive"] = credentialSummary.IsActive,
          ["canRevoke"] = credentialSummary.CanRevoke,
          ["canRename"] = credentialSummary.CanRename,
        }
      );
    }

    documentJsonObject["canLinkMicrosoft365"] = CanLinkMicrosoft365;
    documentJsonObject["canAddPasskey"] = CanAddPasskey;
    documentJsonObject["credentials"] = credentialsJsonArray;
  }
}
