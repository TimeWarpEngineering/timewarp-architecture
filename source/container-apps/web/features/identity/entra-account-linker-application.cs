#region Purpose
// Links a Microsoft 365 (Entra) account to a signed-in principal: new link, link-merge, or already-have attach.
#endregion

#region Design
// RFC 219 D4: link requires the caller's PrincipalId (identity-session is enough — no passkey
// re-assert). EntraTicketProcessor checks the issuer and the mode first and hands the link path
// here. Duplicate handle is 409 with no foreign-id oracle. Revoked rows are non-hits for
// link-merge (403 EntraCredentialRevoked, not Restore; unique Type+Handle still blocks re-insert).
// Link: when the handle is owned by another active (non-revoked) unmerged principal B,
// the Entra credential proves B for the shared account merge. Revoked foreign rows refuse with
// 403 (do not merge). Locked accounts refuse with 403. Merged accounts refuse with 409.
// A foreign proof asks for confirmation first. The one-use decision binds both principals.
// Unique (Type, Handle) arbitrates competing inserts, including reserved revoked handles.
// AttachToPrincipalAsync is the bootstrap already-have path: link semantics without the merge, so
// any existing row for the handle refuses. Every link that lands a credential is stamped through
// EntraSignInStamp; the merged row is re-read first because the merge re-parented and re-versioned it.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

internal sealed class EntraAccountLinker
{
  private readonly AccountMerger AccountMerger;
  private readonly IPrincipalStore PrincipalStore;
  private readonly IEntraSignInPolicy EntraSignInPolicy;
  private readonly EntraSignInStamp EntraSignInStamp;

  public EntraAccountLinker
  (
    AccountMerger accountMerger,
    IPrincipalStore principalStore,
    IEntraSignInPolicy entraSignInPolicy,
    EntraSignInStamp entraSignInStamp
  )
  {
    AccountMerger = accountMerger;
    PrincipalStore = principalStore;
    EntraSignInPolicy = entraSignInPolicy;
    EntraSignInStamp = entraSignInStamp;
  }

  public async Task<OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails>> LinkAsync
  (
    Credential? existingCredential,
    byte[] handle,
    byte[] material,
    EntraIdTokenClaims entraIdTokenClaims,
    PrincipalId? linkCallerPrincipalId,
    PrincipalId? confirmedOwnerPrincipalId,
    CancellationToken cancellationToken
  )
  {
    if (linkCallerPrincipalId is null)
    {
      return IdentityProblems.Unauthenticated();
    }

    EntraSignInDecision linkEntraSignInDecision = await EntraSignInPolicy.EvaluateAsync(
      EntraSignInMode.Link,
      entraIdTokenClaims.TenantId,
      cancellationToken);
    if (!linkEntraSignInDecision.Allowed)
    {
      return linkEntraSignInDecision.SharedProblemDetails ?? IdentityProblems.UntrustedTenant();
    }

    PrincipalId callerPrincipalId = linkCallerPrincipalId.Value;
    if (confirmedOwnerPrincipalId.HasValue && existingCredential?.PrincipalId != confirmedOwnerPrincipalId)
    {
      return IdentityProblems.EntraOwnerChanged();
    }

    if (existingCredential is { IsRevoked: true })
    {
      return IdentityProblems.EntraCredentialRevoked();
    }

    if (existingCredential is { IsRevoked: false })
    {
      return await CompleteLinkWhenHandleOwnedAsync(existingCredential, entraIdTokenClaims, callerPrincipalId, confirmedOwnerPrincipalId, cancellationToken);
    }

    OneOf<PrincipalId, SharedProblemDetails> attached =
      await AddEntraCredentialAsync(handle, material, entraIdTokenClaims.AccountHint, callerPrincipalId, cancellationToken);
    if (attached.IsT1)
    {
      return attached.AsT1;
    }

    return attached.AsT0;
  }

