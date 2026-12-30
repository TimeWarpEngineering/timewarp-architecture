#region Purpose
// `dev entra status`: show Entra user secrets (secret masked) and the app registration redirect URIs.
#endregion

#region Design
// Reads Web.Server user secrets first so a missing az login still shows local config. Microsoft 365
// is reported wired when Authentication:Entra:ClientId is set, not wired otherwise. App
// lookup prefers Authentication:Entra:ClientId for az show; also looks up by domain-suffixed
// then bare default display names and warns when that id differs from stored ClientId.
// --tenant enumerates visible tenants for an explicit match (refuse on not-found/ambiguous);
// omitting --tenant reports the tenant from user secrets and does not refuse when multiple
// Azure tenants are visible. Handler stores Command/Ct as fields so private methods are
// zero-parameter.
#endregion

namespace DevCli.Commands;

[NuruRoute("status", Description = "Show Entra user secrets (masked) and the app registration redirect URIs")]
internal sealed class EntraStatusCommand : EntraGroup, ICommand<Unit>
{
  [Option("tenant", Description = "Tenant id, default domain, or display name (match against visible Azure tenants)")]
  public string? Tenant { get; set; }

  [Option("target", Description = "ACA deployment target (aca or aca-neon)")]
  public string? Target { get; set; }

