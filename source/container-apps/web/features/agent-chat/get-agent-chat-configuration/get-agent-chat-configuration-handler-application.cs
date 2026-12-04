#region Purpose
// Returns whether xAI is configured. Does not call the model and does not read the key into the response.
#endregion

#region Design
// Status is unauthenticated-only plus the upstream predicate. It does not take an admission slot:
// the palette probes on every shell load, and that must not consume the completion budget.
// A missing principal is 401 even though the endpoint policy already requires one.
// The notice settings are read from XaiChatOptions per request. A blank notice falls back to
// XaiChatDefaults.PrivacyNotice and a blank PrivacyUrl is sent as null (no link). StarterPrompts
// goes through AgentChatStarterPrompts.Normalize, so an unset list sends the template defaults.
// SetupCommand is the environment's host text and does not include the Admin sentence. AdminHint
// is that sentence only when ISiteXaiApiKey.StorageAvailable is true and the mode is not Required.
// BeginKeyResolution runs before IsConfiguredAsync so ResolvedMode and the missing-key sentence
// are the mode of that read. Configured reads IsConfiguredAsync so an admin key counts without a
// restart. The model id comes from options, not Upstream.Model, because that property only sees
// the host key and the fake.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

using static TimeWarp.Architecture.Features.AgentChats.GetAgentChatConfiguration;

public sealed class GetAgentChatConfiguration
{
  public sealed class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IAgentChatUpstream AgentChatUpstream;
    private readonly IOptions<XaiChatOptions> Options;
    private readonly IHostEnvironment HostEnvironment;
    private readonly ISiteXaiApiKey KeysSiteXaiApiKey;

    public Handler
    (
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IAgentChatUpstream agentChatUpstream,
      IOptions<XaiChatOptions> options,
      IHostEnvironment hostEnvironment,
      ISiteXaiApiKey siteXaiApiKey
    )
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      AgentChatUpstream = agentChatUpstream;
      Options = options;
      HostEnvironment = hostEnvironment;
      KeysSiteXaiApiKey = siteXaiApiKey;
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
      XaiChatOptions xaiChatOptions = Options.Value;
      string? model = null;
      if (configured)
      {
        model = string.IsNullOrWhiteSpace(xaiChatOptions.Model) ? XaiChatDefaults.DefaultModel : xaiChatOptions.Model;
      }

      return new Response
      {
        Configured = configured,
        SetupCommand = XaiChatDefaults.HostSetupText(HostEnvironment.IsDevelopment()),
        AdminHint = KeysSiteXaiApiKey.StorageAvailable && AgentChatUpstream.ResolvedXaiByokMode != XaiByokMode.Required
          ? XaiChatDefaults.AdminAiSentence
          : null,
        KeyHint = configured ? null : AgentChatUpstream.MissingKeyDetail(HostEnvironment.IsDevelopment()),
        Model = model,
        RecordChats = xaiChatOptions.RecordChats,
        PrivacyNotice = string.IsNullOrWhiteSpace(xaiChatOptions.PrivacyNotice)
          ? XaiChatDefaults.PrivacyNotice
          : xaiChatOptions.PrivacyNotice.Trim(),
        PrivacyUrl = string.IsNullOrWhiteSpace(xaiChatOptions.PrivacyUrl) ? null : xaiChatOptions.PrivacyUrl.Trim(),
        SupportUrl = XaiChatDefaults.SupportUrl,
        CredentialLifetimeMinutes = XaiChatDefaults.CredentialLifetimeMinutes,
        StarterPrompts = AgentChatStarterPrompts.Normalize(xaiChatOptions.StarterPrompts)
      };
    }
  }
}
