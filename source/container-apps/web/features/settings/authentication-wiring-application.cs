#region Purpose
// What configuration wires for sign-in, read fresh from Authentication:Entra for the settings handlers and the setup checklist.
#endregion

#region Design
// The settings slice needs two facts that live in configuration, not in the site settings row:
// whether Microsoft 365 is wired (Authentication:Entra:ClientId set) and the home tenant from
// EntraAuthenticationOptions.HomeTenantId. From is the one place that reads them, so the handlers do not
// each repeat the projection. Nothing here is stored; a configuration change is seen on the next
// read.
// RefusedPasskeyHosts (task 629) is the third fact: the hosts this process refused a passkey
// ceremony on (PasskeyHostSightings, in memory). It is an init property, not positional, so a
// test or caller that has no sightings gets an empty list.
// AssistantHasChatTarget (task 635) is the fourth: whether the in-app assistant has a site-wide
// chat target (IAssistantChatTargetCheck). It is not about sign-in, but it is one more fact the
// checklist reads from outside the site-settings row, so it rides this record rather than adding a
// second parameter to every catalog condition. The name stays AuthenticationWiring: renaming it
// touches every checklist caller for no behavior change. The init default is true, so a caller
// that did not ask (a test, or a handler that builds the wiring synchronously) never shows the
// assistant row by accident. FromAsync is the one place that asks.
#endregion

namespace TimeWarp.Architecture.Features.Settings.Application;

[CrossSliceReference(
  typeof(EntraAuthenticationOptions),
  "Whether Microsoft 365 is wired and the home tenant come from the bound Authentication:Entra section.")]
public sealed record AuthenticationWiring(bool Microsoft365Wired, [ExternalId("Microsoft Entra mints the tenant id.")] Guid? HomeTenantId)
{
  public IReadOnlyList<string> RefusedPasskeyHosts { get; init; } = [];

  public string? TenantRegistration { get; init; }

  public bool AssistantHasChatTarget { get; init; } = true;

  public static AuthenticationWiring From(EntraAuthenticationOptions entraAuthenticationOptions, PasskeyHostSightings passkeyHostSightings)
  {
    ArgumentNullException.ThrowIfNull(entraAuthenticationOptions);
    ArgumentNullException.ThrowIfNull(passkeyHostSightings);
    return new AuthenticationWiring(entraAuthenticationOptions.IsWired, entraAuthenticationOptions.HomeTenantId)
    {
      TenantRegistration = Guid.TryParse(entraAuthenticationOptions.TenantId, out _) ? entraAuthenticationOptions.ClientId : null,
      RefusedPasskeyHosts = passkeyHostSightings.RefusedHosts
    };
  }

  public static async Task<AuthenticationWiring> FromAsync(
    EntraAuthenticationOptions entraAuthenticationOptions,
    PasskeyHostSightings passkeyHostSightings,
    IAssistantChatTargetCheck assistantChatTargetCheck,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(assistantChatTargetCheck);
    return From(entraAuthenticationOptions, passkeyHostSightings) with
    {
      AssistantHasChatTarget = await assistantChatTargetCheck.HasChatTargetAsync(cancellationToken).ConfigureAwait(false)
    };
  }
}
