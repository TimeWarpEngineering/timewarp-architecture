#region Purpose
// Completes an Entra ID ticket: validate tid/oid/iss, then link, sync-hit, or bootstrap choice.
#endregion

#region Design
// Label enrichment follows a committed sign-in, link or merge. Give discovery and storage a
// one-second cancellation budget. Log failures and continue issuing the session unless the
// caller cancelled. Enrichment cannot change the admission decision.
// RFC 219 fork 1 + D4 + D10. HTTP Challenge/OnTicketReceived stay in the server adapter; this type
// is the store-side decision. Every entry point checks the issuer first: a mismatch logs Warning
// with expected vs token issuer URIs (not secrets) and returns a 400 whose detail names that check.
// The link mode and the already-have attach go to EntraAccountLinker (link, merge, and
// credential ownership rules live there). Last-used stamps and the account hint refresh
// go to EntraSignInStamp. Both are built here from the injected stores, so the DI registration is
// this one type.
// Sync-hit is Find-by-handle of an active EntraAccount. Revoked rows are non-hits for sync
// (403 EntraCredentialRevoked, not Restore; unique Type+Handle still blocks re-insert).
// Bootstrap Create is gated by IEntraSignInPolicy (site settings EntraAllowBootstrap AND tenant
// acceptance: home tenant or restricted list, or any non-empty tid). Unknown-handle bootstrap does NOT mint a
// principal immediately: ProcessAsync returns EntraChoiceRequired so the HTTP adapter parks
// claims and the SPA choose page decides create vs already-have. CompleteBootstrapCreateAsync
// is the original mint (Principal.Create + EntraAccount + first-admin). AttachEntraToPrincipalAsync
// is link semantics for the already-have path.
// Concurrent first-login for the same tid:oid can miss both finds, create two principals, and
// lose on unique (Type, Handle) at AddCredentialAsync. On that InvalidOperationException, re-Find
// by handle; an active winner is treated as sync-hit (return that PrincipalId). IPrincipalStore
// has no delete-principal — the losing AddPrincipalAsync row is abandoned.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public sealed class EntraTicketProcessor
{
  public const string ModeLink = "link";
  public const string ModeBootstrap = "bootstrap";

  private static readonly Action<ILogger, string, string, Exception?> LogIssuerMismatch =
    LoggerMessage.Define<string, string>
    (
      LogLevel.Warning,
      new EventId(1, nameof(LogIssuerMismatch)),
      "Entra ticket issuer does not match tenant. ExpectedIssuer={ExpectedIssuer} TokenIssuer={TokenIssuer}"
    );

  private static readonly Action<ILogger, Exception?> LogLabelFailure =
    LoggerMessage.Define(LogLevel.Warning, new EventId(2, nameof(LogLabelFailure)),
      "Could not refresh the organization label after Microsoft sign-in.");

  private readonly ISiteSettingsStore? SiteSettingsStore;
  private readonly EntraTenantResolver? EntraTenantResolver;
  private readonly IPrincipalStore PrincipalStore;
  private readonly IPrincipalRoleStore PrincipalRoleStore;
  private readonly IEntraSignInPolicy EntraSignInPolicy;
  private readonly EntraSignInStamp EntraSignInStamp;
  private readonly EntraAccountLinker EntraAccountLinker;
  private readonly ILogger<EntraTicketProcessor> Logger;

  public EntraTicketProcessor
  (
    IPrincipalStore principalStore,
    IPrincipalRoleStore principalRoleStore,
    IEntraSignInPolicy entraSignInPolicy,
    CredentialUsageRecorder credentialUsageRecorder,
    ILogger<EntraTicketProcessor> logger,
    AccountMerger accountMerger,
    ISiteSettingsStore? siteSettingsStore = null,
    EntraTenantResolver? entraTenantResolver = null
  )
  {
    PrincipalStore = principalStore;
    PrincipalRoleStore = principalRoleStore;
    EntraSignInPolicy = entraSignInPolicy;
    EntraSignInStamp = new EntraSignInStamp(principalStore, credentialUsageRecorder);
    EntraAccountLinker = new EntraAccountLinker(accountMerger, principalStore, entraSignInPolicy, EntraSignInStamp);
    Logger = logger;
    SiteSettingsStore = siteSettingsStore;
    EntraTenantResolver = entraTenantResolver;
  }

  public async Task FillDomainAsync(EntraIdTokenClaims entraIdTokenClaims, CancellationToken cancellationToken)
  {
    if (SiteSettingsStore is null || EntraTenantResolver is null) return;

    using var timeoutCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    timeoutCancellationTokenSource.CancelAfter(TimeSpan.FromSeconds(1));
    try
    {
      await EntraOrganization.FillDomainAsync(entraIdTokenClaims, SiteSettingsStore, EntraTenantResolver,
        timeoutCancellationTokenSource.Token).ConfigureAwait(false);
    }
    catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
    {
      LogLabelFailure(Logger, exception);
    }
  }

  public async Task<OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails>> ProcessAsync
  (
    EntraIdTokenClaims entraIdTokenClaims,
    string mode,
    PrincipalId? linkCallerPrincipalId,
    CancellationToken cancellationToken,
    PrincipalId? confirmedOwnerPrincipalId = null
  )
  {
    if (!IssuerMatchesTenant(entraIdTokenClaims, out string expectedIssuer))
    {
      LogIssuerMismatch(Logger, expectedIssuer, entraIdTokenClaims.Issuer, null);
      return IdentityProblems.InvalidEntraTokenIssuerMismatch();
    }

    bool isLink = string.Equals(mode, ModeLink, StringComparison.OrdinalIgnoreCase);
    if (!isLink && !string.Equals(mode, ModeBootstrap, StringComparison.OrdinalIgnoreCase))
    {
      return IdentityProblems.InvalidEntraMode();
    }

    byte[] handle = EntraAccountHandle.Encode(entraIdTokenClaims.TenantId, entraIdTokenClaims.ObjectId);
    byte[] material = EntraIssuerMaterial.FromTenantId(entraIdTokenClaims.TenantId);
    Credential? existingCredential = await PrincipalStore.FindCredentialByHandleAsync(
      CredentialType.EntraAccount,
      handle,
      cancellationToken);

    if (isLink)
    {
      return await EntraAccountLinker.LinkAsync(existingCredential, handle, material, entraIdTokenClaims, linkCallerPrincipalId, confirmedOwnerPrincipalId, cancellationToken);
    }

    return await ProcessBootstrapAsync(existingCredential, entraIdTokenClaims, cancellationToken);
  }

  private static bool IssuerMatchesTenant(EntraIdTokenClaims entraIdTokenClaims, out string expectedIssuer)
  {
    expectedIssuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(entraIdTokenClaims.TenantId));
    return string.Equals(entraIdTokenClaims.Issuer, expectedIssuer, StringComparison.Ordinal);
  }

  private async Task<OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails>> ProcessBootstrapAsync
  (
    Credential? existingCredential,
    EntraIdTokenClaims entraIdTokenClaims,
    CancellationToken cancellationToken
  )
  {
    if (existingCredential is { IsRevoked: false })
    {
      EntraSignInDecision syncHitEntraSignInDecision = await EntraSignInPolicy.EvaluateAsync(
        EntraSignInMode.SyncHit,
        entraIdTokenClaims.TenantId,
        cancellationToken);
      if (!syncHitEntraSignInDecision.Allowed)
      {
        return syncHitEntraSignInDecision.SharedProblemDetails ?? IdentityProblems.UntrustedTenant();
      }

      Principal? principal = await PrincipalStore.GetPrincipalAsync(existingCredential.PrincipalId, cancellationToken);
      if (principal is null)
      {
        return IdentityProblems.AuthenticationFailed();
      }

      if (!principal.IsActive)
      {
        return IdentityProblems.Quarantined();
      }

      await EntraSignInStamp.RecordSignInAsync(existingCredential, entraIdTokenClaims, cancellationToken);
      return existingCredential.PrincipalId;
    }

    if (existingCredential is { IsRevoked: true })
    {
      EntraSignInDecision revokedTenantEntraSignInDecision = await EntraSignInPolicy.EvaluateAsync(
        EntraSignInMode.SyncHit,
        entraIdTokenClaims.TenantId,
        cancellationToken);
      if (!revokedTenantEntraSignInDecision.Allowed)
      {
        return revokedTenantEntraSignInDecision.SharedProblemDetails ?? IdentityProblems.UntrustedTenant();
      }

      return IdentityProblems.EntraCredentialRevoked();
    }

    EntraSignInDecision createEntraSignInDecision = await EntraSignInPolicy.EvaluateAsync(
      EntraSignInMode.BootstrapCreate,
      entraIdTokenClaims.TenantId,
      cancellationToken);
    if (!createEntraSignInDecision.Allowed)
    {
      return createEntraSignInDecision.SharedProblemDetails ?? IdentityProblems.BootstrapNotAllowed();
    }

    return new EntraChoiceRequired();
  }

  public async Task<OneOf<PrincipalId, SharedProblemDetails>> CompleteBootstrapCreateAsync(
    EntraIdTokenClaims entraIdTokenClaims,
    CancellationToken cancellationToken)
  {
    if (!IssuerMatchesTenant(entraIdTokenClaims, out string expectedIssuer))
    {
      LogIssuerMismatch(Logger, expectedIssuer, entraIdTokenClaims.Issuer, null);
      return IdentityProblems.InvalidEntraTokenIssuerMismatch();
    }

    EntraSignInDecision createEntraSignInDecision = await EntraSignInPolicy.EvaluateAsync(
      EntraSignInMode.BootstrapCreate,
      entraIdTokenClaims.TenantId,
      cancellationToken);
    if (!createEntraSignInDecision.Allowed)
    {
      return createEntraSignInDecision.SharedProblemDetails ?? IdentityProblems.BootstrapNotAllowed();
    }

    byte[] handle = EntraAccountHandle.Encode(entraIdTokenClaims.TenantId, entraIdTokenClaims.ObjectId);
    byte[] material = EntraIssuerMaterial.FromTenantId(entraIdTokenClaims.TenantId);
    Credential? existingCredential = await PrincipalStore.FindCredentialByHandleAsync(
      CredentialType.EntraAccount,
      handle,
      cancellationToken);
    if (existingCredential is { IsRevoked: false })
    {
      Principal? existingPrincipal = await PrincipalStore.GetPrincipalAsync(existingCredential.PrincipalId, cancellationToken);
      if (existingPrincipal is null)
      {
        return IdentityProblems.AuthenticationFailed();
      }

      if (!existingPrincipal.IsActive)
      {
        return IdentityProblems.Quarantined();
      }

      await EntraSignInStamp.RecordSignInAsync(existingCredential, entraIdTokenClaims, cancellationToken);
      return existingCredential.PrincipalId;
    }

    if (existingCredential is { IsRevoked: true })
    {
      return IdentityProblems.EntraCredentialRevoked();
    }

    var createdPrincipal = Principal.Create(PrincipalKind.Human);
    if (!string.IsNullOrWhiteSpace(entraIdTokenClaims.DisplayName))
    {
      createdPrincipal.SetDisplayName(entraIdTokenClaims.DisplayName);
    }

    await PrincipalStore.AddPrincipalAsync(createdPrincipal, cancellationToken);

    var entraCredential = Credential.Create(
      createdPrincipal.Id,
      CredentialType.EntraAccount,
      handle,
      material,
      EntraIdTokenClaims.ProviderLabel,
      accountHint: entraIdTokenClaims.AccountHint);
    try
    {
      await PrincipalStore.AddCredentialAsync(entraCredential, cancellationToken);
    }
    catch (InvalidOperationException)
    {
      Credential? winnerCredential = await PrincipalStore.FindCredentialByHandleAsync(
        CredentialType.EntraAccount,
        handle,
        cancellationToken);
      if (winnerCredential is { IsRevoked: false })
      {
        Principal? winnerPrincipal = await PrincipalStore.GetPrincipalAsync(
          winnerCredential.PrincipalId,
          cancellationToken);
        if (winnerPrincipal is null)
        {
          return IdentityProblems.AuthenticationFailed();
        }

        if (!winnerPrincipal.IsActive)
        {
          return IdentityProblems.Quarantined();
        }

        await EntraSignInStamp.RecordSignInAsync(winnerCredential, entraIdTokenClaims, cancellationToken);
        return winnerCredential.PrincipalId;
      }

      return IdentityProblems.CredentialAlreadyRegistered("Entra account");
    }

    await EntraSignInStamp.RecordNewAsync(entraCredential, cancellationToken);
    _ = await PrincipalRoleStore.TryClaimFirstAdministratorAsync(createdPrincipal.Id, cancellationToken);
    return createdPrincipal.Id;
  }

  public async Task<OneOf<PrincipalId, SharedProblemDetails>> AttachEntraToPrincipalAsync(
    EntraIdTokenClaims entraIdTokenClaims,
    PrincipalId principalId,
    CancellationToken cancellationToken)
  {
    if (!IssuerMatchesTenant(entraIdTokenClaims, out string expectedIssuer))
    {
      LogIssuerMismatch(Logger, expectedIssuer, entraIdTokenClaims.Issuer, null);
      return IdentityProblems.InvalidEntraTokenIssuerMismatch();
    }

    EntraSignInDecision entraSignInDecision = await EntraSignInPolicy.EvaluateAsync(
      EntraSignInMode.Link, entraIdTokenClaims.TenantId, cancellationToken);
    if (!entraSignInDecision.Allowed)
    {
      return entraSignInDecision.SharedProblemDetails ?? IdentityProblems.UntrustedTenant();
    }

    return await EntraAccountLinker.AttachToPrincipalAsync(entraIdTokenClaims, principalId, cancellationToken);
  }
}
