#region Purpose
// Register Microsoft 365 sign-in in the administrator menu under the settings permission.
#endregion

namespace TimeWarp.Architecture.Features.Admin.SiteSettings;

[Page("/admin/microsoft-365", "/admin/entra-provisioning", Policy = PermissionIds.SettingsWrite, Navigable = true, Description = "Manage Microsoft 365 sign-in.")]
[Nav(NavGroup.Admin, Order = 8)]
[Authorize(Policy = PermissionIds.SettingsWrite)]
partial class MicrosoftSetupPage;
