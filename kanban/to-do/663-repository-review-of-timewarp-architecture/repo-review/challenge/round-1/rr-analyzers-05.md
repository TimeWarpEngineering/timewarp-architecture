# RR-analyzers-05 by grok-4.7 (reviewer-grok)

I'll judge only RR-analyzers-05 against the review standard, the finding text, and the cited code.

The emitter’s `else if` is the claim. I’ll check whether the model, tests, and contracts actually drop `Roles` when `Policy` is set.

RR-analyzers-05 Revise

The silent drop is real, and the trigger is constructed. The remedy is wrong, and the Design citation does not say what the finding claims.

`BuildAuthConfiguration` emits `Policies(...)` when `AuthorizationPolicy` is non-empty and emits `Roles(...)` only in the `else if` (`fast-endpoint-emitter.cs:156-163`). `EndpointEmitModel.FromSymbol` stores both arguments (`endpoint-metadata.cs:255-257`). A contract with `Policy = "p"` and `Roles = "Admin"` therefore keeps the role on the model and writes only `Policies("p")`. No diagnostic reports that. Schemes are not in that `else if`: `Should_Emit_Both_AuthSchemes_And_Policies_When_Both_Set` expects both `AuthSchemes(...)` and `Policies(...)`.

The emitter Design lists three mappings and says the method emits nothing only when none of them is set (`fast-endpoint-emitter.cs:23-25`). The attribute Purpose is “policy, schemes, and/or roles” (`endpoint-authorize-attribute.cs:2`). Its Design says the property surface mirrors `AuthorizeAttribute` and that this marker is not wired through ASP.NET’s authorization filter (`endpoint-authorize-attribute.cs:6-7`). That sentence does not state combination semantics.

FastEndpoints 9.0.0 (the pin in `Directory.Packages.props`) applies both. `EndpointDefinition.Roles` fills `AllowedRoles`, and `EndpointSecurityPolicies.BuildAuthorizeAttributes` copies those roles onto each policy `AuthorizeAttribute`. ASP.NET then requires the named policy and the role. Dropping `Roles(...)` admits a caller who satisfies the policy and lacks the role. That is a wider endpoint than the attribute declares. A policy that already implies the same role does not restore the omitted clause.

No product `[EndpointAuthorize]` sets `Roles`. The both-set trigger is constructed. Roles-only is a live path: `Should_Emit_Roles_For_EndpointAuthorize_Roles` expects `Roles("Admin", "Manager")`, and `referenceable-resource-shape.cs:17-18` treats a Roles-only gate as server auth that the `@` list does not read (TWA0033).

Corrected claim: **Violation, constructed.** When `Policy` and `Roles` are both set, the generator emits only `Policies(...)` and reports nothing. Fix: emit `Roles(...)` as its own `if`, beside `Policies(...)`. Leave the `Roles` property, the model field, and the Roles-only emit. Recurrence: a generator test with both arguments that expects `Policies("p")` and `Roles("Admin")`.

Status: complete
