#region Purpose
// Register mail diagnostics under the existing administrator permission.
#endregion

namespace TimeWarp.Architecture.Features;

[Page("/Admin/Mail", Policy = PermissionIds.AdminAccess, Navigable = true, Description = "Inspect delivery settings and send a test message.")]
[Nav(NavGroup.Admin, Order = 9)]
[Authorize(Policy = PermissionIds.AdminAccess)]
partial class MailPage;

public sealed record MailAdminSummary(string Sender, bool FromSet, string Delivery, bool Fenced,
  int Domains, int Addresses, bool Durable, string Last, string FormField, string Token);
