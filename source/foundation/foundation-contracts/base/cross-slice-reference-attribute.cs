#region Purpose
// Marks a type as deliberately referencing another product slice, bound to a real target type.
#endregion

#region Design
// TWA0009 flags product/platform/substrate code that reaches into a different product slice.
// This attribute is the reasoned opt-out for a single deliberate edge:
// TargetType (typeof) identifies the foreign type; the analyzer maps it to that type's slice
//   (namespace under SliceRoot) and suppresses only references into that slice.
// AllowMultiple = true so a type that needs several foreign slices lists one attribute each.
// Reason documents why the coupling is intentional; empty/whitespace is rejected at construction.
// Prefer sharing via Components or contracts when the dependency is not truly slice-local.
// TargetType: A type from the foreign product slice being deliberately referenced.
// CrossSliceReferenceAttribute: Creates a cross-slice opt-out for references into the slice that
// owns . A type from the foreign product slice being deliberately referenced. Why the coupling is
// intentional (non-empty).
#endregion

namespace TimeWarp.Foundation.Features;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class CrossSliceReferenceAttribute : Attribute
{
  public Type TargetType { get; }
  public string Reason { get; }

  public CrossSliceReferenceAttribute(Type targetType, string reason)
  {
    TargetType = Guard.Against.Null(targetType);
    Reason = Guard.Against.NullOrWhiteSpace(reason);
  }
}
