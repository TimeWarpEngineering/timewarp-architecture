#region Purpose
// Typed identity for the self-association Tenant aggregate.
#endregion

#region Design
// The domain generator binds this name from the model file's namespace. The typed-id generator
// supplies the BCL surface. The attribute is unqualified so a template source-name rewrite
// cannot retarget it. The name is SelfTenantId so its EF converter does not collide with the
// teaching TenantId. This id exists only in the ownership teaching library.
#endregion

namespace TimeWarp.Architecture.DomainModel.SelfTenants;

[TypedId]
public readonly partial record struct SelfTenantId;
