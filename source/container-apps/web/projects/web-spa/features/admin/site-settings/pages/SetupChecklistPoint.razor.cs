#region Purpose
// In-page link from one setup-checklist sentence to the control that changes that state.
#endregion

#region Design
// TWA0050 treats an anchor as navigation. This fragment stays on /Admin/Authentication
// and only scrolls to the control. The opt-out sits on this component so the rest of
// the page still has to dispatch route changes.
// why: task 554
#endregion

namespace TimeWarp.Architecture.Features.Admin.SiteSettings;

[DirectComponentSideEffect("The checklist sentence points at a control on this page. The fragment scrolls to that element and does not change the route.")]
partial class SetupChecklistPoint;
