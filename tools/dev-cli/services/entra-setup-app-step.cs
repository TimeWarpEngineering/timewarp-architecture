#region Purpose
// `dev entra setup` step: find-or-create the app registration, merge redirect URIs, ensure the service principal.
#endregion

#region Design
// Idempotent by display name: prefer domain-suffixed default, reuse bare legacy name if present.
// Mutations (app create/update, sp) still skip on dry-run.
#endregion

namespace DevCli.Services;

internal static class EntraSetupAppStep
{
  internal static async Task<bool> ReviewAudienceAsync(EntraCli entraCli, ITerminal terminal, string appId, bool created = false)
  {
    string? audience = await EntraAppLookup.ReportAudienceAsync(terminal, appId, created, entraCli.IsDryRun, async () =>
    {
      CommandOutput readCommandOutput = await entraCli.CaptureAzReadOnlyAsync(["ad", "app", "show", "--id", appId,
        "--query", "signInAudience", "-o", "tsv"]).ConfigureAwait(false);
      return readCommandOutput.Success ? readCommandOutput.Stdout.Trim() : null;
    }).ConfigureAwait(false);
    if (audience is null)
    {
      terminal.WriteErrorLine("Cannot verify supported account types. Check the registration in Microsoft Entra.");
      Environment.ExitCode = 1;
      return false;
    }

    if (audience != "AzureADMyOrg") return true;

    terminal.WriteLine($"Change {appId} from AzureADMyOrg to {EntraAppLookup.WorkAudience} to allow work accounts from other organizations. The app still checks its accepted list.");
    if (terminal.IsInputRedirected || entraCli.IsDryRun) return true;
    terminal.WriteLine("Type yes to apply this change, or press Enter to keep this organization only.");
    if (!EntraAppLookup.Approved(terminal.ReadLine())) return true;

    CommandOutput updateCommandOutput = await entraCli.CaptureAzAsync(["ad", "app", "update", "--id", appId,
      "--sign-in-audience", EntraAppLookup.WorkAudience]).ConfigureAwait(false);
    if (!updateCommandOutput.Success)
    {
      entraCli.WriteFailure(updateCommandOutput, "Could not change supported account types. Keep home-only sign-in until verified.");
      Environment.ExitCode = 1;
      return false;
    }

    terminal.WriteLine(EntraAppLookup.MultiTenantAcceptanceNote());
    return true;
  }

  internal static async Task<bool> RequestDirectorySyncAsync(EntraSetupContext entraSetupContext)
  {
    entraSetupContext.Terminal.WriteLine("Request Microsoft Graph User.Read.All (Application) if missing. An administrator must grant consent separately.");
    EntraCli entraCli = entraSetupContext.EntraCli;
    if (entraCli.IsDryRun) return true;
    string id = entraSetupContext.AppId;
    CommandOutput existingCommandOutput = await entraCli.CaptureAzAsync(["ad", "app", "show", "--id", id,
      "--query", $"requiredResourceAccess[?resourceAppId=='{DeployedEntra.Graph}'].resourceAccess[] | [?id=='{DeployedEntra.ReadUsers}' && type=='Role'].id", "-o", "tsv"]).ConfigureAwait(false);
    if (existingCommandOutput.Success)
    {
      if (!string.IsNullOrWhiteSpace(existingCommandOutput.Stdout)) return true;
      CommandOutput addCommandOutput = await entraCli.CaptureAzAsync(["ad", "app", "permission", "add", "--id", id,
        "--api", DeployedEntra.Graph, "--api-permissions", DeployedEntra.ReadUsers + "=Role"]).ConfigureAwait(false);
      if (addCommandOutput.Success) return true;
    }

    entraSetupContext.Terminal.WriteErrorLine("Could not check or request User.Read.All. Check registration permissions.");
    Environment.ExitCode = 1;
    return false;
  }