  internal sealed class Handler : IRequestHandler<EntraStatusCommand, Unit>
  {
    private readonly ITerminal Terminal;
    private EntraStatusCommand EntraStatusCommand = null!;
    private CancellationToken CancellationToken;
    private EntraCli EntraCli = null!;
    private Dictionary<string, string> Secrets = new(StringComparer.OrdinalIgnoreCase);

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public async ValueTask<Unit> Handle(EntraStatusCommand command, CancellationToken ct)
    {
      EntraStatusCommand = command;
      CancellationToken = ct;

      if (!AppFeatures.Require(Terminal, "dev entra status", AppFeatures.WebAppFeature)) return Unit.Value;
      if (command.Target is not null)
      {
        await DeployedEntraRunner.RunAsync(Terminal, command.Target, command.Tenant,
          null, null, null, false, false, true, ct).ConfigureAwait(false);
        return Unit.Value;
      }

      if (!EntraCli.TryFindRepoRoot(Terminal, out string repoRoot))
      {
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      EntraCli = new EntraCli(Terminal, repoRoot, dryRun: false, CancellationToken);

      if (!await ReadSecretsAsync())
      {
        return Unit.Value;
      }

      PrintSecrets();
      if (!await PrintTenantLineAsync())
      {
        return Unit.Value;
      }

      await PrintAppRegistrationAsync().ConfigureAwait(false);
      return Unit.Value;
    }

    private async Task<bool> ReadSecretsAsync()
    {
      CommandOutput commandOutput = await EntraCli.ListUserSecretsAsync().ConfigureAwait(false);
      if (!commandOutput.Success)
      {
        EntraCli.WriteFailure(commandOutput, "Failed to list Web.Server user secrets.");
        Environment.ExitCode = 1;
        return false;
      }

      Secrets = EntraUserSecrets.ParseUserSecretsList(commandOutput.Stdout);
      return true;
    }

    private void PrintSecrets()
    {
      string[] keys =
      [
        EntraSetup.TenantIdKey,
        EntraSetup.TenantDisplayNameKey,
        EntraSetup.TenantDomainKey,
        EntraSetup.ClientIdKey,
        EntraSetup.ClientSecretKey,
        EntraSetup.PublicOriginKey
      ];

      bool wired = Secrets.TryGetValue(EntraSetup.ClientIdKey, out string? clientId)
        && !string.IsNullOrWhiteSpace(clientId);
      Terminal.WriteLine($"Microsoft 365 sign-in: {(wired ? "wired" : "not wired")}");
      Terminal.WriteLine("");
      Terminal.WriteLine("User secrets (Authentication:Entra)");
      Terminal.WriteTable
      (
        tableBuilder =>
        {
          tableBuilder.AddColumns("Key", "Value");
          foreach (string key in keys)
          {
            string display = SecretDisplay(key);
            tableBuilder.AddRow(key, display);
          }
        }
      );

      WarnObsoleteTrustedTenants();
      WarnObsoleteSignInKeys();
    }

    private void WarnObsoleteSignInKeys()
    {
      IReadOnlyList<string> obsolete = EntraUserSecrets.ObsoleteKeysToRemove(Secrets);
      if (obsolete.Count == 0)
      {
        return;
      }

      Terminal.WriteLine("");
      Terminal.WriteErrorLine(
        $"Obsolete sign-in keys are set ({string.Join(", ", obsolete)}). The web server refuses to boot with them; run `dev entra setup` to remove them.".Yellow());
    }

    private void WarnObsoleteTrustedTenants()
    {
      bool present = Secrets.Keys.Any(static key =>
        key.StartsWith("Authentication:Entra:TrustedTenants", StringComparison.OrdinalIgnoreCase));
      if (!present)
      {
        return;
      }

      Terminal.WriteLine("");
      Terminal.WriteErrorLine(
        "Obsolete Authentication:Entra:TrustedTenants is set. Tenant acceptance is the admin policy on /Admin/Authentication.".Yellow());
      Terminal.WriteLine(
        $"dotnet user-secrets remove \"{EntraSetup.ObsoleteTrustedTenants0Key}\" --project {EntraSetup.WebServerProject}");
    }

    private string SecretDisplay(string key)
    {
      if (!Secrets.TryGetValue(key, out string? value) || string.IsNullOrEmpty(value))
      {
        return "(not set)";
      }

      return key == EntraSetup.ClientSecretKey ? EntraSetup.MaskSecret(value) : value;
    }

    private async Task<bool> PrintTenantLineAsync()
    {
      Terminal.WriteLine("");
      if (!string.IsNullOrWhiteSpace(EntraStatusCommand.Tenant))
      {
        if (!EntraCli.AzIsOnPath())
        {
          Terminal.WriteErrorLine("az is not on PATH; cannot resolve --tenant.".Red());
          Environment.ExitCode = 1;
          return false;
        }

        (bool accountOk, string signedInTenantId, _) =
          await EntraTenantDiscovery.TryReadSignedInAccountAsync(EntraCli, Terminal).ConfigureAwait(false);
        if (!accountOk)
        {
          Environment.ExitCode = 1;
          return false;
        }

        EntraTenantDiscovery entraTenantDiscovery = new(Terminal, EntraCli, signedInTenantId, verboseWarnings: false);
        IReadOnlyList<EntraTenant> tenants = await entraTenantDiscovery.EnumerateAsync().ConfigureAwait(false);
        TenantSelection tenantSelection = EntraTenants.SelectTenant(tenants, EntraStatusCommand.Tenant);
        if (tenantSelection.TenantSelectionStatus is TenantSelectionStatus.NotFound or TenantSelectionStatus.Ambiguous
          or TenantSelectionStatus.NoneVisible)
        {
          if (tenantSelection.TenantSelectionStatus == TenantSelectionStatus.NoneVisible)
          {
            Terminal.WriteErrorLine($"No tenants visible. {EntraCli.AzLoginHint}".Red());
          }
          else if (tenantSelection.TenantSelectionStatus == TenantSelectionStatus.NotFound)
          {
            Terminal.WriteErrorLine(
              $"--tenant '{EntraStatusCommand.Tenant.Trim()}' matched no visible tenant.".Red());
          }
          else
          {
            Terminal.WriteErrorLine(
              $"--tenant '{EntraStatusCommand.Tenant.Trim()}' matched more than one tenant.".Red());
          }

          EntraTenantDiscovery.PrintCandidateTable(Terminal, tenantSelection.Candidates);
          Environment.ExitCode = 1;
          return false;
        }

        Terminal.WriteLine($"Tenant: {EntraTenants.FormatTenantLine(tenantSelection.SelectedEntraTenant!)}");
        return true;
      }

      if (!Secrets.TryGetValue(EntraSetup.TenantIdKey, out string? tenantId)
        || string.IsNullOrWhiteSpace(tenantId))
      {
        return true;
      }

      Secrets.TryGetValue(EntraSetup.TenantDisplayNameKey, out string? displayName);
      Secrets.TryGetValue(EntraSetup.TenantDomainKey, out string? domain);
      bool resolved = !string.IsNullOrWhiteSpace(displayName) || !string.IsNullOrWhiteSpace(domain);
      EntraTenant fromSecretsEntraTenant = new(
        tenantId.Trim(),
        string.IsNullOrWhiteSpace(displayName) ? null : displayName,
        string.IsNullOrWhiteSpace(domain) ? null : domain,
        resolved);
      Terminal.WriteLine($"Tenant: {EntraTenants.FormatTenantLine(fromSecretsEntraTenant)}");
      return true;
    }

    private async Task PrintAppRegistrationAsync()
    {
      Terminal.WriteLine("");
      if (!EntraCli.AzIsOnPath())
      {
        Terminal.WriteLine("App registration: skipped (az is not on PATH).");
        return;
      }

      string? storedClientId = Secrets.TryGetValue(EntraSetup.ClientIdKey, out string? id)
        && !string.IsNullOrWhiteSpace(id)
        ? id.Trim()
        : null;

      string? foundByName = await FindAppIdByDisplayNameAsync(announceFailures: storedClientId is null)
        .ConfigureAwait(false);

      string? appId = storedClientId ?? foundByName;
      if (appId is null)
      {
        Terminal.WriteLine("App registration: not found (no ClientId in user secrets and no matching TimeWarp Architecture Dev app).");
        return;
      }

      string[] arguments =
      [
        "ad",
        "app",
        "show",
        "--id",
        appId,
        "--query",
        "{appId:appId,displayName:displayName,redirectUris:web.redirectUris}",
        "-o",
        "json"
      ];
      CommandOutput commandOutput = await EntraCli.CaptureAzAsync(arguments).ConfigureAwait(false);
      if (!commandOutput.Success)
      {
        Terminal.WriteLine($"App registration: {appId} (az ad app show failed — {EntraCli.AzLoginHint})");
        if (!string.IsNullOrWhiteSpace(commandOutput.Stderr))
        {
          Terminal.WriteErrorLine(commandOutput.Stderr);
        }

        WarnIfStoredClientIdDiffers(storedClientId, foundByName);
        return;
      }

      if (!EntraAzJson.TryReadAppShow(commandOutput.Stdout, out string shownAppId, out string displayName, out IReadOnlyList<string> redirectUris))
      {
        Terminal.WriteLine($"App registration: {appId} (could not parse az output)");
        WarnIfStoredClientIdDiffers(storedClientId, foundByName);
        return;
      }

      Terminal.WriteLine($"App registration: {shownAppId} ({displayName})");
      await EntraSetupAppStep.ReviewAudienceAsync(EntraCli, Terminal, shownAppId).ConfigureAwait(false);
      if (redirectUris.Count == 0)
      {
        Terminal.WriteLine("Redirect URIs: (none)");
        WarnIfStoredClientIdDiffers(storedClientId, foundByName);
        return;
      }

      Terminal.WriteLine("Redirect URIs:");
      foreach (string uri in redirectUris)
      {
        Terminal.WriteLine($"  {uri}");
      }

      WarnIfStoredClientIdDiffers(storedClientId, foundByName);
    }

    private void WarnIfStoredClientIdDiffers(string? storedClientId, string? foundByName)
    {
      if (!EntraClientSecrets.StoredClientIdDiffersFromFoundApp(storedClientId, foundByName))
      {
        return;
      }

      Terminal.WriteLine("");
      Terminal.WriteLine(EntraClientSecrets.FormatClientIdMismatchWarning(storedClientId!, foundByName!).Yellow());
    }

    private async Task<string?> FindAppIdByDisplayNameAsync(bool announceFailures)
    {
      Secrets.TryGetValue(EntraSetup.TenantDomainKey, out string? domain);
      IReadOnlyList<string> lookupNames = EntraAppLookup.AppLookupNames(explicitName: null, domain);
      string[] arguments =
      [
        "ad",
        "app",
        "list",
        "--display-name",
        EntraSetup.DefaultDisplayName,
        "--query",
        "[].{appId:appId,displayName:displayName}",
        "-o",
        "json"
      ];
      CommandOutput commandOutput = await EntraCli.CaptureAzAsync(arguments).ConfigureAwait(false);
      if (!commandOutput.Success)
      {
        if (announceFailures)
        {
          Terminal.WriteLine($"App registration: Azure lookup failed. {EntraCli.AzLoginHint}");
        }

        return null;
      }

      string preferredName = lookupNames[0];
      if (!EntraAzJson.TryFindExactAppIds(commandOutput.Stdout, preferredName, out IReadOnlyList<string> preferredIds))
      {
        return null;
      }

      IReadOnlyList<string> legacyIds = [];
      if (lookupNames.Count > 1)
      {
        if (!EntraAzJson.TryFindExactAppIds(commandOutput.Stdout, lookupNames[1], out legacyIds))
        {
          return null;
        }
      }

      EntraAppLookup.ResolveExistingApp(preferredIds, legacyIds, out string? appId, out bool ambiguous);
      if (ambiguous)
      {
        if (announceFailures)
        {
          Terminal.WriteLine($"App registration: multiple matches for '{preferredName}'.");
        }

        return null;
      }

      return appId;
    }
  }
}
