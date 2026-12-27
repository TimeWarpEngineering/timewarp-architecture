#region Purpose
// Admits one completion for the current principal and forwards it. Does not execute tools.
#endregion

#region Design
// The endpoint policy already requires a principal. The handler checks again so a miswired
// endpoint is not an open proxy to the key. A missing key returns 503 with the environment's
// setup hint and does not call the provider. BeginKeyResolution runs before that check so the
// completion reuses the same read and MissingKeyDetail sees that read's mode. Admission covers
// the upstream call only. The lease is
// disposed on every path, including cancellation.
// Task 635: while an administrator has turned the assistant off (SiteSettings.AssistantEnabled
// false) the handler answers AgentChatProblems.AssistantOff after the principal check and before
// the key is resolved, so no turn reaches a provider. A null settings read (table not migrated)
// reads as on, the default.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

using static TimeWarp.Architecture.Features.AgentChats.CompleteAgentChat;

public sealed class CompleteAgentChat
{
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IAgentChatUpstream AgentChatUpstream;
    private readonly AgentChatAdmission AgentChatAdmission;
    private readonly IHostEnvironment HostEnvironment;
    private readonly ISiteSettingsStore SiteSettingsStore;

    public Handler
    (
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IAgentChatUpstream agentChatUpstream,
      AgentChatAdmission agentChatAdmission,
      IHostEnvironment hostEnvironment,
      ISiteSettingsStore siteSettingsStore
    )
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      AgentChatUpstream = agentChatUpstream;
      AgentChatAdmission = agentChatAdmission;
      HostEnvironment = hostEnvironment;
      SiteSettingsStore = siteSettingsStore;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle
    (
      Command request,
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

      SiteSettings? siteSettings = await SiteSettingsStore.GetAsync(cancellationToken).ConfigureAwait(false);
      if (siteSettings is { AssistantEnabled: false })
      {
        return AgentChatProblems.AssistantOff();
      }

      AgentChatUpstream.BeginKeyResolution();
      if (!await AgentChatUpstream.IsConfiguredAsync(cancellationToken).ConfigureAwait(false))
      {
        return AgentChatUpstream.StorageSharedProblemDetails ?? AgentChatProblems.NotConfigured(AgentChatUpstream.MissingKeyDetail(HostEnvironment.IsDevelopment()));
      }

      using AgentChatAdmission.AdmissionLease admissionLease = await AgentChatAdmission
        .TryAdmitAsync(principalId.Value.Value.ToString("D"), cancellationToken)
        .ConfigureAwait(false);
      if (!admissionLease.Admitted)
      {
        return AgentChatProblems.TooManyRequests();
      }

      return await AgentChatUpstream.CompleteAsync(request, cancellationToken).ConfigureAwait(false);
    }
  }
}
