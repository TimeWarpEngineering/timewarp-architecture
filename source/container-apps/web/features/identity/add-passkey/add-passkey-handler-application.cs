#region Purpose
// Server-side handler for the AddPasskey command: verifies the browser's attestation response and
// attaches a new Credential to the CALLER's EXISTING principal (never mints a new one).
#endregion

#region Design
// Auth first (ICurrentPrincipalAccessor) before RP select and before PasskeyRegistrationCeremony —
// an unauthenticated caller must never burn a challenge. RP select next (task 104-031) so a
// disallowed host never burns a challenge either. Ceremony preamble (decode → consume → verify →
// handle-exists) lives in PasskeyRegistrationCeremony; ordering rationale is owned there.
// Differs from CompletePasskeyRegistration: principal id comes from the authenticated caller
// (never Principal.Create), and there is no BrowserSessionService.IssueAsync — the caller already
// HAS a session; minting a new one would silently replace the session's identity claim.
// The orphan-Principal residual on CompletePasskeyRegistration does NOT apply here: this handler
// never calls AddPrincipalAsync, so a lost same-handle race has nothing left over to compensate —
// the InvalidOperationException catch maps straight to 409.
// Response 409 does not disclose whether a colliding passkey belongs to the caller's principal or
// someone else's. Zero Update* calls (Add* only) — no concurrency retry loop.
// Round-1 M5: same WebAuthnCeremonyType.Registration as Complete/Start (see ceremony Design).
// Task 248-001: Label is ALWAYS the AAGUID provider name (materials.ProviderLabel); the caller's
// Nickname is stored separately; RegisteredWith is resolved from the command's browser hints plus
// IRequestUserAgentAccessor (raw UA never stored — see RegistrationContext's Design region).
// Task 253: the ceremony must have been started with StartPasskeyRegistration.ForCurrentAccount, so
// the WebAuthn user name the authenticator stored is the caller's own "TimeWarp account ·
// <fingerprint>". A challenge carrying a PendingPrincipalId was issued for a NEW account — its name
// describes a principal that will never exist — so it is refused with the same uniform 400
// ChallengeInvalid Complete uses for the mirror case, before any credential is written (the
// challenge is already consumed). The pending id is never used as the attach target: that is always
// the caller.
// Handle: Select the RP ID before touching any ceremony state — a disallowed host never burns a
// challenge. Runs after the auth guard so an unauthenticated caller still 401s first (preserving
// the auth-first invariant this handler's Design region relies on).
// PasskeyAudience: under AdministratorsOnly a non-administrator gets 403 PasskeyAdministratorsOnly
// (PasskeyAudiencePolicy.AddPasskeyProblemAsync) right after the caller is known, before any
// ceremony state is touched.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

using static TimeWarp.Architecture.Features.Identity.AddPasskey;

public sealed partial class AddPasskey
{
  public class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly IPrincipalStore PrincipalStore;
    private readonly IWebAuthnChallengeStore WebAuthnChallengeStore;
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly PasskeyRelyingPartySelector PasskeyRelyingPartySelector;
    private readonly IRequestUserAgentAccessor RequestUserAgentAccessor;
    private readonly ISiteSettingsStore SiteSettingsStore;
    private readonly IPermissionEvaluator PermissionEvaluator;

    public Handler
    (
      IPrincipalStore principalStore,
      IWebAuthnChallengeStore webAuthnChallengeStore,
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      PasskeyRelyingPartySelector passkeyRelyingPartySelector,
      IRequestUserAgentAccessor requestUserAgentAccessor,
      ISiteSettingsStore siteSettingsStore,
      IPermissionEvaluator permissionEvaluator
    )
    {
      SiteSettingsStore = siteSettingsStore;
      PermissionEvaluator = permissionEvaluator;
      PrincipalStore = principalStore;
      WebAuthnChallengeStore = webAuthnChallengeStore;
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      PasskeyRelyingPartySelector = passkeyRelyingPartySelector;
      RequestUserAgentAccessor = requestUserAgentAccessor;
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
        PasskeyRelyingPartySelector.Select();
      if (relyingPartyResult.IsT1)
      {
        return relyingPartyResult.AsT1;
      }

      WebAuthnRelyingParty webAuthnRelyingParty = relyingPartyResult.AsT0;

      OneOf<PasskeyRegistrationCeremony.Materials, SharedProblemDetails> ceremonyResult =
        await PasskeyRegistrationCeremony.TryCompleteAsync(
          command.CredentialId,
          command.ClientDataJson,
          command.AttestationObject,
          webAuthnRelyingParty,
          WebAuthnChallengeStore,
          PrincipalStore,
          cancellationToken);
      if (ceremonyResult.IsT1)
      {
        return ceremonyResult.AsT1;
      }

      PasskeyRegistrationCeremony.Materials materials = ceremonyResult.AsT0;

      if (materials.PendingPrincipalId is not null)
      {
        return IdentityProblems.ChallengeInvalid("registration");
      }

      RegisteredWith registeredWith =
        RegistrationContext.Resolve(command.AuthenticatorAttachment, command.Transports, RequestUserAgentAccessor.GetUserAgent());
      var credential = Credential.Create(
        callerPrincipalId.Value,
        CredentialType.Passkey,
        materials.CredentialId,
        materials.CosePublicKey,
        materials.ProviderLabel,
        command.Nickname,
        registeredWith);
      try
      {
        await PrincipalStore.AddCredentialAsync(credential, cancellationToken);
      }
      catch (InvalidOperationException)
      {
        if ((await PrincipalStore.GetPrincipalAsync(credential.PrincipalId, cancellationToken).ConfigureAwait(false))?.MergedIntoPrincipalId is not null)
        {
          return IdentityProblems.AccountNotMergeable();
        }

        return IdentityProblems.CredentialAlreadyRegistered("passkey");
      }

      return new Response(credential.Id, materials.ProviderLabel);
    }
  }
}
