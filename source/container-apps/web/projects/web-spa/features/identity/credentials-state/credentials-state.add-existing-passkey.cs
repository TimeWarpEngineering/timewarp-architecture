#region Purpose
// AddExistingPasskey: assert a passkey from another principal and merge that account into this one.
#endregion

#region Design
// Same three-step ceremony as AddPasskey, but start/complete are merge-scoped
// (StartAddExistingPasskey / CompleteAddExistingPasskey). Outcomes go to the shell region:
// success publishes "Merged account: N credential(s) moved", API Fail publishes
// ProblemDetailsNotification, and a typed browser failure (PasskeyCeremonyFailure) routes
// through PasskeyCeremonyFailureReporting (task 551).
// CeremonyFailed is the page-facing flag; callers sequence FetchCredentials only when it is
// false. Task 230 + 247.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

using Microsoft.JSInterop;
using System.Text.Json;
using TimeWarp.Architecture.Features;
using TimeWarp.Architecture.Services;
using TimeWarp.Foundation.Types;

partial class CredentialsState
{
  public static class AddExistingPasskeyActionSet
  {
    [CatalogAction
    (
      Description = "Sign in with a passkey from another account and merge that account into this one.",
      Permissions = [PermissionIds.CredentialManageSelf],
      Visibility = ActionVisibility.Human
    )]
    [TrackAction]
    public sealed class Action : IBaseAction;

    internal sealed class Handler : BaseHandler<Action>
    {
      private readonly IWebServerApiService ApiService;
      private readonly IJSRuntime JsRuntime;
      private readonly IPublisher<ClientPipeline> Publisher;
      private readonly ILogger<Handler> Logger;

      public Handler
      (
        IStore store,
        IWebServerApiService apiService,
        IJSRuntime jsRuntime,
        IPublisher<ClientPipeline> publisher,
        ILogger<Handler> logger
      ) : base(store)
      {
        ApiService = apiService;
        JsRuntime = jsRuntime;
        Publisher = publisher;
        Logger = logger;
      }

      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        CredentialsState.CeremonyFailed = false;

        OneOf<StartAddExistingPasskey.Response, FileResponse, SharedProblemDetails> startResult =
          await ApiService.GetResponse<StartAddExistingPasskey.Response>
          (
            new StartAddExistingPasskey.Command(),
            cancellationToken
          );

        if (!startResult.IsT0)
        {
          await FailAsync(ToProblem(startResult), cancellationToken);
          return;
        }

        OneOf<string, PasskeyCeremonyFailure> assertionResult =
          await WebAuthnJsModule.GetCredentialAsync
          (
            JsRuntime,
            startResult.AsT0.OptionsJson,
            preferHybrid: false,
            cancellationToken
          );

        if (assertionResult.IsT1)
        {
          CredentialsState.CeremonyFailed = true;
          await PasskeyCeremonyFailureReporting.ReportAsync
          (
            PasskeyCeremonyKind.AddExistingPasskey,
            assertionResult.AsT1,
            Logger,
            Publisher,
            cancellationToken
          );
          return;
        }

        using var document = JsonDocument.Parse(assertionResult.AsT0);
        JsonElement root = document.RootElement;

        CompleteAddExistingPasskey.Command completeCommand = new()
        {
          CredentialId = root.GetProperty("credentialId").GetString()!,
          ClientDataJson = root.GetProperty("clientDataJson").GetString()!,
          AuthenticatorData = root.GetProperty("authenticatorData").GetString()!,
          Signature = root.GetProperty("signature").GetString()!,
          UserHandle = root.TryGetProperty("userHandle", out JsonElement userHandleElement)
            && userHandleElement.ValueKind == JsonValueKind.String
              ? userHandleElement.GetString()
              : null
        };

        OneOf<CompleteAddExistingPasskey.Response, FileResponse, SharedProblemDetails> completeResult =
          await ApiService.GetResponse<CompleteAddExistingPasskey.Response>(completeCommand, cancellationToken);

        if (!completeResult.IsT0)
        {
          await FailAsync(ToProblem(completeResult), cancellationToken);
          return;
        }

        int moved = completeResult.AsT0.CredentialsMoved;
        string title =
          moved == 1
            ? "Merged account: 1 credential moved"
            : $"Merged account: {moved} credential(s) moved";
        await Publisher.Publish(new OutcomeNotification(MessageBarIntent.Success, title), cancellationToken);
      }

      private async Task FailAsync(SharedProblemDetails problem, CancellationToken cancellationToken)
      {
        CredentialsState.CeremonyFailed = true;
        await Publisher.Publish(new ProblemDetailsNotification(problem), cancellationToken);
      }

      private static SharedProblemDetails ToProblem<TResponse>
      (
        OneOf<TResponse, FileResponse, SharedProblemDetails> result
      )
        where TResponse : class =>
        result.IsT2
          ? result.AsT2
          : new SharedProblemDetails
          {
            Status = 500,
            Title = "Unexpected response",
            Detail = "An unexpected response was received from the identity service."
          };
    }
  }
}
