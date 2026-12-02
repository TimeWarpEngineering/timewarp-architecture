#region Purpose
// Fixed menu placements owned by the template so navigation groups declare where they render without string names.
#endregion

#region Design
// Lives in TimeWarp.Architecture.Attributes (not emitted internal by PageSourceGenerator) so every
// assembly — web-spa, integration tests, and future menu components — shares one public enum type
// and Roslyn binds [NavGroupIn(NavPlacement.X)] with full semantic resolution.
// Task 556 defines Sidebar, SidebarBottom (the pinned lower sidebar band), and Account; task 557
// adds Footer (the shell footer link row in TimeWarpPage.razor).
#endregion

namespace TimeWarp.Architecture.Attributes;

/// <summary>Fixed menu surface where a navigation group renders.</summary>
public enum NavPlacement
{
  /// <summary>Primary sidebar navigation.</summary>
  Sidebar = 0,

  /// <summary>Pinned bottom section of the sidebar navigation.</summary>
  SidebarBottom = 1,

  /// <summary>Account menu triggered from the profile control.</summary>
  Account = 2,

  /// <summary>Shell footer link row.</summary>
  Footer = 3,
}
