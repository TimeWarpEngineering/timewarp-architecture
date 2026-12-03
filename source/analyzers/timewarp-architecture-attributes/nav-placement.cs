#region Purpose
// Fixed menu placements owned by the template so navigation groups declare where they render without string names.
#endregion

#region Design
// Lives in TimeWarp.Architecture.Attributes (not emitted internal by PageSourceGenerator) so every
// assembly — web-spa, integration tests, and future menu components — shares one public enum type
// and Roslyn binds [NavGroupIn(NavPlacement.X)] with full semantic resolution.
// defines Sidebar, SidebarBottom (the pinned lower sidebar band), and Account;
// adds Footer (the shell footer link row in TimeWarpPage.razor).
#endregion

namespace TimeWarp.Architecture.Attributes;

public enum NavPlacement
{
  Sidebar = 0,

  SidebarBottom = 1,

  Account = 2,

  Footer = 3,
}
