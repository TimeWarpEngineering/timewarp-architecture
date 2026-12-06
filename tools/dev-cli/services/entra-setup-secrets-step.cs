#region Purpose
// `dev entra setup` step: mint the client secret and write Web.Server user secrets.
#endregion

#region Design
// Mint a client secret on first write, --new-secret, or when stored ClientId/TenantId differs
// from the target app (GUID-equal, case-insensitive). A failed user-secrets list aborts
// (does not fail-open mint). The password is never printed.
// Writing ClientId wires Microsoft 365 sign-in. Obsolete sign-in policy keys found in user
// secrets (SignInOptions:*, AllowBootstrap, ReseedSiteSettings) are removed after the writes.
#endregion

namespace DevCli.Services;

internal static class EntraSetupSecretsStep
{
  internal static async Task<bool> MaybeMintSecretAsync(EntraSetupContext entraSetupContext)
  {
    Dictionary<string, string> secrets = [];
    bool listSucceeded = true;
    CommandOutput? listCommandOutput = null;
    if (!entraSetupContext.EntraSetupOptions.NewSecret)
    {
      listCommandOutput = await entraSetupContext.EntraCli.ListUserSecretsAsync().ConfigureAwait(false);
      listSucceeded = listCommandOutput.Success;
      secrets = listSucceeded ? EntraUserSecrets.ParseUserSecretsList(listCommandOutput.Stdout) : [];
      if (listSucceeded)
      {
        entraSetupContext.ListedSecrets = secrets;
        entraSetupContext.ListedSecretsCaptured = true;
      }
    }

    secrets.TryGetValue(EntraSetup.ClientIdKey, out string? existingClientId);
    secrets.TryGetValue(EntraSetup.TenantIdKey, out string? existingTenantId);
    secrets.TryGetValue(EntraSetup.TenantDisplayNameKey, out string? existingTenantDisplayName);

    if (!EntraClientSecrets.TryDecideMintClientSecret(
      entraSetupContext.EntraSetupOptions.NewSecret,
      listSucceeded,
      EntraUserSecrets.HasClientSecret(secrets),
      existingClientId,
      existingTenantId,
      entraSetupContext.AppId,
      entraSetupContext.TenantId,
      out bool mint,
      out bool appRegistrationChanged))
    {
      entraSetupContext.EntraCli.WriteFailure(
        listCommandOutput ?? CommandOutput.Empty(),
        "Failed to list Web.Server user secrets; not minting a client secret.");
      Environment.ExitCode = 1;
      return false;
    }

    entraSetupContext.MintedBecauseAppChanged = appRegistrationChanged;
    if (appRegistrationChanged)
    {
      string oldTenantLabel = !string.IsNullOrWhiteSpace(existingTenantDisplayName)
        ? existingTenantDisplayName
        : existingTenantId ?? "";
      entraSetupContext.Terminal.WriteLine(
        EntraClientSecrets.FormatAppRegistrationChangedMessage(existingClientId, oldTenantLabel));
    }

    if (entraSetupContext.EntraCli.IsDryRun)
    {
      entraSetupContext.Terminal.WriteLine(
        EntraClientSecrets.FormatMintDryRunDecision(mint, entraSetupContext.EntraSetupOptions.NewSecret, appRegistrationChanged));
    }

    if (!mint)
    {
      return true;
    }

    string displayName = EntraSetup.CredentialDisplayName(DateTimeOffset.UtcNow);
    string[] arguments =
    [
      "ad",
      "app",
      "credential",
      "reset",
      "--id",
      entraSetupContext.AppId,
      "--append",
      "--display-name",
      displayName,
      "--years",
      "1",
      "--query",
      "password",
      "-o",
      "tsv"
    ];
    CommandOutput commandOutput = await entraSetupContext.EntraCli.CaptureAzSecretAsync(arguments).ConfigureAwait(false);
    if (entraSetupContext.EntraCli.IsDryRun)
    {
      entraSetupContext.MintedSecret = EntraSetup.MaskedSecret;
      return true;
    }

    if (!commandOutput.Success)
    {
      entraSetupContext.EntraCli.WriteFailure(commandOutput, "Failed to mint an app credential. Stdout (the password) was not printed.");
      Environment.ExitCode = 1;
      return false;
    }

    entraSetupContext.MintedSecret = commandOutput.Stdout.Trim();
    if (string.IsNullOrEmpty(entraSetupContext.MintedSecret))
    {
      entraSetupContext.Terminal.WriteErrorLine("az ad app credential reset returned an empty password.".Red());
      Environment.ExitCode = 1;
      return false;
    }

    entraSetupContext.Terminal.WriteLine($"Minted client secret `{displayName}` (value not printed).");
    return true;
  }

