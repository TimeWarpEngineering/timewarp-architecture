#region Purpose
// Typed ids for the aggregate roots the AggregateDbContext tests persist.
#endregion

#region Design
// Entity<TId> wants a [TypedId] value type, so each root carries its own id rather than a raw
// Guid. Each model maps its id to a Guid column with an explicit conversion, since the test
// contexts do not apply the ModelConfigurationBuilder conventions the web host uses.
#endregion

namespace AggregateDbContext_;

[TypedId]
internal readonly partial record struct TestRootId;

[TypedId]
internal readonly partial record struct PlainRootId;

[TypedId]
internal readonly partial record struct ConfigOnlyRootId;

[TypedId]
internal readonly partial record struct RootWithoutVersionId;
