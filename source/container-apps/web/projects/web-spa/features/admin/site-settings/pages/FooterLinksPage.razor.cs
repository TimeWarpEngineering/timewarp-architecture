#region Purpose
// Register the footer editor alongside the other protected site settings pages.
#endregion

namespace TimeWarp.Architecture.Features.Admin.SiteSettings;

[Page("/Admin/FooterLinks", Policy = PermissionIds.SettingsWrite, Navigable = true, Description = "Manage the icon links shown in the site footer.")]
[Nav(NavGroup.Admin, Order = 6)]
[Authorize(Policy = PermissionIds.SettingsWrite)]
[CrossSliceReference(typeof(SiteSettingsState), "The footer editor loads and updates the Settings singleton.")]
partial class FooterLinksPage;
