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

/// <summary>Navigation menu groups for this application. Declaration order is group order within each placement.</summary>
public enum NavGroup
{
  /// <summary>Flat top-level sidebar items rendered without a category header.</summary>
  [NavGroupIn(NavPlacement.Sidebar, Title = "")]
  Main,

  /// <summary>Signed-in account menu pages rendered in Profile.razor.</summary>
  [NavGroupIn(NavPlacement.Account)]
  Account,

  /// <summary>Administrator pages.</summary>
  [NavGroupIn(NavPlacement.Sidebar)]
  Admin,

  /// <summary>Sample and demo pages.</summary>
  [NavGroupIn(NavPlacement.Sidebar)]
  Demos,

  /// <summary>Developer and diagnostic pages.</summary>
  [NavGroupIn(NavPlacement.Sidebar)]
  Developer,

  /// <summary>Shell footer links rendered in TimeWarpPage.razor.</summary>
  [NavGroupIn(NavPlacement.Footer, Title = "Resources")]
  Footer,
}
