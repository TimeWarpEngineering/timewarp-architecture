#region Purpose
// Registers the Admin/AI route. Markup and behavior live in AiPage.razor. The page sets the site
// chat target (endpoint, model, key), whose target Ask uses, and renames the assistant.
#endregion

#region Design
// settings.write, same gate as the key endpoints and Admin → Authentication. The menu lists it
// under Admin. The agent may run UpdateAssistantName and UpdateAiByokMode here. Both live on
// site settings, so the page takes a cross-slice reference on SiteSettingsState. The set and
// clear key actions stay off the agent: those move a secret. The key field reports dirty
// while it holds text (task 543). The value is not written onto UnsavedChangesState.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Ai;

[Page("/Admin/AI", Policy = PermissionIds.SettingsWrite, Navigable = true, Description = "Set the site chat target (endpoint, model, API key), whose target Ask uses, and the assistant name.", AgentActions = [typeof(SiteSettingsState.UpdateAssistantNameActionSet.Action), typeof(SiteSettingsState.UpdateAiByokModeActionSet.Action)])]
[Nav(NavGroup.Admin, Order = 5)]
[Authorize(Policy = PermissionIds.SettingsWrite)]
[CrossSliceReference(typeof(SiteSettingsState), "Admin AI renames the assistant and sets whose chat target Ask uses, both stored on the Settings slice site-settings singleton.")]
partial class AiPage;
