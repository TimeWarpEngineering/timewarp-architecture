#region Purpose
// In-page link from one setup-checklist sentence to the control that changes that state.
#endregion

#region Design
// TWA0050 treats an anchor as navigation. The href is the page path plus the fragment
// (Admin/Authentication#id). <base href="/"> resolves a bare #id to /#id. blazor.web.js
// 11.0.0 (ft) treats a different pathname as a route change and navigates to Home.
// The path keeps origin, pathname, and search equal, so the click scrolls. The opt-out
// sits on this component so the rest of the page still has to dispatch route changes.
// why: task 554, review round 1 M1
#endregion

namespace TimeWarp.Architecture.Features.Admin.SiteSettings;

[DirectComponentSideEffect("The checklist sentence points at a control on this page. The fragment scrolls to that element and does not change the route.")]
partial class SetupChecklistPoint;