  internal static async Task<bool> OfferOrganizationLookupAsync(EntraSetupContext entraSetupContext)
  {
    const string graph = "00000003-0000-0000-c000-000000000000";
    const string permission = "CrossTenantInformation.ReadBasic.All";
    ITerminal terminal = entraSetupContext.Terminal;
    terminal.WriteLine($"Optional Microsoft Graph application permission {permission} looks up organization names and domains by ID. Without it, enter the domain.");
    if (entraSetupContext.EntraCli.IsDryRun || terminal.IsInputRedirected) return true;
    terminal.WriteLine($"Type yes to request this permission for {entraSetupContext.AppId}. A home administrator must grant consent separately.");
    if (!EntraAppLookup.Approved(terminal.ReadLine())) return true;

    CommandOutput roleCommandOutput = await entraSetupContext.EntraCli.CaptureAzAsync(["ad", "sp", "show", "--id", graph,
      "--query", $"appRoles[?value=='{permission}'].id | [0]", "-o", "tsv"]).ConfigureAwait(false);
    if (!roleCommandOutput.Success || !Guid.TryParse(roleCommandOutput.Stdout.Trim(), out Guid id))
    {
      terminal.WriteErrorLine($"Cannot resolve the Microsoft Graph role {permission}.");
      Environment.ExitCode = 1;
      return false;
    }

    CommandOutput addCommandOutput = await entraSetupContext.EntraCli.CaptureAzAsync(["ad", "app", "permission", "add", "--id", entraSetupContext.AppId,
      "--api", graph, "--api-permissions", $"{id:D}=Role"]).ConfigureAwait(false);
    if (addCommandOutput.Success) return true;
    entraSetupContext.EntraCli.WriteFailure(addCommandOutput, "Could not request the organization lookup permission.");
    Environment.ExitCode = 1;
    return false;
  }

  internal static async Task<bool> FindOrCreateAppAsync(EntraSetupContext entraSetupContext)
  {
    IReadOnlyList<string> lookupNames = EntraAppLookup.AppLookupNames(entraSetupContext.EntraSetupOptions.Name, entraSetupContext.TenantDomain);
    string listDisplayName = string.IsNullOrWhiteSpace(entraSetupContext.EntraSetupOptions.Name)
      ? EntraSetup.DefaultDisplayName
      : entraSetupContext.EntraSetupOptions.Name.Trim();
    string preferredName = lookupNames[0];
    string? legacyName = lookupNames.Count > 1 ? lookupNames[1] : null;

    string[] listArguments =
    [
      "ad",
      "app",
      "list",
      "--display-name",
      listDisplayName,
      "--query",
      "[].{appId:appId,displayName:displayName}",
      "-o",
      "json"
    ];
    CommandOutput listCommandOutput = await entraSetupContext.EntraCli.CaptureAzReadOnlyAsync(listArguments).ConfigureAwait(false);
    List<string> createArguments =
    [
      "ad",
      "app",
      "create",
      "--display-name",
      entraSetupContext.DisplayName,
      "--sign-in-audience",
      EntraAppLookup.WorkAudience,
      "--web-redirect-uris",
      .. entraSetupContext.DesiredRedirectUris,
      "--query",
      "appId",
      "-o",
      "tsv"
    ];
    if (!listCommandOutput.Success)
    {
      entraSetupContext.EntraCli.WriteFailure(listCommandOutput, "Failed to list Entra app registrations.");
      Environment.ExitCode = 1;
      return false;
    }

    if (!EntraAzJson.TryFindExactAppIds(listCommandOutput.Stdout, preferredName, out IReadOnlyList<string> preferredIds))
    {
      entraSetupContext.Terminal.WriteErrorLine("Could not parse `az ad app list` JSON.".Red());
      Environment.ExitCode = 1;
      return false;
    }

    IReadOnlyList<string> legacyIds = [];
    if (legacyName is not null)
    {
      if (!EntraAzJson.TryFindExactAppIds(listCommandOutput.Stdout, legacyName, out legacyIds))
      {
        entraSetupContext.Terminal.WriteErrorLine("Could not parse `az ad app list` JSON.".Red());
        Environment.ExitCode = 1;
        return false;
      }
    }

    EntraAppLookup.ResolveExistingApp(preferredIds, legacyIds, out string? existingAppId, out bool ambiguous);
    if (ambiguous)
    {
      entraSetupContext.Terminal.WriteErrorLine(
        $"Multiple app registrations named '{preferredName}'. Rename extras or pass --name.".Red());
      Environment.ExitCode = 1;
      return false;
    }

    if (existingAppId is not null)
    {
      entraSetupContext.AppId = existingAppId;
      string reusedName = preferredIds.Count == 1
        ? preferredName
        : legacyName ?? preferredName;
      entraSetupContext.Terminal.WriteLine($"Reusing app registration {entraSetupContext.AppId} ({reusedName}).");
      entraSetupContext.DisplayName = reusedName;
      return true;
    }

    if (entraSetupContext.EntraCli.IsDryRun)
    {
      entraSetupContext.AppId = EntraAppLookup.PendingAppId;
      entraSetupContext.Terminal.WriteLine("dry-run: would create the app registration.");
      await entraSetupContext.EntraCli.CaptureAzAsync(createArguments).ConfigureAwait(false);
      return true;
    }

    CommandOutput createCommandOutput = await entraSetupContext.EntraCli.CaptureAzAsync(createArguments).ConfigureAwait(false);
    if (!createCommandOutput.Success)
    {
      entraSetupContext.EntraCli.WriteFailure(createCommandOutput, "Failed to create the Entra app registration.");
      Environment.ExitCode = 1;
      return false;
    }

    entraSetupContext.AppId = createCommandOutput.Stdout.Trim();
    if (entraSetupContext.AppId.Length == 0)
    {
      entraSetupContext.Terminal.WriteErrorLine("az ad app create succeeded but returned no appId.".Red());
      Environment.ExitCode = 1;
      return false;
    }

    entraSetupContext.CreatedApp = true;
    entraSetupContext.Terminal.WriteLine($"Created app registration {entraSetupContext.AppId} ({entraSetupContext.DisplayName}).");
    return true;
  }

