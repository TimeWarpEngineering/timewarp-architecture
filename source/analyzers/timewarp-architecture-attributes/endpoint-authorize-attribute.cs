#region Purpose
// Declares authorization requirements for a generated FastEndpoint (policy, schemes, and/or roles).
#endregion

#region Design
// Mirrors ASP.NET's AuthorizeAttribute property surface so contracts stay familiar, but is a
// generator-facing marker — not wired through ASP.NET's authorization filter pipeline.
// Fail-closed default: absence of THIS attribute no longer means
// AllowAnonymous — it means the generator emits nothing, and FastEndpoints requires
// authentication by default. AllowAnonymous is now emitted ONLY when [EndpointAllowAnonymous] is
// present (and this attribute is not) — see that attribute's Design region. Presence of this
// attribute without Policy/Roles still requires auth with no further restriction (FastEndpoints
// default) — unchanged. Policy maps to FE Policies(...); never emit RequireAuthorization (that
// API does not exist on EndpointDefinition). TWA0013 flags an [ApiEndpoint] contract carrying
// NEITHER this attribute nor [EndpointAllowAnonymous]; TWA0014 flags both present together, or this
// attribute's absence while [EndpointAllowAnonymous] contradicts an IAuthApiRequest-declaring
// nested Query/Command. TWA0024 (server compilation) flags a named Policy that this host does not
// register via AddPolicy / AddPermissionPolicies.
// AuthenticationSchemes: emit FE AuthSchemes(...). Required on hosted contracts whose
// named policy has no AddAuthenticationSchemes (PermissionIds via AddPermissionPolicies) — otherwise
// PolicyEvaluator authenticates only the host default scheme and non-default handlers never run.
// This is the sole server-auth marker. IAuthApiRequest is a member-less marker and does not
// secure the HTTP shim. Mutually exclusive with EndpointAllowAnonymousAttribute.
// Lives in TimeWarp.Architecture.Attributes so contract assemblies can annotate without a Roslyn dep.
#endregion

namespace TimeWarp.Architecture.Attributes;

[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class EndpointAuthorizeAttribute : Attribute
{
  public string? Policy { get; set; }

  public string? AuthenticationSchemes { get; set; }

  public string? Roles { get; set; }
}
