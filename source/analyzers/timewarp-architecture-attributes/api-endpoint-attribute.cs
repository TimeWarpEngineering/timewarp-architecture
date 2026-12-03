#region Purpose
// Marks a contract class for FastEndpoint source generation — the generator emits the endpoint class, so none is hand-written.
#endregion

#region Design
// Lives in a small runtime-attributes assembly, separate from the analyzer/generators, so contract
// projects reference plain attributes without taking a Roslyn dependency. Ships as the public
// TimeWarp.Architecture.Attributes NuGet package — not a private dep of Generators.
// Generated endpoints always inherit BaseFastEndpoint F-005: EndpointType override
// removed as a silent no-op / YAGNI — zero consumers, generic base shape unspecified).
// ApiEndpointAttribute: Opts a contract class into FastEndpoint source generation. The generator
// emits the HTTP endpoint; do not hand-write a matching BaseFastEndpoint shim. Pair with exactly
// one of or — without an auth marker the generator emits no auth config (fail-closed, not
// anonymous).
#endregion

namespace TimeWarp.Architecture.Attributes;

[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class ApiEndpointAttribute : Attribute;
