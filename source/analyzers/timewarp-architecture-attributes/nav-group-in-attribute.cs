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

[AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = false)]
public sealed class NavGroupInAttribute : Attribute
{
  public NavPlacement NavPlacement { get; }

  public string? Title { get; set; }

  public NavGroupInAttribute(NavPlacement navPlacement)
  {
    NavPlacement = navPlacement;
  }
}