  internal static async Task<bool> MergeRedirectUrisAsync(EntraSetupContext entraSetupContext)
  {
    if (entraSetupContext.CreatedApp)
    {
      return true;
    }

    string[] showArguments =
    [
      "ad",
      "app",
      "show",
      "--id",
      entraSetupContext.AppId,
      "--query",
      "web.redirectUris",
      "-o",
      "json"
    ];
    CommandOutput showCommandOutput = await entraSetupContext.EntraCli.CaptureAzAsync(showArguments).ConfigureAwait(false);
    IReadOnlyList<string> urisToWrite = entraSetupContext.DesiredRedirectUris;
    if (!entraSetupContext.EntraCli.IsDryRun)
    {
      if (!showCommandOutput.Success)
      {
        entraSetupContext.EntraCli.WriteFailure(showCommandOutput, "Failed to read the app registration redirect URIs.");
        Environment.ExitCode = 1;
        return false;
      }

      if (!EntraAzJson.TryReadStringArray(showCommandOutput.Stdout, out IReadOnlyList<string> existing))
      {
        entraSetupContext.Terminal.WriteErrorLine("Could not parse web.redirectUris from `az ad app show`.".Red());
        Environment.ExitCode = 1;
        return false;
      }

      IReadOnlyList<string> union = EntraRedirectUris.UnionRedirectUris(existing, entraSetupContext.DesiredRedirectUris);
      if (EntraRedirectUris.RedirectUrisEqual(existing, union))
      {
        return true;
      }

      urisToWrite = union;
      entraSetupContext.MergedRedirectUris = true;
      entraSetupContext.DesiredRedirectUris = union;
    }
    else
    {
      entraSetupContext.Terminal.WriteLine("dry-run: merge redirect URIs with `az ad app update --web-redirect-uris` when the union grows.");
    }

    List<string> updateArguments =
    [
      "ad",
      "app",
      "update",
      "--id",
      entraSetupContext.AppId,
      "--web-redirect-uris",
      .. urisToWrite
    ];
    CommandOutput updateCommandOutput = await entraSetupContext.EntraCli.CaptureAzAsync(updateArguments).ConfigureAwait(false);
    if (!updateCommandOutput.Success)
    {
      entraSetupContext.EntraCli.WriteFailure(updateCommandOutput, "Failed to update redirect URIs (union, not overwrite).");
      Environment.ExitCode = 1;
      return false;
    }

    if (!entraSetupContext.EntraCli.IsDryRun)
    {
      entraSetupContext.Terminal.WriteLine("Merged redirect URIs onto the existing app registration.");
    }

    return true;
  }

  internal static async Task<bool> EnsureServicePrincipalAsync(EntraSetupContext entraSetupContext)
  {
    string[] showArguments = ["ad", "sp", "show", "--id", entraSetupContext.AppId, "--query", "id", "-o", "tsv"];
    CommandOutput showCommandOutput = await entraSetupContext.EntraCli.CaptureAzAsync(showArguments).ConfigureAwait(false);
    string[] createArguments = ["ad", "sp", "create", "--id", entraSetupContext.AppId];
    if (entraSetupContext.EntraCli.IsDryRun)
    {
      entraSetupContext.Terminal.WriteLine("dry-run: create the service principal when `az ad sp show` does not find one.");
      await entraSetupContext.EntraCli.CaptureAzAsync(createArguments).ConfigureAwait(false);
      return true;
    }

    if (showCommandOutput.Success && showCommandOutput.Stdout.Trim().Length > 0)
    {
      return true;
    }

    CommandOutput createCommandOutput = await entraSetupContext.EntraCli.CaptureAzAsync(createArguments).ConfigureAwait(false);
    if (!createCommandOutput.Success)
    {
      entraSetupContext.EntraCli.WriteFailure(createCommandOutput, "Failed to create the service principal.");
      Environment.ExitCode = 1;
      return false;
    }

    entraSetupContext.CreatedServicePrincipal = true;
    entraSetupContext.Terminal.WriteLine("Created service principal.");
    return true;
  }
}
