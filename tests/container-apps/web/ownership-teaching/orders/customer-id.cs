#region Purpose
// Typed identity for the teaching Customer aggregate.
#endregion

#region Design
// The domain generator binds this name from the model file's namespace. The typed-id generator
// supplies the BCL surface. The attribute is unqualified so a template source-name rewrite
// cannot retarget it. This id exists only in the ownership teaching library.
#endregion

namespace TimeWarp.Architecture.DomainModel.Orders;

[TypedId]
public readonly partial record struct CustomerId;
