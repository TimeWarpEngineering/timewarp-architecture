#region Purpose
// Verifies a merge-scoped passkey assertion and merges the credential's principal into the caller.
#endregion

#region Design
// Auth first, RP select, decode, consume Merge challenge, lookup by handle, Verify, then:
//   credential on caller → 409 Already on this account
//   source merged/quarantined → 403
//   else MergePrincipalAsync(source, caller) and audit both ids + credential id.
// The store deletes the source user's xAI API key row in that save.
// Quarantine/merged check is post-Verify (same oracle posture as CompletePasskeyAuthentication).
// PasskeyAudience: under AdministratorsOnly a non-administrator gets 403 PasskeyAdministratorsOnly
// (PasskeyAudiencePolicy.AddPasskeyProblemAsync) right after the caller is known, before any
// ceremony state is touched.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

using static TimeWarp.Architecture.Features.Identity.CompleteAddExistingPasskey;

public sealed partial class CompleteAddExistingPasskey
{
  public class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private static readonly Action<ILogger, WebAuthnFailureReason, string, Exception?> LogVerificationFailed =
      LoggerMessage.Define<WebAuthnFailureReason, string>
      (
        LogLevel.Information,
        new EventId(1, nameof(LogVerificationFailed)),
        "Add-existing-passkey verification failed: {FailureReason} (rpId {RelyingPartyId})"
      );

    private static readonly Action<ILogger, Guid, Guid, Guid, Exception?> LogMerged =
      LoggerMessage.Define<Guid, Guid, Guid>
      (
        LogLevel.Information,
        new EventId(2, nameof(LogMerged)),
        "Merged principal {SourcePrincipalId} into {TargetPrincipalId} via credential {CredentialId}"
      );

    private readonly IPrincipalStore PrincipalStore;
    private readonly IWebAuthnChallengeStore WebAuthnChallengeStore;
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IRequestHostAccessor RequestHostAccessor;
    private readonly IOptions<WebAuthnOptions> Options;
    private readonly ILogger<Handler> Logger;
    private readonly ISiteSettingsStore SiteSettingsStore;
    private readonly IPermissionEvaluator PermissionEvaluator;

    public Handler(
      IPrincipalStore principalStore,
      IWebAuthnChallengeStore webAuthnChallengeStore,
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IRequestHostAccessor requestHostAccessor,
      IOptions<WebAuthnOptions> options,
      ILogger<Handler> logger,
      ISiteSettingsStore siteSettingsStore,
      IPermissionEvaluator permissionEvaluator)
    {
      SiteSettingsStore = siteSettingsStore;
      PermissionEvaluator = permissionEvaluator;
      PrincipalStore = principalStore;
      WebAuthnChallengeStore = webAuthnChallengeStore;
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      RequestHostAccessor = requestHostAccessor;
      Options = options;
      Logger = logger;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(Command command, CancellationToken cancellationToken)
    {
      PrincipalId? callerPrincipalId = await CurrentPrincipalAccessor.GetCurrentPrincipalIdAsync(cancellationToken);
      if (callerPrincipalId is null)
      {
        return IdentityProblems.Unauthenticated();
      }

      if (await PasskeyAudiencePolicy.AddPasskeyProblemAsync(SiteSettingsStore, PermissionEvaluator, callerPrincipalId.Value, cancellationToken).ConfigureAwait(false) is { } audienceSharedProblemDetails)
      {
        return audienceSharedProblemDetails;
      }

      OneOf<WebAuthnRelyingParty, SharedProblemDetails> relyingPartyResult =
        WebAuthnRelyingPartySelection.Select(RequestHostAccessor.GetRequestHost(), Options.Value);
      if (relyingPartyResult.IsT1)
      {
        return relyingPartyResult.AsT1;
      }

      WebAuthnRelyingParty webAuthnRelyingParty = relyingPartyResult.AsT0;
      if (!WebAuthnPayloadDecoder.TryDecode(command.CredentialId, out byte[] credentialIdBytes)
        || !WebAuthnPayloadDecoder.TryDecode(command.ClientDataJson, out byte[] clientDataJsonBytes)
        || !WebAuthnPayloadDecoder.TryDecode(command.AuthenticatorData, out byte[] authenticatorDataBytes)
        || !WebAuthnPayloadDecoder.TryDecode(command.Signature, out byte[] signatureBytes))
      {
        return IdentityProblems.MalformedPayload("CredentialId, ClientDataJson, AuthenticatorData, and Signature");
      }

      if (!WebAuthnChallengeReader.TryReadChallenge(clientDataJsonBytes, out byte[] challenge)
        || !WebAuthnChallengeStore.TryConsume(WebAuthnCeremonyType.Merge, challenge))
      {
        return IdentityProblems.ChallengeInvalid("merge");
      }

      Credential? credential = await PrincipalStore.FindCredentialByHandleAsync(CredentialType.Passkey, credentialIdBytes, cancellationToken);
      if (credential?.IsRevoked != false)
      {
        return IdentityProblems.AuthenticationFailed();
      }

      WebAuthnAssertionResult verifyWebAuthnAssertionResult =
        WebAuthnAuthentication.Verify(webAuthnRelyingParty, challenge, credential.PublicMaterial, clientDataJsonBytes, authenticatorDataBytes, signatureBytes);
      if (!verifyWebAuthnAssertionResult.IsValid)
      {
        LogVerificationFailed(Logger, verifyWebAuthnAssertionResult.WebAuthnFailureReason, webAuthnRelyingParty.Id, null);
        return IdentityProblems.AuthenticationFailed();
      }

      if (credential.PrincipalId == callerPrincipalId.Value)
      {
        return IdentityProblems.AlreadyOnThisAccount("passkey");
      }

      Principal? sourcePrincipal = await PrincipalStore.GetPrincipalAsync(credential.PrincipalId, cancellationToken);
      if (sourcePrincipal is null)
      {
        return IdentityProblems.AuthenticationFailed();
      }

      if (!sourcePrincipal.IsActive || sourcePrincipal.MergedIntoPrincipalId is not null)
      {
        return IdentityProblems.AccountNotMergeable();
      }

      IReadOnlyList<Credential> sourceActive =
        await PrincipalStore.ListCredentialsAsync(sourcePrincipal.Id, includeRevoked: false, cancellationToken);
      int moved = sourceActive.Count;
      try
      {
        await PrincipalStore.MergePrincipalAsync(sourcePrincipal.Id, callerPrincipalId.Value, cancellationToken);
      }
      catch (InvalidOperationException)
      {
        return IdentityProblems.AccountNotMergeable();
      }
      catch (ConcurrencyConflictException)
      {
        return IdentityProblems.TooMuchContention();
      }

      LogMerged(Logger, sourcePrincipal.Id.Value, callerPrincipalId.Value.Value, credential.Id.Value, null);
      return new Response(moved, sourcePrincipal.Id);
    }
  }
}
