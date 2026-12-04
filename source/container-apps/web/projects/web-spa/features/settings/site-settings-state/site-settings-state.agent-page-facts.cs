#region Purpose
// page_context facts for pages that declare a SiteSettingsState action.
#endregion

#region Design
// UpdateSiteSettings replaces the authentication policy and carries a Version token, so the agent
// must echo those fields and the version. It does not send assistantName. UpdateAssistantName
// sends assistantName and the same version. UpdateXaiByokMode sends xaiByokMode and the same
// version. UpdateSiteSettings also sends allowNewPasskeyAccounts. setupChecklist is the
// rows still showing on Admin → Authentication. The host key lives on
// XaiApiKeyState, so this snapshot does not carry it. hasSnapshot
// is false until fetch has stored a GetSiteSettings.Response. A missing response writes null
// facts rather than the type's defaults. Both pages that declare an action on this state see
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
          new JsonObject
          {
            ["tenantId"] = entraAcceptedTenant.TenantId.ToString("D"),
            ["domain"] = entraAcceptedTenant.Domain,
          }
        );
      }

      foreach (AuthenticationSetupChecklistItem authenticationSetupChecklistItem in settingsResponse.SetupChecklist)
      {
        setupChecklistJsonArray.Add
        (
          new JsonObject
          {
            ["id"] = authenticationSetupChecklistItem.Id,
            ["text"] = authenticationSetupChecklistItem.Text,
          }
        );
      }
    }

    JsonObject siteSettingsJsonObject = new()
    {
      ["entraSignInEnabled"] = null,
      ["entraAllowBootstrap"] = null,
      ["allowNewPasskeyAccounts"] = null,
      ["passkeyPromptMode"] = settingsResponse?.PasskeyPromptMode.ToString(),
      ["assistantName"] = settingsResponse?.AssistantName,
      ["xaiByokMode"] = settingsResponse?.XaiByokMode.ToString(),
      ["entraTenantAcceptanceMode"] = settingsResponse?.EntraTenantAcceptanceMode.ToString(),
      ["entraAcceptedTenants"] = tenantsJsonArray,
      ["setupChecklist"] = setupChecklistJsonArray,
      ["version"] = null,
    };
    if (settingsResponse is not null)
    {
      siteSettingsJsonObject["entraSignInEnabled"] = JsonValue.Create(settingsResponse.EntraSignInEnabled);
      siteSettingsJsonObject["entraAllowBootstrap"] = JsonValue.Create(settingsResponse.EntraAllowBootstrap);
      siteSettingsJsonObject["allowNewPasskeyAccounts"] = JsonValue.Create(settingsResponse.AllowNewPasskeyAccounts);
      siteSettingsJsonObject["version"] = JsonValue.Create(settingsResponse.Version);
    }

    documentJsonObject["siteSettings"] = siteSettingsJsonObject;
  }
}
