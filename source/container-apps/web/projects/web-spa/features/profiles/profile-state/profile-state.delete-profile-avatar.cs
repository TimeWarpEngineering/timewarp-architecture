#region Purpose
// DeleteProfileAvatarActionSet: removes the stored avatar and restores the generated picture.
#endregion

#region Design
// Same snapshot replacement as upload. Not on the command palette: the reset button on the
// profile page is the caller. TrackAction joins the page busy flag.
#endregion

namespace TimeWarp.Architecture.Features.Profiles;

using static DeleteProfileAvatar;

partial class ProfileState
{
  public static class DeleteProfileAvatarActionSet
  {
    [TrackAction]
    [CommandPaletteOptOut("Resets the avatar from the profile page button.")]
    public sealed class Action : IBaseAction;

    internal sealed class Handler
    (
      IStore store,
      IWebServerApiService webServerApiService,
      ILogger<Handler> logger,
      IPublisher<ClientPipeline> publisher
    ) : DefaultApiHandler<Action, Command, Response>(store, webServerApiService, logger, publisher)
    {
      protected override Task<Command?> GetRequest(Action action, CancellationToken cancellationToken)
      {
        _ = action;
        _ = cancellationToken;
        ProfileState.AvatarError = null;
        return Task.FromResult<Command?>(new Command());
      }

      protected override Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        GetProfile.Response? profileResponse = ProfileState.ProfileResponse;
        if (profileResponse is null)
        {
          ProfileState.AvatarError = "Profile is not loaded yet.";
          return Task.CompletedTask;
        }

        ProfileState.AvatarError = null;
        ProfileState.ProfileResponse = new GetProfile.Response(
          profileResponse.DisplayName,
          profileResponse.Email,
          profileResponse.Language,
          profileResponse.Region,
          profileResponse.Theme,
          profileResponse.Notifications,
          response.Avatar,
          response.HasCustomAvatar);
        return Task.CompletedTask;
      }

      protected override async Task HandleError(SharedProblemDetails sharedProblemDetails, CancellationToken cancellationToken)
      {
        ProfileState.AvatarError = sharedProblemDetails.Detail ?? sharedProblemDetails.Title;
        await base.HandleError(sharedProblemDetails, cancellationToken);
      }
    }
  }
}
