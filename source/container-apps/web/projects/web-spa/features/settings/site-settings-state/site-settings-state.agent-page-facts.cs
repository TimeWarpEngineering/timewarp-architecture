#region Purpose
// page_context facts for pages that declare a SiteSettingsState action.
#endregion

#region Design
// UpdateSiteSettings replaces the authentication policy and carries a Version token, so the agent
// must echo those fields and the version. It does not send assistantName. UpdateAssistantName
// sends assistantName and the same version. UpdateAiByokMode sends aiByokMode and the same
// version. UpdateAssistantScopeMode sends assistantScopeMode and UpdateAssistantScopeInstructions
// sends scopeInstructions (empty means defaultScopeInstructions), each with the same version
// (task 620). UpdateSiteSettings also sends passkeyAudience. setupChecklist is the
// rows still showing on Admin → Setup; dismissable says whether MarkAuthenticationSetupIntended
// may take the row's id (task 615). assistantEnabled (task 635) is whether Ask is offered;
// UpdateAssistantEnabled sends it with the same version, and marking assistant-no-chat-target
// intended turns it off. The host key lives on
// ChatTargetState, so this snapshot does not carry it. hasSnapshot
// is false until fetch has stored a GetSiteSettings.Response. A missing response writes null
// facts rather than the type's defaults. Every page that declares an action on this state sees
// the same snapshot.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

partial class SiteSettingsState : IAgentPageFacts
{
  public void AddAgentPageFacts(JsonObject documentJsonObject, string path)
  {
    ArgumentNullException.ThrowIfNull(documentJsonObject);
    GetSiteSettings.Response? settingsResponse = SiteSettingsResponse;
    documentJsonObject["hasSnapshot"] = settingsResponse is not null;
    JsonArray tenantsJsonArray = [];
    JsonArray setupChecklistJsonArray = [];
    if (settingsResponse is not null)
    {
      foreach (EntraAcceptedTenant entraAcceptedTenant in settingsResponse.EntraAcceptedTenants)
      {
        tenantsJsonArray.Add
        (
          (JsonNode?)new JsonObject
          {
            ["tenantId"] = entraAcceptedTenant.TenantId.ToString("D"),
            ["domain"] = entraAcceptedTenant.Domain,
            ["displayName"] = entraAcceptedTenant.DisplayName,
          }
        );
      }

      foreach (AuthenticationSetupChecklistItem authenticationSetupChecklistItem in settingsResponse.SetupChecklist)
      {
        setupChecklistJsonArray.Add
        (
          (JsonNode?)new JsonObject
          {
            ["id"] = authenticationSetupChecklistItem.Id,
            ["text"] = authenticationSetupChecklistItem.Text,
            ["dismissable"] = authenticationSetupChecklistItem.Dismissable,
          }
        );
      }
    }

    JsonObject siteSettingsJsonObject = new()
    {
      ["entraSignInEnabled"] = null,
      ["entraAllowBootstrap"] = null,
      ["passkeyAudience"] = settingsResponse?.PasskeyAudience.ToString(),
      ["passkeyPromptMode"] = settingsResponse?.PasskeyPromptMode.ToString(),
      ["assistantName"] = settingsResponse?.AssistantName,
      ["aiByokMode"] = settingsResponse?.AiByokMode.ToString(),
      ["assistantScopeMode"] = settingsResponse?.AssistantScopeMode.ToString(),
      ["scopeInstructions"] = settingsResponse?.ScopeInstructions,
      ["assistantEnabled"] = null,
      ["defaultScopeInstructions"] = settingsResponse?.DefaultScopeInstructions,
      ["entraTenantAcceptanceMode"] = settingsResponse?.EntraTenantAcceptanceMode.ToString(),
      ["entraAcceptedTenants"] = tenantsJsonArray,
      ["setupChecklist"] = setupChecklistJsonArray,
      ["version"] = null,
    };
    if (settingsResponse is not null)
    {
      siteSettingsJsonObject["entraSignInEnabled"] = JsonValue.Create(settingsResponse.EntraSignInEnabled);
      siteSettingsJsonObject["entraAllowBootstrap"] = JsonValue.Create(settingsResponse.EntraAllowBootstrap);
      siteSettingsJsonObject["version"] = JsonValue.Create(settingsResponse.Version);
      siteSettingsJsonObject["assistantEnabled"] = JsonValue.Create(settingsResponse.AssistantEnabled);
    }

    documentJsonObject["siteSettings"] = siteSettingsJsonObject;
  }
}