  internal static async Task<bool> WriteUserSecretsAsync(EntraSetupContext entraSetupContext)
  {
    if (!entraSetupContext.ListedSecretsCaptured)
    {
      CommandOutput listedCommandOutput = await entraSetupContext.EntraCli.ListUserSecretsAsync().ConfigureAwait(false);
      if (!listedCommandOutput.Success)
      {
        entraSetupContext.EntraCli.WriteFailure(listedCommandOutput, "Failed to list Web.Server user secrets.");
        Environment.ExitCode = 1;
        return false;
      }

      entraSetupContext.ListedSecrets = EntraUserSecrets.ParseUserSecretsList(listedCommandOutput.Stdout);
      entraSetupContext.ListedSecretsCaptured = true;
    }

    List<(string Key, string Value, bool Mask)> pairs =
    [
      (EntraSetup.TenantIdKey, entraSetupContext.TenantId, false),
      (EntraSetup.ClientIdKey, entraSetupContext.AppId, false)
    ];

    if (!string.IsNullOrWhiteSpace(entraSetupContext.TenantDisplayName))
    {
      pairs.Add((EntraSetup.TenantDisplayNameKey, entraSetupContext.TenantDisplayName, false));
    }

    if (!string.IsNullOrWhiteSpace(entraSetupContext.TenantDomain))
    {
      pairs.Add((EntraSetup.TenantDomainKey, entraSetupContext.TenantDomain, false));
    }

    if (entraSetupContext.MintedSecret is not null)
    {
      pairs.Add((EntraSetup.ClientSecretKey, entraSetupContext.MintedSecret, true));
    }

    if (!string.IsNullOrWhiteSpace(entraSetupContext.EntraSetupOptions.PublicOrigin))
    {
      pairs.Add((EntraSetup.PublicOriginKey, entraSetupContext.EntraSetupOptions.PublicOrigin.Trim().TrimEnd('/'), false));
    }

    foreach ((string key, string value, bool mask) in pairs)
    {
      CommandOutput commandOutput = await entraSetupContext.EntraCli.SetUserSecretAsync(key, value, mask).ConfigureAwait(false);
      if (!commandOutput.Success)
      {
        entraSetupContext.EntraCli.WriteFailure(commandOutput, $"Failed to write user secret {key}.");
        Environment.ExitCode = 1;
        return false;
      }

      entraSetupContext.WrittenSecretKeys.Add(mask ? $"{key}={EntraSetup.MaskedSecret}" : key);
    }

    if (entraSetupContext.EntraCli.IsDryRun)
    {
      return true;
    }

    foreach (string obsoleteKey in EntraUserSecrets.ObsoleteKeysToRemove(entraSetupContext.ListedSecrets))
    {
      CommandOutput removedCommandOutput = await entraSetupContext.EntraCli.RemoveUserSecretAsync(obsoleteKey).ConfigureAwait(false);
      if (!removedCommandOutput.Success)
      {
        entraSetupContext.EntraCli.WriteFailure(removedCommandOutput, $"Failed to remove obsolete user secret {obsoleteKey}.");
        Environment.ExitCode = 1;
        return false;
      }

      entraSetupContext.Terminal.WriteLine($"Removed obsolete user secret {obsoleteKey}.");
    }

    return true;
  }
}
