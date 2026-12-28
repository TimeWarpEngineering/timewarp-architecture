#region Purpose
// FetchOfferedSignInMethods: read the server's offered sign-in methods for the login card and the shell gate.
#endregion

#region Design
// OfferedMethods starts null. A successful read stores the list (possibly empty). A failure leaves
// it null and sets OfferedMethodsFailed so the card can say the read failed, and the
// required-passkey gate does not block. A successful read also stores PasskeyAudience so the
// login card can hide create-account and the passkey button. The server remains the authority:
// passkey ceremonies 403 when Passkey is not listed, new-account registration 403s unless the
// audience is Anyone, passkey sign-in 403s for a non-administrator under AdministratorsOnly, and
// the Entra challenge 404s when Microsoft365 is not listed.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

partial class SignInState
{
  public static class FetchOfferedSignInMethodsActionSet
  {
    [CommandPaletteOptOut("Page/startup data load; the owning page or shell runs it, a person never needs to.")]
    public sealed class Action : IBaseAction;

    internal sealed class Handler(IStore store, IWebServerApiService webServerApiService) : BaseHandler<Action>(store)
    {
      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        GetSignInMethods.Response? response = await LoadAsync(cancellationToken);
        SignInState.OfferedMethodList = response is null ? null : [.. response.Methods];
        SignInState.OfferedMethodsFailed = response is null;
        SignInState.DirectorySyncAvailable = response?.DirectorySyncAvailable == true;
        if (response is not null)
        {
          SignInState.PasskeyAudience = response.PasskeyAudience;
        }
      }

      private async Task<GetSignInMethods.Response?> LoadAsync(CancellationToken cancellationToken)
      {
        try
        {
          OneOf<GetSignInMethods.Response, FileResponse, SharedProblemDetails> result =
            await webServerApiService.GetResponse<GetSignInMethods.Response>(
              new GetSignInMethods.Query(),
              cancellationToken);
          return result.TryPickT0(out GetSignInMethods.Response response, out _)
            ? response
            : null;
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
          return null;
        }
      }
    }
  }
}
