#region Purpose
// Typed ids for the entities these tests instantiate.
#endregion

#region Design
// Entity<TId> wants a [TypedId] value type, so the fixtures carry WidgetId and GadgetId rather
// than a raw Guid. They are separate types on purpose: Same_id_different_type_is_not_equal builds
// one of each from the same Guid value.
#endregion

namespace TimeWarp.Architecture.Foundation.Domain.Tests;

[TypedId]
internal readonly partial record struct WidgetId;

[TypedId]
internal readonly partial record struct GadgetId;