  public async Task<OneOf<PrincipalId, SharedProblemDetails>> AttachToPrincipalAsync(
    EntraIdTokenClaims entraIdTokenClaims,
    PrincipalId principalId,
    CancellationToken cancellationToken)
  {
    byte[] handle = EntraAccountHandle.Encode(entraIdTokenClaims.TenantId, entraIdTokenClaims.ObjectId);
    byte[] material = EntraIssuerMaterial.FromTenantId(entraIdTokenClaims.TenantId);
    Credential? existingCredential = await PrincipalStore.FindCredentialByHandleAsync(
      CredentialType.EntraAccount,
      handle,
      cancellationToken);
    if (existingCredential is not null)
    {
      if (existingCredential.PrincipalId == principalId && !existingCredential.IsRevoked)
      {
        return IdentityProblems.AlreadyOnThisAccount("Microsoft 365 account");
      }

      return IdentityProblems.CredentialAlreadyRegistered("Entra account");
    }

    return await AddEntraCredentialAsync(
      handle,
      material,
      entraIdTokenClaims.AccountHint,
      principalId,
      cancellationToken);
  }

  private async Task<OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails>> CompleteLinkWhenHandleOwnedAsync(
    Credential existingCredential,
    EntraIdTokenClaims entraIdTokenClaims,
    PrincipalId callerPrincipalId,
    PrincipalId? confirmedOwnerPrincipalId,
    CancellationToken cancellationToken)
  {
    if (existingCredential.PrincipalId == callerPrincipalId)
    {
      return IdentityProblems.AlreadyOnThisAccount("Microsoft 365 account");
    }

    Principal? ownerPrincipal = await PrincipalStore.GetPrincipalAsync(existingCredential.PrincipalId, cancellationToken);
    if (ownerPrincipal is null)
    {
      return IdentityProblems.AccountNotMergeable();
    }

    if (!ownerPrincipal.IsActive || ownerPrincipal.MergedIntoPrincipalId is not null)
    {
      return ownerPrincipal.MergedIntoPrincipalId.HasValue ? IdentityProblems.AccountMerged() : IdentityProblems.Quarantined();
    }

    Principal? callerPrincipal = await PrincipalStore.GetPrincipalAsync(callerPrincipalId, cancellationToken);
    if (ownerPrincipal.PrincipalKind != PrincipalKind.Human
        || callerPrincipal is not { IsActive: true, PrincipalKind: PrincipalKind.Human, MergedIntoPrincipalId: null })
    {
      return IdentityProblems.AccountNotMergeable();
    }

    if (confirmedOwnerPrincipalId is null)
    {
      return new EntraChoiceRequired(ownerPrincipal.Id);
    }

    try
    {
      await AccountMerger.MergeAsync(existingCredential, callerPrincipalId, cancellationToken);
    }
    catch (InvalidOperationException)
    {
      return IdentityProblems.AccountNotMergeable();
    }
    catch (ConcurrencyConflictException)
    {
      return IdentityProblems.TooMuchContention();
    }

    Credential? mergedCredential = await PrincipalStore.GetCredentialAsync(existingCredential.Id, cancellationToken);
    if (mergedCredential is { IsRevoked: false })
    {
      await EntraSignInStamp.RecordSignInAsync(mergedCredential, entraIdTokenClaims, cancellationToken);
    }

    return callerPrincipalId;
  }

  private async Task<OneOf<PrincipalId, SharedProblemDetails>> AddEntraCredentialAsync(
    byte[] handle,
    byte[] material,
    string? accountHint,
    PrincipalId principalId,
    CancellationToken cancellationToken)
  {
    Principal? principal = await PrincipalStore.GetPrincipalAsync(principalId, cancellationToken);
    if (principal?.MergedIntoPrincipalId is not null)
    {
      return IdentityProblems.AccountMerged();
    }

    if (principal is { IsActive: false })
    {
      return IdentityProblems.Quarantined();
    }

    if (principal is not { IsActive: true, PrincipalKind: PrincipalKind.Human, MergedIntoPrincipalId: null })
    {
      return IdentityProblems.AccountNotMergeable();
    }

    var credential = Credential.Create(
      principalId,
      CredentialType.EntraAccount,
      handle,
      material,
      EntraIdTokenClaims.ProviderLabel,
      accountHint: accountHint);
    try
    {
      await PrincipalStore.AddCredentialAsync(credential, cancellationToken);
    }
    catch (InvalidOperationException)
    {
      if ((await PrincipalStore.GetPrincipalAsync(principalId, cancellationToken).ConfigureAwait(false))?.MergedIntoPrincipalId is not null)
      {
        return IdentityProblems.AccountMerged();
      }

      return IdentityProblems.CredentialAlreadyRegistered("Entra account");
    }

    await EntraSignInStamp.RecordNewAsync(credential, cancellationToken);
    return principalId;
  }
}
