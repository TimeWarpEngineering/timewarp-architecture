#region Purpose
// Link from one setup-checklist sentence to the control that changes that state, on its admin page.
#endregion

#region Design
// The href is the item's page path plus the fragment, with the leading slash trimmed
// (Admin/Authentication#id). <base href="/"> resolves a bare #id to /#id, which leaves the page
// (task 554, review round 1 M1). Since task 615 the sentence is on Admin/Setup and the control is
// on another page, so the click is a route change: it is a RouteLink, which dispatches
// RouteState.ChangeRoute (TWA0050), and the router scrolls to the fragment once the page renders.
#endregion

namespace TimeWarp.Architecture.Features.Admin.SiteSettings;

partial class SetupChecklistPoint;
