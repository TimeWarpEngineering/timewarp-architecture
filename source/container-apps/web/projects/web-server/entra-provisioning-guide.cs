#region Purpose
// Render the administrator's provisioning protocol as same-origin forms across OIDC navigations.
#endregion

namespace TimeWarp.Architecture.Web.Server;

internal static class EntraProvisioningGuide
{
  internal const string Url = "/admin/entra-provisioning?guide=";

  internal static IResult Render(IConfiguration configuration, SiteSettings? siteSettings, string? status,
    string token, string step, EntraProvisioning.Plan? plan = null)
  {
    static string Encode(string? value) => WebUtility.HtmlEncode(value ?? "Unknown");
    static string Identifier(string? value) => Guid.TryParse(value, out Guid parsed) ? parsed.ToString() : "Unknown";
    string Source(string key) => ((IConfigurationRoot)configuration).Providers.Reverse()
      .FirstOrDefault(configurationProvider => configurationProvider.TryGet("Authentication:Entra:" + key, out _)) switch
      {
        Microsoft.Extensions.Configuration.EnvironmentVariables.EnvironmentVariablesConfigurationProvider => "Environment variables",
        Microsoft.Extensions.Configuration.CommandLine.CommandLineConfigurationProvider => "Command line",
        Microsoft.Extensions.Configuration.Memory.MemoryConfigurationProvider when status == "Active" => "Managed provisioning",
        Microsoft.Extensions.Configuration.Json.JsonConfigurationProvider jsonConfigurationProvider =>
          Encode(Path.GetFileName(jsonConfigurationProvider.Source.Path)),
        null => "Default",
        _ => "Application configuration"
      };
    EntraAuthenticationOptions entraAuthenticationOptions = configuration.GetSection(EntraAuthenticationOptions.SectionKey).Get<EntraAuthenticationOptions>() ?? new();
    string authority = entraAuthenticationOptions.TenantId is "common" or "organizations" or "consumers" ? entraAuthenticationOptions.TenantId : Identifier(entraAuthenticationOptions.TenantId);
    string home = status is null ? entraAuthenticationOptions.HomeTenantId?.ToString() ?? "Unknown" : Identifier(configuration["EntraProvisioning:Home"]);
    bool restricted = siteSettings?.EntraTenantAcceptanceMode == EntraTenantAcceptanceMode.Restricted;
    string tenants = siteSettings is null ? "Unavailable" : !restricted ? "Any tenant" :
      string.Join(", ", siteSettings.EntraAcceptedTenants.Select(entraAcceptedTenant => entraAcceptedTenant.TenantId.ToString())
        .Prepend(entraAuthenticationOptions.HomeTenantId?.ToString()).OfType<string>().Distinct().DefaultIfEmpty("None"));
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
    string controls = status switch
    {
      null => "Provisioning client missing or disabled. Ask the deployment owner to configure a separate EntraProvisioning client, protected storage and both callbacks, or use dev entra setup.",
      "Restart required" => "Restart Web.Server, then rediscover and test new sign-ins.",
      "Configuration drift" or "Deployment settings changed" or "Verify target callback" or "Verify existing home, origin, client and credential" or "Restore the protected journal and key" =>
        "Resolve the configuration conflict with the deployment owner and restart before retrying.",
      _ when !restricted => "Save Restricted mode and the intended tenants in Authentication first.",
      _ when step == "plan" => """<button name="action" value="plan">Preview changes</button>""",
      _ when step == "apply" && plan?.CanApply == true => """<button name="action" value="apply">Apply approved changes</button>""",
      _ when plan?.CanApply == true =>
        $"""<input type="hidden" name="revision" value="{Encode(plan.Revision)}"><button name="action" value="confirm">Approve changes and authorize write</button>""",
      _ => """<button name="action" value="discover">Discover registration</button>"""
    };
    string preview = plan is null ? "" : $"""
      <h2>{Encode(plan.Action)}</h2>
      <p>Registration {Encode(plan.Client ?? "New")} · Audience observed by Graph: {Encode(plan.Audience)}</p>
      <p>Callback {Encode(plan.Callback)} · Operation {Encode(plan.Operation)}</p>
      """;
    if (plan?.CanApply == true)
    {
      preview += $"""
        <p>Target audience AzureADMultipleOrgs. {(plan.Action == "Create" ? "Register the callback above." : "Keep the client ID, redirects and credentials.")}
        Create service principal: {plan.CreatePrincipal}. Add a 90-day credential: {plan.AddPassword}.</p>
        <p>After verification and restart, managed configuration overrides deployment settings with organizations and home {home}.
        Restricted keeps the saved list above and includes this home. Site settings stay unchanged.</p>
        """;
    }

    if (status == "Issuing password" && plan?.CanApply != true)
      preview += "<p>Have the directory administrator remove the orphan credential named for this operation. Set EntraProvisioning:ReconciledOperation to the operation ID, restart and rediscover. Never delete the journal.</p>";
    const string style = """
      <style>body{font:1rem/1.5 system-ui;margin:3rem auto;max-width:46rem;padding:0 1rem;overflow-wrap:anywhere;color:#182d44}
      section{background:#eff6fc;padding:1rem;border-radius:.5rem}button{font:inherit;padding:.5rem 1rem;margin:.25rem;background:#164b84;color:white;border:0;border-radius:.25rem;cursor:pointer}</style>
      """;
    return Results.Content($"""
      <!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
      <title>Microsoft 365 sign-in</title>
      {style}
      <main><a href="/Admin/Setup">Setup</a> / <a href="/Admin/Authentication#setup-tenant-mode">Authentication and tenants</a>
      <h1>Microsoft 365 sign-in</h1>
      <p>Keep a local administrator passkey available. Entra can reject a partner with AADSTS50020 before the local list is checked if the registration or authority allows only the home tenant.</p>
      <section><strong>{Encode(status ?? "Deployment configuration")}</strong>
      <p>Active client: {(entraAuthenticationOptions.IsWired ? Identifier(entraAuthenticationOptions.ClientId) : "Not wired")} ({Source("ClientId")})<br>
      Authority: {(entraAuthenticationOptions.IsWired ? authority : "Inactive")} ({Source("TenantId")})<br>
      Registration home: {home} · Audience: {Encode(plan?.Audience ?? "Unknown until discovery")}<br>
      Saved acceptance ({siteSettings?.EntraTenantAcceptanceMode}): {tenants}</p></section>
      <p role="status">{message}</p>{preview}
      <form method="post" action="{Url}start"><input type="hidden" name="__RequestVerificationToken" value="{Encode(token)}">
      {controls}
      {(status is null ? "" : """<button name="action" value="cancel">Cancel</button>""")}</form>
      <h2>Registration and sign-in</h2>
      <p>Authentication:Entra:ClientId enables setup. A GUID in Authentication:Entra:TenantId identifies the home organization.
      For organizations or common, use Authentication:Entra:RegistrationHomeTenantId. Specific organizations always include the home organization.
      Without one, only listed organizations can sign in. Personal accounts need a compatible registration and common or consumers.</p>
      <p>Optional Microsoft Graph permission CrossTenantInformation.ReadBasic.All lets the app look up organization names and domains by ID.
      Without it, enter a domain to find its ID.</p>
      <h2>Directory approval</h2>
      <p>Use a home administrator account for discovery (Application.Read.All) and approved writes (Application.ReadWrite.All). Normal sign-in needs neither grant.
      Ask the partner administrator to review the target app in their <a href="https://entra.microsoft.com/" rel="noreferrer">Entra admin center</a> under Enterprise applications and approve sign-in if required. Then retry in a new session.</p>
      </main></html>
      """, "text/html");
  }
}
