#region Purpose
// `dev entra setup` step: pick and validate the target tenant.
#endregion

#region Design
// Non-interactive. Enumerates visible tenants (account list + tenant list + signed-in), resolves
// Graph names read-only under --dry-run, and requires --tenant when more than one is visible.
// A provided --tenant that matches more than one candidate (e.g. two Default Directory orgs)
// prints "matched more than one tenant", not the omitted-flag required message.
#endregion

namespace DevCli.Services;

internal static class EntraSetupTenantStep
{
  internal static async Task<bool> SelectAndValidateTenantAsync(EntraSetupContext entraSetupContext)
  {
    (bool accountOk, string signedInTenantId, string signedInUser) =
      await EntraTenantDiscovery.TryReadSignedInAccountAsync(entraSetupContext.EntraCli, entraSetupContext.Terminal).ConfigureAwait(false);
    if (!accountOk)
    {
      Environment.ExitCode = 1;
      return false;
    }

    entraSetupContext.SignedInTenantId = signedInTenantId;
    entraSetupContext.SignedInUser = signedInUser;

    EntraTenantDiscovery entraTenantDiscovery = new(entraSetupContext.Terminal, entraSetupContext.EntraCli, entraSetupContext.SignedInTenantId, verboseWarnings: true);
    IReadOnlyList<EntraTenant> tenants = await entraTenantDiscovery.EnumerateAsync().ConfigureAwait(false);
    TenantSelection tenantSelection = EntraTenants.SelectTenant(tenants, entraSetupContext.EntraSetupOptions.Tenant);
    switch (tenantSelection.TenantSelectionStatus)
    {
      case TenantSelectionStatus.NoneVisible:
        entraSetupContext.Terminal.WriteErrorLine($"No tenants visible. {EntraCli.AzLoginHint}".Red());
        Environment.ExitCode = 1;
        return false;

      case TenantSelectionStatus.Ambiguous:
        if (string.IsNullOrWhiteSpace(entraSetupContext.EntraSetupOptions.Tenant))
        {
          entraSetupContext.Terminal.WriteErrorLine(
            "--tenant is required when more than one tenant is visible (dev CLI is non-interactive).".Red());
        }
        else
        {
          entraSetupContext.Terminal.WriteErrorLine(
            $"--tenant '{entraSetupContext.EntraSetupOptions.Tenant.Trim()}' matched more than one tenant.".Red());
        }

        EntraTenantDiscovery.PrintCandidateTable(entraSetupContext.Terminal, tenantSelection.Candidates);
        entraSetupContext.Terminal.WriteLine("Hint: `dev entra setup --tenant <id|domain|name>`");
        Environment.ExitCode = 1;
        return false;

      case TenantSelectionStatus.NotFound:
        entraSetupContext.Terminal.WriteErrorLine(
          $"--tenant '{entraSetupContext.EntraSetupOptions.Tenant!.Trim()}' matched no visible tenant.".Red());
        EntraTenantDiscovery.PrintCandidateTable(entraSetupContext.Terminal, tenantSelection.Candidates);
        entraSetupContext.Terminal.WriteLine("Hint: `dev entra setup --tenant <id|domain|name>`");
        Environment.ExitCode = 1;
        return false;

      case TenantSelectionStatus.Selected:
        entraSetupContext.SelectedEntraTenant = tenantSelection.SelectedEntraTenant!;
        break;

      default:
        entraSetupContext.Terminal.WriteErrorLine("Unexpected tenant selection status.".Red());
        Environment.ExitCode = 1;
        return false;
    }

    if (!EntraTenants.TenantIdsEqual(entraSetupContext.SelectedEntraTenant.TenantId, entraSetupContext.SignedInTenantId))
    {
      EntraTenant signedInEntraTenant = tenants.FirstOrDefault(entraTenant =>
          EntraTenants.TenantIdsEqual(entraTenant.TenantId, entraSetupContext.SignedInTenantId))
        ?? new EntraTenant(entraSetupContext.SignedInTenantId, null, null, NameResolved: false);
      entraSetupContext.Terminal.WriteErrorLine(
        $"az is signed into {EntraTenants.FormatTenantLine(signedInEntraTenant)} but --tenant selected {EntraTenants.FormatTenantLine(entraSetupContext.SelectedEntraTenant)}.".Red());
      entraSetupContext.Terminal.WriteLine(EntraTenants.AzLoginTenantHint(entraSetupContext.SelectedEntraTenant.TenantId));
      Environment.ExitCode = 1;
      return false;
    }

    entraSetupContext.TenantId = entraSetupContext.SelectedEntraTenant.TenantId;
    entraSetupContext.TenantDisplayName = entraSetupContext.SelectedEntraTenant.DisplayName;
    entraSetupContext.TenantDomain = entraSetupContext.SelectedEntraTenant.DefaultDomain;

    entraSetupContext.Terminal.WriteLine($"Tenant: {EntraTenants.FormatTenantLine(entraSetupContext.SelectedEntraTenant)}");
    entraSetupContext.Terminal.WriteLine($"Signed in as: {(string.IsNullOrWhiteSpace(entraSetupContext.SignedInUser) ? "(unknown)" : entraSetupContext.SignedInUser)}");
    return true;
  }
}
