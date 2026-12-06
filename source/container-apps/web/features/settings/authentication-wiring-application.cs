#region Purpose
// What configuration wires for sign-in, read fresh from Authentication:Entra for the settings handlers and the setup checklist.
#endregion

#region Design
// The settings slice needs two facts that live in configuration, not in the site settings row:
// whether Microsoft 365 is wired (Authentication:Entra:ClientId set) and the home tenant (a GUID
// Authentication:Entra:TenantId). From is the one place that reads them, so the handlers do not
// each repeat the projection. Nothing here is stored; a configuration change is seen on the next
// read.
#endregion

namespace TimeWarp.Architecture.Features.Settings.Application;

[CrossSliceReference(
  typeof(EntraAuthenticationOptions),
  "Whether Microsoft 365 is wired and the home tenant come from the bound Authentication:Entra section.")]
public sealed record AuthenticationWiring(bool Microsoft365Wired, [ExternalId("Microsoft Entra mints the tenant id.")] Guid? HomeTenantId)
{
  public static AuthenticationWiring From(EntraAuthenticationOptions entraAuthenticationOptions)
  {
    ArgumentNullException.ThrowIfNull(entraAuthenticationOptions);
    return new AuthenticationWiring(entraAuthenticationOptions.IsWired, entraAuthenticationOptions.HomeTenantId);
  }
}
