#region Purpose
// Marks a Guid id that another system mints, so it stays a Guid instead of a [TypedId] type.
#endregion

#region Design
// GuidIdAnalyzer (TWA0056) requires a Guid property, field or parameter named Id or …Id (or a Guid
// collection named …Ids) to be a [TypedId] type. An id this app does not mint (the Entra tenant
// id, a request correlation id, a model tool call id) has no aggregate of ours behind it, so a
// typed id would only rename the Guid. This attribute says so on the member.
// The reason is required: whitespace is reported, so the exemption is a stated decision.
// Matched BY SIMPLE NAME by the convention analyzers, which must not ProjectReference this assembly.
// Reason: Which system mints the id.
#endregion

namespace TimeWarp.Architecture.Attributes;

[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = false)]
public sealed class ExternalIdAttribute : Attribute
{
  public string Reason { get; }

  public ExternalIdAttribute(string reason)
  {
    Reason = reason;
  }
}
