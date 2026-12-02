#region Purpose
// Declares that a [Page] belongs to a typed navigation group at a group-local position.
#endregion

#region Design
// Separate from [Page(Navigable = true)] (task 556): Navigable controls whether Ctrl-K, Ask,
// WebMCP, and NavigationDestinations may navigate to the page; [Nav] controls which menu group(s)
// list it. Group is typed as object because C# attributes cannot accept System.Enum directly while
// accepting any application-owned enum value; PageSourceGenerator validates that the argument is
// an enum member annotated with [NavGroupIn]. AllowMultiple = true lets one page appear in more
// than one group (at most once per group, enforced by the generator).
#endregion

namespace TimeWarp.Architecture.Attributes;

/// <summary>
/// Places a navigable <c>[Page]</c> in a navigation menu group at the given group-local
/// <see cref="Order"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = true, Inherited = false)]
public sealed class NavAttribute : Attribute
{
  /// <summary>The application-owned navigation group enum member (annotated with <see cref="NavGroupInAttribute"/>).</summary>
  public object Group { get; }

  /// <summary>Position of this page within <see cref="Group"/>. Must be unique within that group.</summary>
  public int Order { get; set; }

  /// <summary>Declares membership in <paramref name="group"/>.</summary>
  public NavAttribute(object group)
  {
    Group = group;
  }
}
