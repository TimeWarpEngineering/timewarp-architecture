#region Purpose
// Declares the menu placement and optional heading title for an application-owned NavGroup enum member.
#endregion

#region Design
// Placed on members of an application-owned enum (for example NavGroup) so the menu arrangement
// lives in one file while the template owns the fixed NavPlacement vocabulary.
// Title defaults to null, which tells PageSourceGenerator to use the enum member name; an explicit
// empty string (Title = "") marks a flat group rendered without a category heading (such as Main).
#endregion

namespace TimeWarp.Architecture.Attributes;

/// <summary>
/// Assigns a navigation group enum member to a fixed <see cref="NavPlacement"/> and optionally
/// declares its menu heading.
/// </summary>
[AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = false)]
public sealed class NavGroupInAttribute : Attribute
{
  /// <summary>The menu placement where pages in this group render.</summary>
  public NavPlacement Placement { get; }

  /// <summary>
  /// Display heading for this group. Omit (null) to use the enum member name; set to
  /// <see cref="string.Empty"/> for a flat group rendered without a category heading.
  /// </summary>
  public string? Title { get; set; }

  /// <summary>Assigns the enum member to <paramref name="placement"/>.</summary>
  public NavGroupInAttribute(NavPlacement placement)
  {
    Placement = placement;
  }
}
