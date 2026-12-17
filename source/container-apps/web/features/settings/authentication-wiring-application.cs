#region Purpose
// What configuration wires for sign-in, read fresh from Authentication:Entra for the settings handlers and the setup checklist.
#endregion

#region Design
// The settings slice needs two facts that live in configuration, not in the site settings row:
// whether Microsoft 365 is wired (Authentication:Entra:ClientId set) and the home tenant (a GUID
// Authentication:Entra:TenantId). From is the one place that reads them, so the handlers do not
// each repeat the projection. Nothing here is stored; a configuration change is seen on the next
// read.
// RefusedPasskeyHosts (task 629) is the third fact: the hosts this process refused a passkey
// ceremony on (PasskeyHostSightings, in memory). It is an init property, not positional, so a
// test or caller that has no sightings gets an empty list.
#endregion

namespace TimeWarp.Architecture.Features.Settings.Application;

[CrossSliceReference(
  typeof(EntraAuthenticationOptions),
  "Whether Microsoft 365 is wired and the home tenant come from the bound Authentication:Entra section.")]
public sealed record AuthenticationWiring(bool Microsoft365Wired, [ExternalId("Microsoft Entra mints the tenant id.")] Guid? HomeTenantId)
{
  public IReadOnlyList<string> RefusedPasskeyHosts { get; init; } = [];

  public static AuthenticationWiring From(EntraAuthenticationOptions entraAuthenticationOptions, PasskeyHostSightings passkeyHostSightings)
  {
    ArgumentNullException.ThrowIfNull(entraAuthenticationOptions);
    ArgumentNullException.ThrowIfNull(passkeyHostSightings);
    return new AuthenticationWiring(entraAuthenticationOptions.IsWired, entraAuthenticationOptions.HomeTenantId)
    {
      RefusedPasskeyHosts = passkeyHostSightings.RefusedHosts
    };
  }
}
