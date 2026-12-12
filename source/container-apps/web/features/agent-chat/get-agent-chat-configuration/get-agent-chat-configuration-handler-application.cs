#region Purpose
// Returns whether the chat API is configured. Does not call the model and does not read the key into the response.
#endregion

#region Design
// Status is unauthenticated-only plus the upstream predicate. It does not take an admission slot:
// the palette probes on every shell load, and that must not consume the completion budget.
// A missing principal is 401 even though the endpoint policy already requires one.
// The notice settings are read from AiChatOptions per request. A blank notice falls back to
// AiChatDefaults.PrivacyNotice and a blank PrivacyUrl is sent as null (no link). StarterPrompts
// goes through AgentChatStarterPrompts.Normalize, so an unset list sends the template defaults.
// SetupCommand is the environment's host text and does not include the Admin sentence. AdminHint
// is that sentence only when ISiteChatTarget.StorageAvailable is true and the mode is not Required.
// BeginKeyResolution runs before IsConfiguredAsync so ResolvedMode and the missing-key sentence
// are the mode of that read. Configured reads IsConfiguredAsync so an admin key counts without a
// restart. The model id and endpoint are the resolved target's values, so a site or user target
// reports its own. When the upstream has none (the fake, or a stub) the model falls back to
// AI:Model or the default placeholder. The API key is never returned. ManagedByHost is true when
// the host triplet won.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

using static TimeWarp.Architecture.Features.AgentChats.GetAgentChatConfiguration;

public sealed class GetAgentChatConfiguration
{
  public sealed class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IAgentChatUpstream AgentChatUpstream;
    private readonly IOptions<AiChatOptions> Options;
    private readonly IHostEnvironment HostEnvironment;
    private readonly ISiteChatTarget KeysSiteChatTarget;

    public Handler
    (
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IAgentChatUpstream agentChatUpstream,
      IOptions<AiChatOptions> options,
      IHostEnvironment hostEnvironment,
      ISiteChatTarget siteChatTarget
    )
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      AgentChatUpstream = agentChatUpstream;
      Options = options;
      HostEnvironment = hostEnvironment;
      KeysSiteChatTarget = siteChatTarget;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle
    (
      Query request,
      CancellationToken cancellationToken
    )
    {
      PrincipalId? principalId = await CurrentPrincipalAccessor
        .GetCurrentPrincipalIdAsync(cancellationToken)
        .ConfigureAwait(false);
      if (principalId is null)
      {
        return AgentChatProblems.Unauthenticated();
      }

      AgentChatUpstream.BeginKeyResolution();
      bool configured = await AgentChatUpstream.IsConfiguredAsync(cancellationToken).ConfigureAwait(false);
      AiChatOptions aiChatOptions = Options.Value;
      ChatTarget? hostChatTarget = HostChatTarget.From(aiChatOptions);
      string? model = null;
      string? endpoint = null;
      if (configured)
      {
        model = AgentChatUpstream.ResolvedModel
          ?? hostChatTarget?.Model
          ?? (string.IsNullOrWhiteSpace(aiChatOptions.Model) ? AiChatDefaults.DefaultModel : aiChatOptions.Model);
        string? optionsEndpoint = aiChatOptions.Endpoint;
        endpoint = AgentChatUpstream.ResolvedEndpoint
          ?? hostChatTarget?.Endpoint
          ?? (string.IsNullOrWhiteSpace(optionsEndpoint) ? null : ChatTargetFields.NormalizeEndpoint(optionsEndpoint));
      }

      return new Response
      {
        Configured = configured,
        SetupCommand = AiChatDefaults.HostSetupText(HostEnvironment.IsDevelopment()),
        AdminHint = KeysSiteChatTarget.StorageAvailable && AgentChatUpstream.ResolvedAiByokMode != AiByokMode.Required
          ? AiChatDefaults.AdminAiSentence
          : null,
        KeyHint = configured ? null : AgentChatUpstream.MissingKeyDetail(HostEnvironment.IsDevelopment()),
        Model = model,
        Endpoint = endpoint,
        ManagedByHost = hostChatTarget is not null,
        RecordChats = aiChatOptions.RecordChats,
        PrivacyNotice = string.IsNullOrWhiteSpace(aiChatOptions.PrivacyNotice)
          ? AiChatDefaults.PrivacyNotice
          : aiChatOptions.PrivacyNotice.Trim(),
        PrivacyUrl = string.IsNullOrWhiteSpace(aiChatOptions.PrivacyUrl) ? null : aiChatOptions.PrivacyUrl.Trim(),
        SupportUrl = AiChatDefaults.SupportUrl,
        CredentialLifetimeMinutes = AiChatDefaults.CredentialLifetimeMinutes,
        StarterPrompts = AgentChatStarterPrompts.Normalize(aiChatOptions.StarterPrompts)
      };
    }
  }
}
