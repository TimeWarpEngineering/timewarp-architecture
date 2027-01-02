#region Purpose
// Mark an [ApiEndpoint] contract for tenant authorization on a tenancy-enabled host.
#endregion

namespace TimeWarp.Architecture.Attributes;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class EndpointTenantAttribute : Attribute;
