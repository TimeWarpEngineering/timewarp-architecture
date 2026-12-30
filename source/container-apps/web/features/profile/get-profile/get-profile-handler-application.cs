#region Purpose
// Server-side handler for the GetProfile query: dual-mode anonymous mock vs store-backed profile.
#endregion

#region Design
// Task 148:
//   - Anonymous (no current principal): contract mock so demo works without sign-in (D3).
//   - Authenticated: IProfileStore Find; create-if-missing with ProfileId.From(principal Guid) and
//     ProfilePreferenceDefaults (registered or generated name / en-US / US / system, Notifications=false) (D1).
//     Concurrent create races throw on unique PK / TryAdd → re-find. Application never takes
//     PostgresDbContext (D4).
//   - Response: DisplayName ← profile.DisplayName; Email optional; Notifications from the aggregate.
//     Language/Region/Theme come from the aggregate, and a null or whitespace value is replaced
//     with ProfilePreferenceDefaults so the response the form copies always carries them.
//     That replacement is not written back.
// Task 149: Avatar is local TimeWarp.Multiavatar (MultiavatarGenerator.Generate), seeded by
// user id — no network, no HttpClient, no fallback SVG path. Not domain/EF.
// Task 150: identity comes from ICurrentPrincipalAccessor. The identity-session cookie principal
// carries only the timewarp:principal_id claim (see cookie-browser-session-service-server.cs /
// identity-session-defaults-server.cs), so a handler that looked for any other user claim fell
// through to the anonymous mock for authenticated callers. ICurrentPrincipalAccessor is the
// scheme-agnostic port that reads the claim identity-session issuance emits (see
// i-current-principal-accessor-application.cs's Design region).
// Task 409 review M2: a linked agent acting for its human reaches this anonymous route with its
// delegated bearer (HttpCurrentPrincipalAccessor reads it there). The route has no policy, so the
// handler asks CallerPermissionCheck for profile.read; outside the grant it is 403, never the
// human's data and never the demo profile.
// GetAvatarDataUri: Deterministic Multiavatar SVG data URI for the principal id. Local generation only.
// A stored avatar replaces that data URI with a root-relative URL. GetHashAsync does not load the bytes.
#endregion

namespace TimeWarp.Architecture.Features.Profiles.Application;

using static TimeWarp.Architecture.Features.Profiles.GetProfile;

public sealed class GetProfile
{
  public sealed class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IProfileStore ProfileStore;
    private readonly IProfileAvatarStore ProfileAvatarStore;
    private readonly CallerPermissionCheck CallerPermissionCheck;

    private readonly IPrincipalStore? PrincipalStore;

    public Handler(
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IProfileStore profileStore,
      IProfileAvatarStore profileAvatarStore,
      CallerPermissionCheck callerPermissionCheck,
      IPrincipalStore? principalStore = null)
    {
      PrincipalStore = principalStore;
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      ProfileStore = profileStore;
      ProfileAvatarStore = profileAvatarStore;
      CallerPermissionCheck = callerPermissionCheck;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Query request,
      CancellationToken cancellationToken)
    {
      CurrentCaller? currentCaller = await CurrentPrincipalAccessor.GetCurrentCallerAsync(cancellationToken).ConfigureAwait(false);
      if (currentCaller is null)
      {
        return GetMockResponseFactory()(request);
      }

      if (currentCaller.IsDelegated
        && !await CallerPermissionCheck.HasAsync(PermissionIds.ProfileRead, cancellationToken).ConfigureAwait(false))
      {
        return ProfileProblems.Forbidden();
      }

      PrincipalId principalId = currentCaller.SubjectPrincipalId;

      var profileId = ProfileId.From(principalId.Value);
      Profile? profile = await ProfileStore.FindAsync(profileId, cancellationToken).ConfigureAwait(false);

      if (profile is null)
      {
        string? registeredName = PrincipalStore is null ? null :
          (await PrincipalStore.GetPrincipalAsync(PrincipalId.From(profileId.Value), cancellationToken).ConfigureAwait(false))?.DisplayName;
        profile = ProfilePreferenceDefaults.Create(profileId, registeredName);

        try
        {
          await ProfileStore.AddAsync(profile, cancellationToken).ConfigureAwait(false);
        }
        catch (InvalidOperationException)
        {
          profile = await ProfileStore.FindAsync(profileId, cancellationToken).ConfigureAwait(false);
          if (profile is null)
          {
            throw new InvalidOperationException(
              $"Profile '{profileId}' create raced but re-find returned null.");
          }
        }
      }

      string? hash = await ProfileAvatarStore.GetHashAsync(profileId, cancellationToken).ConfigureAwait(false);
      string avatar;
      bool hasCustomAvatar;
      if (hash is not null)
      {
        avatar = ProfileAvatarUrls.ForHash(hash);
        hasCustomAvatar = true;
      }
      else
      {
        avatar = GetAvatarDataUri(principalId);
        hasCustomAvatar = false;
      }

      return new Response(
        displayName: profile.DisplayName,
        email: profile.Email,
        language: ProfilePreferenceDefaults.OrLanguage(profile.Language),
        region: ProfilePreferenceDefaults.OrRegion(profile.Region),
        theme: ProfilePreferenceDefaults.OrTheme(profile.Theme),
        notifications: profile.Notifications,
        avatar: avatar,
        hasCustomAvatar: hasCustomAvatar);
    }

    internal static string GetAvatarDataUri(PrincipalId principalId)
    {
      string svg = MultiavatarGenerator.Generate(principalId.Value.ToString("D"));
      string base64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(svg));
      return $"data:image/svg+xml;base64,{base64}";
    }
  }
}
