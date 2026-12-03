#region Purpose
// Marks a contract class for FastEndpoint source generation — the generator emits the endpoint class, so none is hand-written.
#endregion

#region Design
// Lives in a small runtime-attributes assembly, separate from the analyzer/generators, so contract
// projects reference plain attributes without taking a Roslyn dependency. Ships as the public
// TimeWarp.Architecture.Attributes NuGet package — not a private dep of Generators.
// Generated endpoints always inherit BaseFastEndpoint. The EndpointType override was removed:
// it was a silent no-op, nothing called it, and the generic base shape was unspecified.
// Pair with exactly one of EndpointAuthorizeAttribute or EndpointAllowAnonymousAttribute.
// Without an auth marker the generator emits no auth config (fail-closed, not anonymous).
#endregion

namespace TimeWarp.Architecture.Attributes;

[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class ApiEndpointAttribute : Attribute;
