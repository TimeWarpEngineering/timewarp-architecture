#region Purpose
// Shared read-only Azure tenant enumeration for `dev entra setup` and `dev entra status`.
#endregion

#region Design
// Process layer (EntraCli + ITerminal) so tests stay on EntraTenants pure helpers. Graph and
// get-access-token failures never abort enumeration — unresolved tenants keep the GUID and an
// az login --tenant hint. Does not run az login or az config set. Always executes under
// --dry-run (read-only). Bearer headers go through CaptureAzReadOnlyMaskedAsync.
// PrintCandidateTable also prints full lines: WriteTable truncates to the width.
#endregion

namespace DevCli.Services;

internal sealed class EntraTenantDiscovery
{
  private readonly ITerminal Terminal;
  private readonly EntraCli EntraCli;
  private readonly string SignedInTenantId;
  private readonly bool VerboseWarnings;

  internal EntraTenantDiscovery(
    ITerminal terminal,
    EntraCli entraCli,
    string signedInTenantId,
    bool verboseWarnings)
  {
    Terminal = terminal;
    EntraCli = entraCli;
    SignedInTenantId = signedInTenantId;
    VerboseWarnings = verboseWarnings;
  }

  internal static async Task<(bool Success, string TenantId, string User)> TryReadSignedInAccountAsync(
    EntraCli entraCli,
    ITerminal terminal)
  {
    string[] arguments =
    [
      "account",
      "show",
      "--query",
      "{tenantId:tenantId, user:user.name}",
      "-o",
      "json"
    ];
    CommandOutput commandOutput = await entraCli.CaptureAzReadOnlyAsync(arguments).ConfigureAwait(false);
    if (!commandOutput.Success)
    {
      entraCli.WriteFailure(commandOutput, EntraCli.AzLoginHint);
      return (false, "", "");
    }

    if (!EntraAzJson.TryReadAccount(commandOutput.Stdout, out string tenantId, out string user))
    {
      terminal.WriteErrorLine("Could not parse tenant id from `az account show`.".Red());
      return (false, "", "");
    }

    return (true, tenantId, user);
  }

  internal async Task<IReadOnlyList<EntraTenant>> EnumerateAsync()
  {
    List<string> fromAccount = [];
    List<string> fromTenantList = [];
    if (!string.IsNullOrWhiteSpace(SignedInTenantId))
    {
      fromAccount.Add(SignedInTenantId);
    }

    string[] accountListArguments = ["account", "list", "-o", "json"];
    CommandOutput accountListCommandOutput = await EntraCli.CaptureAzReadOnlyAsync(accountListArguments).ConfigureAwait(false);
    if (accountListCommandOutput.Success)
    {
      if (EntraTenantJson.TryReadTenantIdsFromAccountList(accountListCommandOutput.Stdout, out IReadOnlyList<string> accountIds))
      {
        fromAccount.AddRange(accountIds);
      }
      else if (VerboseWarnings)
      {
        Terminal.WriteLine("Warning: could not parse `az account list` JSON; using signed-in tenant only.");
      }
    }
    else if (VerboseWarnings)
    {
      Terminal.WriteLine("Warning: `az account list` failed; using signed-in tenant only.");
    }

    string[] tenantListArguments = ["account", "tenant", "list", "-o", "json"];
    CommandOutput tenantListCommandOutput = await EntraCli.CaptureAzReadOnlyAsync(tenantListArguments).ConfigureAwait(false);
    if (tenantListCommandOutput.Success)
    {
      if (EntraTenantJson.TryReadTenantIdsFromTenantList(tenantListCommandOutput.Stdout, out IReadOnlyList<string> tenantIds))
      {
        fromTenantList.AddRange(tenantIds);
      }
      else if (VerboseWarnings)
      {
        Terminal.WriteLine("Warning: could not parse `az account tenant list` JSON.");
      }
    }
    else
    {
      Terminal.WriteLine(
        "Note: `az account tenant list` unavailable; subscription-less tenants were not listed.");
    }

    IReadOnlyList<string> uniqueIds = EntraTenants.CollectTenantIds(fromAccount, fromTenantList);
    List<EntraTenant> tenants = [];
    foreach (string tenantId in uniqueIds)
    {
      tenants.Add(await ResolveTenantAsync(tenantId).ConfigureAwait(false));
    }

    return tenants;
  }

