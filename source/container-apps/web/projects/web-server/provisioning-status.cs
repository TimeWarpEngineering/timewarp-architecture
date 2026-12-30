#region Purpose
// Project only public registration data and the next permitted step into the browser contract.
#endregion

namespace TimeWarp.Architecture.Web.Server;

internal static class ProvisioningStatus
{
  internal static IResult Render(IConfiguration configuration, SiteSettings? siteSettings, string? status,
    string token, string step, EntraProvisioning.Plan? plan = null)
  {
    static string Identifier(string? value) => Guid.TryParse(value, out Guid parsed) ? parsed.ToString() : "Unknown";
    string Source(string key) => ((IConfigurationRoot)configuration).Providers.Reverse()
      .FirstOrDefault(configurationProvider => configurationProvider.TryGet("Authentication:Entra:" + key, out _)) switch
      {
        Microsoft.Extensions.Configuration.EnvironmentVariables.EnvironmentVariablesConfigurationProvider => "Environment variables",
        Microsoft.Extensions.Configuration.CommandLine.CommandLineConfigurationProvider => "Command line",
        Microsoft.Extensions.Configuration.Memory.MemoryConfigurationProvider when status == "Active" => "Managed provisioning",
        Microsoft.Extensions.Configuration.Json.JsonConfigurationProvider jsonConfigurationProvider =>
          Path.GetFileName(jsonConfigurationProvider.Source.Path) ?? "Unknown",
        null => "Default",
        _ => "Application configuration"
      };
    EntraAuthenticationOptions entraAuthenticationOptions = configuration.GetSection(EntraAuthenticationOptions.SectionKey).Get<EntraAuthenticationOptions>() ?? new();
    string authority = entraAuthenticationOptions.TenantId is "common" or "organizations" or "consumers" ? entraAuthenticationOptions.TenantId : Identifier(entraAuthenticationOptions.TenantId);
    string home = status is null ? entraAuthenticationOptions.HomeTenantId?.ToString() ?? "Unknown" : Identifier(configuration["EntraProvisioning:Home"]);
    Guid? signInHome = entraAuthenticationOptions.IsWired ? entraAuthenticationOptions.HomeTenantId : null;
    bool restricted = siteSettings?.EntraTenantAcceptanceMode == EntraTenantAcceptanceMode.Restricted;
    string tenants = siteSettings is null ? "Unavailable" : !restricted ? "Any tenant" :
      string.Join(", ", siteSettings.EntraAcceptedTenants.Select(entraAcceptedTenant => entraAcceptedTenant.TenantId.ToString())
        .Prepend(signInHome?.ToString()).OfType<string>().Distinct().DefaultIfEmpty("None"));
    EntraAcceptedTenant? homeEntraAcceptedTenant = Guid.TryParse(home, out Guid homeId)
      ? EntraOrganization.Describe(homeId, siteSettings, entraAuthenticationOptions) : null;
    bool workAccounts = entraAuthenticationOptions.UseOrganizations(siteSettings) || authority is "organizations" or "common";
    string message = step switch
    {
      "authorization-failed" => "Authorization did not complete. Check the provisioning client credential and callbacks with the deployment owner, then start discovery again.",
      "denied" => "Tenant consent missing or declined. Ask the home tenant administrator to review delegated permissions in Enterprise applications, then start discovery again.",
      "forbidden" => "Administrator approval required. Ask the home administrator to verify your role and access to this application before retrying.",
      "failed" => "Readback or verification failed. A change may already have succeeded. Check the callback, deployment overrides and protected journal. Rediscover without deleting state.",
      "expired" => "Session or plan changed. Check saved tenants and rediscover before approving again.",
      "cancelled" => "Authorization cancelled. Existing directory changes remain.",
      "plan" => "Read authorization returned. Preview the registration before approving any writes.",
      "apply" => "Write authorization returned. Apply only the approved changes below.",
      _ => ""
    };
    string? instruction = status switch
    {
      null => "Provisioning client missing or disabled. Ask the deployment owner to configure a separate EntraProvisioning client, protected storage and both callbacks, or use dev entra setup.",
      "Restart required" => "Restart Web.Server, then rediscover and test new sign-ins.",
      "Configuration drift" or "Deployment settings changed" or "Verify target callback" or "Verify existing home, origin, client and credential" or "Restore the protected journal and key" =>
        "Resolve the configuration conflict with the deployment owner and restart before retrying.",
      _ when !restricted => "Save Restricted mode and the intended tenants in Authentication first.",
      _ => null
    };
    GuideAction guideAction = instruction is not null ? GuideAction.None : step switch
    {
      "plan" => GuideAction.Plan,
      "apply" when plan?.CanApply == true => GuideAction.Apply,
      _ when plan?.CanApply == true => GuideAction.Confirm,
      _ => GuideAction.Discover
    };
    return Results.Json(new MicrosoftAdministration.GuideData(token, status,
      entraAuthenticationOptions.IsWired ? Identifier(entraAuthenticationOptions.ClientId) : "Not wired", Source("ClientId"),
      entraAuthenticationOptions.IsWired ? authority : "Inactive", Source("TenantId"), home,
      siteSettings?.EntraTenantAcceptanceMode.ToString(), tenants, message, instruction, guideAction,
      status == "Issuing password" && plan?.CanApply != true,
      plan is null ? null : new(plan.Action, plan.Client, plan.Audience, plan.Callback, plan.Operation,
        plan.CreatePrincipal, plan.AddPassword, plan.Revision, plan.CanApply),
      homeEntraAcceptedTenant, restricted ? siteSettings?.EntraAcceptedTenants.Where(entraAcceptedTenant => entraAcceptedTenant.TenantId != signInHome).ToArray() : null,
      workAccounts, signInHome is { } tenantId ? EntraOrganization.Describe(tenantId, siteSettings, entraAuthenticationOptions) : null));
  }
}
