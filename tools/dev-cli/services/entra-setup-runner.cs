#region Purpose
// Runs `dev entra setup`: preflight, then the tenant, app, and secrets steps in order, then the summary.
#endregion

#region Design
// Orchestration only; each step lives in EntraSetupTenantStep, EntraSetupAppStep, and
// EntraSetupSecretsStep and returns false after setting Environment.ExitCode on failure.
// Mutations (app create/update, sp, credential reset, user-secrets set) skip on dry-run.
// The password and Graph tokens are never printed. Process calls go through EntraCli (Amuru).
#endregion

namespace DevCli.Services;

internal static class EntraSetupRunner
{
  internal static async Task RunAsync(ITerminal terminal, EntraSetupOptions entraSetupOptions, CancellationToken cancellationToken)
  {
    if (!EntraCli.TryFindRepoRoot(terminal, out string repoRoot))
    {
      Environment.ExitCode = 1;
      return;
    }

    EntraCli entraCli = new(terminal, repoRoot, entraSetupOptions.DryRun, cancellationToken);
    EntraSetupContext entraSetupContext = new(terminal, entraSetupOptions, entraCli, repoRoot);

    if (!PreflightAz(entraSetupContext))
    {
      return;
    }

    if (!await EntraSetupTenantStep.SelectAndValidateTenantAsync(entraSetupContext).ConfigureAwait(false))
    {
      return;
    }

    entraSetupContext.DisplayName = string.IsNullOrWhiteSpace(entraSetupOptions.Name)
      ? EntraAppLookup.DefaultAppDisplayName(entraSetupContext.TenantDomain)
      : entraSetupOptions.Name.Trim();

    if (!await EntraSetupAppStep.FindOrCreateAppAsync(entraSetupContext).ConfigureAwait(false))
    {
      return;
    }

    if (!await EntraSetupAppStep.ReviewAudienceAsync(entraCli, terminal, entraSetupContext.AppId, entraSetupContext.CreatedApp).ConfigureAwait(false)
      || !await EntraSetupAppStep.OfferOrganizationLookupAsync(entraSetupContext).ConfigureAwait(false))
    {
      return;
    }

    if (!await EntraSetupAppStep.MergeRedirectUrisAsync(entraSetupContext).ConfigureAwait(false))
    {
      return;
    }

    if (!await EntraSetupAppStep.EnsureServicePrincipalAsync(entraSetupContext).ConfigureAwait(false))
    {
      return;
    }

    if (entraSetupOptions.Sync && !await EntraSetupAppStep.RequestDirectorySyncAsync(entraSetupContext).ConfigureAwait(false))
    {
      return;
    }

    if (!await EntraSetupSecretsStep.MaybeMintSecretAsync(entraSetupContext).ConfigureAwait(false))
    {
      return;
    }

    if (!await EntraSetupSecretsStep.WriteUserSecretsAsync(entraSetupContext).ConfigureAwait(false))
    {
      return;
    }

    PrintSummary(entraSetupContext);
  }

  private static bool PreflightAz(EntraSetupContext entraSetupContext)
  {
    if (EntraCli.AzIsOnPath())
    {
      return true;
    }

    entraSetupContext.Terminal.WriteErrorLine("az is not on PATH. Install Azure CLI and retry.".Red());
    Environment.ExitCode = 1;
    return false;
  }

  private static void PrintSummary(EntraSetupContext entraSetupContext)
  {
    if (entraSetupContext.EntraCli.IsDryRun)
    {
      entraSetupContext.Terminal.WriteLine("Dry-run: no Azure or user-secrets changes.");
    }

    string secretStatus = EntraClientSecrets.FormatClientSecretSummary(
      entraSetupContext.MintedSecret is not null,
      entraSetupContext.MintedBecauseAppChanged);
    string written = entraSetupContext.WrittenSecretKeys.Count == 0
      ? "(none)"
      : string.Join(", ", entraSetupContext.WrittenSecretKeys);

    entraSetupContext.Terminal.WriteLine("");
    entraSetupContext.Terminal.WriteTable
    (
      tableBuilder => tableBuilder
        .AddColumns("Field", "Value")
        .AddRow("Tenant", EntraTenants.FormatTenantLine(entraSetupContext.SelectedEntraTenant))
        .AddRow("Signed in as", string.IsNullOrWhiteSpace(entraSetupContext.SignedInUser) ? "(unknown)" : entraSetupContext.SignedInUser)
        .AddRow("Display name", entraSetupContext.DisplayName)
        .AddRow("App id", entraSetupContext.AppId)
        .AddRow("Created app", entraSetupContext.CreatedApp ? "yes" : "no")
        .AddRow("Merged redirect URIs", entraSetupContext.MergedRedirectUris ? "yes" : "no")
        .AddRow("Created service principal", entraSetupContext.CreatedServicePrincipal ? "yes" : "no")
        .AddRow("Redirect URIs", string.Join(" ", entraSetupContext.DesiredRedirectUris))
        .AddRow("Secrets written", written)
        .AddRow("Client secret", secretStatus)
    );

    entraSetupContext.Terminal.WriteLine("");
    entraSetupContext.Terminal.WriteLine(EntraAppLookup.MultiTenantAcceptanceNote());
    if (EntraAppLookup.PublicOriginMissingFromRedirectUris(entraSetupContext.EntraSetupOptions.PublicOrigin, entraSetupContext.DesiredRedirectUris))
    {
      entraSetupContext.Terminal.WriteLine(
        $"Warning: --public-origin '{entraSetupContext.EntraSetupOptions.PublicOrigin!.Trim()}' was given but no redirect URI starts with it.".Yellow());
    }

    entraSetupContext.Terminal.WriteLine("");
    entraSetupContext.Terminal.WriteLine("Microsoft 365 sign-in is offered on the next Web.Server start. An administrator can turn it off on /Admin/Authentication.".Green());
    if (entraSetupContext.EntraSetupOptions.Sync && !entraSetupContext.EntraCli.IsDryRun)
    {
      entraSetupContext.Terminal.WriteLine(DeployedEntra.ConsentInstructions(entraSetupContext.TenantId, entraSetupContext.AppId));
    }
    else if (!entraSetupContext.EntraSetupOptions.Sync)
    {
      entraSetupContext.Terminal.WriteLine("Optional directory sync: use --sync to request Microsoft Graph User.Read.All (Application). A tenant administrator must grant consent.");
    }

    entraSetupContext.Terminal.WriteLine("Next: `dev run`, browse the app, click \"Continue with Microsoft 365\".".Green());
  }
}
