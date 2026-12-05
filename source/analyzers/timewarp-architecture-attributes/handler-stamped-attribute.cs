#region Purpose
// Marks an action parameter or command property whose id the handler sets, so an agent never supplies it.
#endregion

#region Design
// AgentIdReferenceAnalyzer (TWA0055) requires every typed id an agent-visible [CatalogAction] takes
// to have a [ReferenceableResource] list query, so the user can look it up with @. An id the
// handler fills from the signed-in principal (the caller's own principal id, for example) needs
// no lookup; this attribute says so on the constructor parameter or the command property.
// The reason is required: whitespace does not exempt, so the exemption is a stated decision.
// Matched BY SIMPLE NAME by the convention analyzers, which must not ProjectReference this assembly.
// Reason: Which value the handler stamps and from where.
#endregion

namespace TimeWarp.Architecture.Attributes;

[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
public sealed class HandlerStampedAttribute : Attribute
{
  public string Reason { get; }

  public HandlerStampedAttribute(string reason)
  {
    Reason = reason;
  }
}
