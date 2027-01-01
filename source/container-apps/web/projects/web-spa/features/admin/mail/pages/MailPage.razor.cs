#region Purpose
// Register mail diagnostics under the existing administrator permission.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Mail;

[Page("/Admin/Mail", Policy = PermissionIds.AdminAccess, Navigable = true, Description = "Inspect delivery settings and send a test message.")]
[Nav(NavGroup.Admin, Order = 9)]
[Authorize(Policy = PermissionIds.AdminAccess)]
partial class MailPage;
