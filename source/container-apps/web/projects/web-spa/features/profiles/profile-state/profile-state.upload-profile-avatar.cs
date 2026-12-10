#region Purpose
// UploadProfileAvatarActionSet: sends a validated image and stores the returned avatar URL.
#endregion

#region Design
// The page checks the bytes first. GetRequest checks them again and skips the call when they
// fail, leaving AvatarError for the page. The action is not on the command palette: the file
// bytes are a browser concern. TrackAction drives the page busy flag. Success replaces Avatar
// and HasCustomAvatar on the current snapshot so the profile page and the shell card update
// together.
#endregion

namespace TimeWarp.Architecture.Features.Profiles;

using static UploadProfileAvatar;

partial class ProfileState
{
  public static class UploadProfileAvatarActionSet
  {
    [TrackAction]
    [CommandPaletteOptOut("Uploads the image the profile page already chose. The bytes are not a palette argument.")]
    public sealed class Action : IBaseAction
    {
      public byte[] Content { get; }

      public Action(byte[] content)
      {
        Content = content ?? throw new ArgumentNullException(nameof(content));
      }
    }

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
        OneOf<ProfileAvatarVerdict, ProfileAvatarFailure> inspected = ProfileAvatarValidator.Inspect(action.Content);
        if (inspected.TryPickT1(out ProfileAvatarFailure profileAvatarFailure, out ProfileAvatarVerdict profileAvatarVerdict))
        {
          ProfileState.AvatarError = profileAvatarFailure.Detail;
          return Task.FromResult<Command?>(null);
        }

        ProfileState.AvatarError = null;
        return Task.FromResult<Command?>(new Command
        {
          FileName = "avatar",
          ContentType = profileAvatarVerdict.ContentType,
          ContentStream = new MemoryStream(action.Content),
        });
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
