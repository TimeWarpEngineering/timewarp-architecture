#region Purpose
// Build the administrator's agent prompt from the running environment and trusted site settings.
#endregion

namespace TimeWarp.Architecture.Features.Settings.Application;

public static class MicrosoftSetupInstructions
{
  public static string Create(AuthenticationWiring authenticationWiring, string? site, string? origin,
    bool development, string? target)
  {
    ArgumentNullException.ThrowIfNull(authenticationWiring);
    string scenario = !authenticationWiring.Microsoft365Wired ? "First setup" : site != origin ? "Change of address" : "Repair";
    string address = site is null && development
      ? "Use the default localhost callbacks. If the app has its own HTTPS name, ask me for it and add --public-origin with that address to both commands."
      : site is null ? "Ask me for the public HTTPS origin and replace <public-origin> below." : $"Use {site}.";
    string introduction = $"{scenario} for Microsoft 365 sign-in. {address}";
    target = target?.Trim().ToLowerInvariant();
    if (!development && target is not ("aca" or "aca-neon"))
    {
      return introduction + "\n" + (string.IsNullOrEmpty(target)
        ? "Ask me which target was deployed. For aca or aca-neon, set Publish:Target and copy these instructions again."
        : "Automated deployment setup supports only aca and aca-neon. Ask the deployment administrator to configure the Entra registration, /signin-oidc callback and Authentication:Entra settings for this host.");
    }

    string tenant = authenticationWiring.HomeTenantId is { } home ? $" --tenant {home:D}" : "";
    string destination = development ? "" : $" --target {target}";
    string addressOption = development && site is null ? "" : $" --public-origin {site ?? "<public-origin>"}";
    if (!development && !authenticationWiring.Microsoft365Wired)
      introduction += "\nAsk me whether to accept only the home organization or any organization. Add --audience home or --audience any to both setup commands accordingly.";
    string setup = $"dev entra setup{destination}{addressOption}{tenant}";
    return $"""
      {introduction}
      Ask me to run az login for the home organization.
      Ask me whether I want directory sync. If yes, add --sync to both setup commands.
      Show me the read-only plan:
      {setup}{(development ? " --dry-run" : "")}

      Wait for my explicit yes before running:
      {setup}{(development ? "" : " --yes")}
      Only a tenant administrator may grant consent for directory sync. Show me the API permissions link and the alternative command. Never grant consent yourself.
      {(development ? "Restart the local app with dev run." : $"dev deploy{destination} --yes")}
      dev entra status{destination}
      Stop on any error and report differences. Never display credentials.
      """;
  }
}
