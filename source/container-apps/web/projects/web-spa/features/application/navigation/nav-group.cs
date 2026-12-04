#region Purpose
// Application-owned navigation groups: their menu placements, headings, and declaration order.
#endregion

#region Design
// One file owns the whole menu arrangement (task 556). Each member declares its fixed
// NavPlacement via [NavGroupIn] and its optional heading via Title (omitted defaults to the enum
// member name; Title = "" renders flat with no category header). Declaration order is the order of
// groups within each placement. Empty groups (such as flag-excluded pages or removed slices)
// render nothing and are not an error.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public enum NavGroup
{
  [NavGroupIn(NavPlacement.Sidebar, Title = "")]
  Main,

  [NavGroupIn(NavPlacement.Account)]
  Account,

  [NavGroupIn(NavPlacement.Sidebar)]
  Admin,

  [NavGroupIn(NavPlacement.Sidebar)]
  Demos,

  [NavGroupIn(NavPlacement.Sidebar)]
  Developer,

  [NavGroupIn(NavPlacement.Footer, Title = "Resources")]
  Footer,
}
