#region Purpose
// Registers the /SiteMap route as an anonymous Navigable page placed in the shell footer; markup
// and behavior live in SiteMapPage.razor.
#endregion

#region Design
// Task 558: lists every NavigationDestinations entry the current principal may open, grouped by
// NavGroup declaration order then Order (with unplaced navigable pages last under "Other").
// Anonymous by design (Policy omitted → AuthorizationConstants.Policies.Anonymous) so signed-out
// visitors can open /SiteMap and see the public destinations.
// Task 557 landed NavPlacement.Footer / NavGroup.Footer, so SiteMapPage declares
// [Nav(NavGroup.Footer, Order = 2)] (after FeedbackListPage at Order = 1) and stays out of the
// sidebar and account menu while remaining reachable from the shell footer both signed in and
// signed out.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

[Page("/SiteMap", Navigable = true, Description = "Every page you can open in this application, grouped by section.")]
[Nav(NavGroup.Footer, Order = 2)]
partial class SiteMapPage;
