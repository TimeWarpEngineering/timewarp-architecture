#region Purpose
// Registers the Admin/Authentication route and authorize policy; markup and behavior live in AuthenticationPage.razor.
#endregion

#region Design
// Task 225: site Entra policy and passkey prompt belong under Admin, not personal /Settings.
// Policy = settings.write (same as UpdateSiteSettings). settings.read stays self-service for
// /Settings and GetSiteSettings. Not moved into admin.* — see PermissionIds Design (task 225).
// The menu lists it under NavGroup.Admin ([Nav(NavGroup.Admin, Order = 4)]) for principals with settings.write. SiteSettingsState
// is the Settings slice. The agent may run UpdateSiteSettings here (AgentActions).
// The assistant name is Admin → AI (UpdateAssistantName), not this page.
// Task 231: policy fields bind ISiteSettingsDetails via EditForm + FluentButton submit
// (RoleForm pattern). The working copy is UpdateSiteSettings.Command, built with From.
// The tenant line stays outside the form and reads the stored response. The home tenant from
// configuration is a fixed row of the accepted-tenant list (task 555).
// Task 234: FormSection / FormGrid / FormField / FormActions; FluentSelect for
// PasskeyPromptMode; no page-local twe-settings CSS.
// Task 549: the accepted-tenant field is the one page-local stylesheet
// (AuthenticationPage.razor.css). FluentStack's gap is an inline pixel length.
// Task 554: the setup checklist is the stored GetSiteSettings.SetupChecklist, rendered above
// the form. "This is intended" dispatches MarkAuthenticationSetupIntended. The element ids
// on the controls are the catalog anchors.
#endregion

namespace TimeWarp.Architecture.Features.Admin.SiteSettings;

[Page("/Admin/Authentication", Policy = PermissionIds.SettingsWrite, Navigable = true, Description = "Site authentication settings, including the passkey prompt.", AgentActions = [typeof(SiteSettingsState.UpdateSiteSettingsActionSet.Action), typeof(SiteSettingsState.MarkAuthenticationSetupIntendedActionSet.Action)])]
[Nav(NavGroup.Admin, Order = 4)]
[Authorize(Policy = PermissionIds.SettingsWrite)]
[CrossSliceReference(typeof(SiteSettingsState), "Admin Authentication edits the Settings slice site-settings singleton.")]
partial class AuthenticationPage;
