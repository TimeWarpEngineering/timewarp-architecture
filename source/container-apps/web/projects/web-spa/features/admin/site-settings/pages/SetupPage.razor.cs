#region Purpose
// Registers the Admin/Setup route and authorize policy; markup and behavior live in SetupPage.razor.
#endregion

#region Design
// Task 615: the administrator setup checklist moved here from Admin/Authentication (task 554), so
// a later row can point at another admin page without moving the page again. Policy =
// settings.write, same gate as Authentication and MarkAuthenticationSetupIntended. Nav order 0
// puts it first under Admin; it stays in the menu after the list is clear. The agent may run
// MarkAuthenticationSetupIntended here, and Authentication no longer declares it.
#endregion

namespace TimeWarp.Architecture.Features.Admin.SiteSettings;

[Page("/Admin/Setup", Policy = PermissionIds.SettingsWrite, Navigable = true, Description = "Setup checklist: open configuration and validation for this instance, each linked to the control that changes it.", AgentActions = [typeof(SiteSettingsState.MarkAuthenticationSetupIntendedActionSet.Action)])]
[Nav(NavGroup.Admin, Order = 0)]
[Authorize(Policy = PermissionIds.SettingsWrite)]
[CrossSliceReference(typeof(SiteSettingsState), "Admin Setup reads the checklist on the Settings slice site-settings singleton and marks rows intended.")]
partial class SetupPage;
