#region Purpose
// Verifies a passkey assertion, consumes parked Entra claims, attaches Entra to that principal.
#endregion

#region Design
// Same decode → consume Authentication challenge → lookup → verify → IsActive order as
// CompletePasskeyAuthentication. Park is consumed only after the assertion succeeds so a failed
// ceremony does not burn the choose ticket. Attach uses link semantics (409 if the handle is
// owned elsewhere). Issues identity-session on the passkey principal.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

using static TimeWarp.Architecture.Features.Identity.CompleteEntraBootstrapExisting;

public sealed partial class CompleteEntraBootstrapExisting
{
  public class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private static readonly Action<ILogger, WebAuthnFailureReason, string, Exception?> LogVerificationFailed =
      LoggerMessage.Define<WebAuthnFailureReason, string>
      (
        LogLevel.Information,
        new EventId(1, nameof(LogVerificationFailed)),
        "Entra choose-existing passkey verification failed: {FailureReason} (rpId {RelyingPartyId})"
      );

    private readonly IPrincipalStore PrincipalStore;
    private readonly IWebAuthnChallengeStore WebAuthnChallengeStore;
    private readonly IParkedEntraClaimsStore ParkedEntraClaimsStore;
    private readonly EntraTicketProcessor EntraTicketProcessor;
    private readonly IBrowserSessionService BrowserSessionService;
    private readonly PasskeyRelyingPartySelector PasskeyRelyingPartySelector;
    private readonly IEntraChoiceTicketAccessor EntraChoiceTicketAccessor;
    private readonly ILogger<Handler> Logger;

    public Handler(
      IPrincipalStore principalStore,
      IWebAuthnChallengeStore webAuthnChallengeStore,
      IParkedEntraClaimsStore parkedEntraClaimsStore,
      EntraTicketProcessor entraTicketProcessor,
      IBrowserSessionService browserSessionService,
      PasskeyRelyingPartySelector passkeyRelyingPartySelector,
      IEntraChoiceTicketAccessor entraChoiceTicketAccessor,
      ILogger<Handler> logger)
    {
      PrincipalStore = principalStore;
      WebAuthnChallengeStore = webAuthnChallengeStore;
      ParkedEntraClaimsStore = parkedEntraClaimsStore;
      EntraTicketProcessor = entraTicketProcessor;
      BrowserSessionService = browserSessionService;
      PasskeyRelyingPartySelector = passkeyRelyingPartySelector;
      EntraChoiceTicketAccessor = entraChoiceTicketAccessor;
      Logger = logger;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(Command command, CancellationToken cancellationToken)
    {
      if (!EntraChoiceTicketAccessor.TryReadParkId(out string parkId)
        || !ParkedEntraClaimsStore.TryGet(parkId, out ParkedEntraClaims? parkedPeekParkedEntraClaims)
        || parkedPeekParkedEntraClaims is not { CallerPrincipalId: null })
      {
        return IdentityProblems.EntraChoiceExpired();
      }

      OneOf<WebAuthnRelyingParty, SharedProblemDetails> relyingPartyResult =
        PasskeyRelyingPartySelector.Select();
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
        || !WebAuthnChallengeStore.TryConsume(WebAuthnCeremonyType.Authentication, challenge))
      {
        return IdentityProblems.ChallengeInvalid("authentication");
      }

      Credential? credential = await PrincipalStore.FindCredentialByHandleAsync(CredentialType.Passkey, credentialIdBytes, cancellationToken);
      if (credential?.IsRevoked != false)
      {
        return IdentityProblems.AuthenticationFailed();
      }

      Principal? principal = await PrincipalStore.GetPrincipalAsync(credential.PrincipalId, cancellationToken);
      if (principal is null)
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

      if (!principal.IsActive)
      {
        return IdentityProblems.Quarantined();
      }

      if (!ParkedEntraClaimsStore.TryConsume(parkId, out ParkedEntraClaims? parkedEntraClaims) || parkedEntraClaims is not { CallerPrincipalId: null })
      {
        return IdentityProblems.EntraChoiceExpired();
      }

      EntraChoiceTicketAccessor.Clear();
      OneOf<PrincipalId, SharedProblemDetails> attached =
        await EntraTicketProcessor.AttachEntraToPrincipalAsync(parkedEntraClaims.EntraIdTokenClaims, principal.Id, cancellationToken);
      if (attached.IsT1)
      {
        return attached.AsT1;
      }

      await EntraTicketProcessor.FillDomainAsync(parkedEntraClaims.EntraIdTokenClaims, cancellationToken);
      await BrowserSessionService.IssueAsync(principal.Id, principal.DisplayName, cancellationToken);
      return new Response(principal.Id, parkedEntraClaims.Destination);
    }
  }
}
