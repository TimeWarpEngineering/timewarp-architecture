#region Purpose
// Loads whether the server can call the chat API, and whether this user may ask, for the Ask surface.
#endregion

#region Design
// Not a DefaultApiHandler: that base publishes ProblemDetailsNotification, and a signed-out 401
// must not toast. Every outcome goes through ChatReadinessProbe (task 293): the server's answer is
// Configured or NotConfigured, a 401 is Unauthenticated and anything else is Error with the status
// and detail. Before task 293 every failure became NotConfigured, which told a signed-out user to
// set a key that was already set.
// AuthenticationStateListener dispatches this at startup and on every AuthenticationState change,
// so an in-app sign-in (no page load) re-probes. It does not skip anonymous users: a mock-header
// session can be authorized on the server while the SPA principal is anonymous, so the server's
// status is the answer.
// Only a server answer carries the panel settings (task 292: RecordChats, PrivacyNotice, SupportUrl,
// CredentialLifetimeMinutes; task 347: PrivacyUrl; task 348: StarterPrompts); every failure resets
// them to the AiChatDefaults.
// SupportUrl goes through AskSupportLink.Normalize (relative path or http/https only) because the
// answer bar renders it into an href. PrivacyUrl goes through NormalizeOptional: unsafe or blank is
// null, and the notice shows no link. StarterPrompts goes through AgentChatStarterPrompts.Normalize
// again because the panel trusts state: an empty or blank server list still shows the defaults.
// Task 635: CanSetUp is copied to ChatCanSetUp. A probe refused with the AssistantOff problem is
// readiness Off: AssistantEnabled turns false and the panel closes, the same as an identity answer
// whose Enabled is false.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

using static GetAgentChatConfiguration;

partial class AgentSurfaceState
{
  public static class LoadChatConfigurationActionSet
  {
    [CommandPaletteOptOut("Page/startup data load; the owning page or shell runs it, a person never needs to.")]
    public sealed class Action : IBaseAction;

    internal sealed class Handler : ApiHandler<Action, Query, Response>
    {
      public Handler
      (
        IStore store,
        IWebServerApiService webServerApiService,
        ILogger<Handler> logger,
        IPublisher<ClientPipeline> publisher
      ) : base(store, webServerApiService, logger, publisher)
      {
      }

      protected override Task<Query?> GetRequest(Action action, CancellationToken cancellationToken) =>
        Task.FromResult<Query?>(new Query());

      protected override Task HandleSuccess(Response response, CancellationToken cancellationToken) =>
        Apply(ChatReadinessProbe.FromResponse(response), response);

      protected override Task HandleFileResponse(FileResponse fileResponse, CancellationToken cancellationToken) =>
        Apply(ChatReadinessProbe.FromFileResponse(), response: null);

      protected override Task HandleError(SharedProblemDetails sharedProblemDetails, CancellationToken cancellationToken) =>
        Apply(ChatReadinessProbe.FromProblem(sharedProblemDetails), response: null);

      private Task Apply(ChatProbeResult chatProbeResult, Response? response)
      {
        AgentSurfaceState.ChatCatalogAgentReadiness = chatProbeResult.CatalogAgentReadiness;
        AgentSurfaceState.ChatSetupCommand = chatProbeResult.SetupCommand;
        AgentSurfaceState.ChatAdminHint = chatProbeResult.AdminHint;
        AgentSurfaceState.ChatKeyHint = chatProbeResult.KeyHint;
        AgentSurfaceState.ChatModel = chatProbeResult.Model;
        AgentSurfaceState.ChatEndpoint = chatProbeResult.Endpoint;
        AgentSurfaceState.ChatManagedByHost = chatProbeResult.ManagedByHost;
        AgentSurfaceState.ChatProblem = chatProbeResult.Problem;
        AgentSurfaceState.ChatCanSetUp = chatProbeResult.CanSetUp;
        if (chatProbeResult.CatalogAgentReadiness == CatalogAgentReadiness.Off)
        {
          AgentSurfaceState.AssistantEnabled = false;
          AgentSurfaceState.IsPanelOpen = false;
          AgentSurfaceState.IsPanelExpanded = false;
        }

        if (response is null)
        {
          AgentSurfaceState.RecordChats = AiChatDefaults.RecordChats;
          AgentSurfaceState.PrivacyNotice = AiChatDefaults.PrivacyNotice;
          AgentSurfaceState.PrivacyUrl = null;
          AgentSurfaceState.SupportUrl = AiChatDefaults.SupportUrl;
          AgentSurfaceState.CredentialLifetimeMinutes = AiChatDefaults.CredentialLifetimeMinutes;
          AgentSurfaceState.StarterPrompts = AgentChatStarterPrompts.Defaults;
        }
        else
        {
          AgentSurfaceState.RecordChats = response.RecordChats;
          AgentSurfaceState.PrivacyNotice = response.PrivacyNotice;
          AgentSurfaceState.PrivacyUrl = AskSupportLink.NormalizeOptional(response.PrivacyUrl);
          AgentSurfaceState.SupportUrl = AskSupportLink.Normalize(response.SupportUrl);
          AgentSurfaceState.CredentialLifetimeMinutes = response.CredentialLifetimeMinutes > 0
            ? response.CredentialLifetimeMinutes
            : AiChatDefaults.CredentialLifetimeMinutes;
          AgentSurfaceState.StarterPrompts = AgentChatStarterPrompts.Normalize(response.StarterPrompts);
        }

        return Task.CompletedTask;
      }
    }
  }
}
