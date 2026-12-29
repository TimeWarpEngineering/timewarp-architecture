#region Purpose
// Register Directory sync in the administrator menu under the settings permission.
#endregion

namespace TimeWarp.Architecture.Features.Admin.DirectorySync;

[Page("/admin/directory-sync", Policy = PermissionIds.SettingsWrite, Navigable = true, Description = "Manage Directory sync.")]
[Nav(NavGroup.Admin, Order = 7)]
[Authorize(Policy = PermissionIds.SettingsWrite)]
partial class DirectorySyncPage;
