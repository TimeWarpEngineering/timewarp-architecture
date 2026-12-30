#region Purpose
// Server-side handler for UpdateProfile: create-if-missing then apply named mutations. Never a register/session gate.
#endregion

#region Design
// Task 205: progressive profile after the principal exists. Same create-if-missing defaults as
// GetProfile (ProfilePreferenceDefaults) so a first PUT on a principal with no profile row still
// succeeds (the kernel never required a profile to register or issue a session). The response
// echoes the saved row and fills a blank language, region, or theme the same way GetProfile does.
// Application takes IProfileStore, not PostgresDbContext. Identity from ICurrentPrincipalAccessor.
// Does not write TimeWarp.Identity.Principal.DisplayName — identity kernel stays credentials/trust.
#endregion

namespace TimeWarp.Architecture.Features.Profiles.Application;

using static TimeWarp.Architecture.Features.Profiles.UpdateProfile;

public sealed class UpdateProfile
{
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IProfileStore ProfileStore;

    public Handler(
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IProfileStore profileStore)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      ProfileStore = profileStore;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Command command,
      CancellationToken cancellationToken)
    {
      PrincipalId? principalId = await CurrentPrincipalAccessor.GetCurrentPrincipalIdAsync(cancellationToken).ConfigureAwait(false);
      if (principalId is null)
      {
        return ProfileProblems.Unauthenticated();
      }

      var profileId = ProfileId.From(principalId.Value.Value);
      Profile? profile = await ProfileStore.FindAsync(profileId, cancellationToken).ConfigureAwait(false);
      bool created = false;
      if (profile is null)
      {
        profile = ProfilePreferenceDefaults.Create(profileId);
        created = true;
      }

      ApplyName(profile, command.DisplayName);
      profile.SetEmail(command.Email);
      profile.SetLanguage(command.Language);
      profile.SetRegion(command.Region);
      profile.SetTheme(command.Theme);
      if (command.Notifications)
      {
        profile.EnableNotifications();
      }
      else
      {
        profile.DisableNotifications();
      }

      if (created)
      {
        try
        {
          await ProfileStore.AddAsync(profile, cancellationToken).ConfigureAwait(false);
        }
        catch (InvalidOperationException)
        {
          Profile? winnerProfile = await ProfileStore.FindAsync(profileId, cancellationToken).ConfigureAwait(false);
          if (winnerProfile is null)
          {
            throw new InvalidOperationException(
              $"Profile '{profileId}' create raced but re-find returned null.");
          }

          ApplyName(winnerProfile, command.DisplayName);
          winnerProfile.SetEmail(command.Email);
          winnerProfile.SetLanguage(command.Language);
          winnerProfile.SetRegion(command.Region);
          winnerProfile.SetTheme(command.Theme);
          if (command.Notifications)
          {
            winnerProfile.EnableNotifications();
          }
          else
          {
            winnerProfile.DisableNotifications();
          }

          await ProfileStore.UpdateAsync(winnerProfile, cancellationToken).ConfigureAwait(false);
          return ToResponse(winnerProfile);
        }
      }
      else
      {
        await ProfileStore.UpdateAsync(profile, cancellationToken).ConfigureAwait(false);
      }

      return ToResponse(profile);
    }

    private static void ApplyName(Profile profile, string? name)
    {
      if (string.IsNullOrWhiteSpace(name))
        profile.Rename(ProfilePreferenceDefaults.Generate(PrincipalId.From(profile.Id.Value)), ProfileNameSource.Generated);
      else if (name != profile.DisplayName)
        profile.Rename(name);
    }

    private static Response ToResponse(Profile profile) =>
      new(
        displayName: profile.DisplayName,
        email: profile.Email,
        language: ProfilePreferenceDefaults.OrLanguage(profile.Language),
        region: ProfilePreferenceDefaults.OrRegion(profile.Region),
        theme: ProfilePreferenceDefaults.OrTheme(profile.Theme),
        notifications: profile.Notifications);
  }
}