  internal static void PrintCandidateTable(ITerminal terminal, IReadOnlyList<EntraTenant> tenants)
  {
    terminal.WriteLine("");
    terminal.WriteTable
    (
      tableBuilder =>
      {
        tableBuilder.AddColumns("Tenant", "Domain", "Id", "Notes");
        foreach (EntraTenant entraTenant in tenants)
        {
          string name = entraTenant.NameResolved && !string.IsNullOrWhiteSpace(entraTenant.DisplayName)
            ? entraTenant.DisplayName
            : "(name unavailable)";
          string domain = string.IsNullOrWhiteSpace(entraTenant.DefaultDomain)
            ? "(unknown)"
            : entraTenant.DefaultDomain;
          string notes = entraTenant.NameResolved
            ? ""
            : $"name unavailable — run: {EntraTenants.AzLoginTenantHint(entraTenant.TenantId)}";
          tableBuilder.AddRow(name, domain, entraTenant.TenantId, notes);
        }
      }
    );

    terminal.WriteLine("Full values for --tenant:");
    foreach (EntraTenant tenantEntraTenant in tenants)
    {
      terminal.WriteLine($"  {EntraTenants.FormatTenantLine(tenantEntraTenant)}");
    }
  }

  private async Task<EntraTenant> ResolveTenantAsync(string tenantId)
  {
    if (EntraTenants.TenantIdsEqual(tenantId, SignedInTenantId))
    {
      string[] arguments =
      [
        "rest",
        "--method",
        "get",
        "--url",
        EntraCli.GraphOrganizationUrl
      ];
      CommandOutput commandOutput = await EntraCli.CaptureAzReadOnlyAsync(arguments).ConfigureAwait(false);
      if (commandOutput.Success
        && EntraTenantJson.TryReadOrganization(commandOutput.Stdout, out _, out string? displayName, out string? defaultDomain))
      {
        bool resolved = !string.IsNullOrWhiteSpace(displayName) || !string.IsNullOrWhiteSpace(defaultDomain);
        return new EntraTenant(tenantId, displayName, defaultDomain, resolved);
      }

      if (VerboseWarnings)
      {
        Terminal.WriteLine(
          $"Warning: Graph organization lookup failed for signed-in tenant {tenantId}; name unavailable.");
      }

      return new EntraTenant(tenantId, null, null, NameResolved: false);
    }

    string[] tokenArguments =
    [
      "account",
      "get-access-token",
      "--tenant",
      tenantId,
      "--resource",
      EntraCli.GraphResource,
      "-o",
      "json"
    ];
    CommandOutput tokenCommandOutput = await EntraCli.CaptureAzTokenAsync(tokenArguments).ConfigureAwait(false);
    if (!tokenCommandOutput.Success
      || !EntraTenantJson.TryReadAccessToken(tokenCommandOutput.Stdout, out string? accessToken)
      || string.IsNullOrEmpty(accessToken))
    {
      return new EntraTenant(tenantId, null, null, NameResolved: false);
    }

    string[] graphArguments =
    [
      "rest",
      "--method",
      "get",
      "--url",
      EntraCli.GraphOrganizationUrl,
      "--headers",
      $"Authorization=Bearer {accessToken}"
    ];
    CommandOutput graphCommandOutput = await EntraCli.CaptureAzReadOnlyMaskedAsync(graphArguments).ConfigureAwait(false);
    if (graphCommandOutput.Success
      && EntraTenantJson.TryReadOrganization(graphCommandOutput.Stdout, out _, out string? otherName, out string? otherDomain))
    {
      bool resolved = !string.IsNullOrWhiteSpace(otherName) || !string.IsNullOrWhiteSpace(otherDomain);
      return new EntraTenant(tenantId, otherName, otherDomain, resolved);
    }

    return new EntraTenant(tenantId, null, null, NameResolved: false);
  }
}
