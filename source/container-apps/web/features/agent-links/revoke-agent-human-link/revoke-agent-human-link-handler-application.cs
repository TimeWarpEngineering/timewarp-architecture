#region Purpose
// Server-side handler: the linked human revokes an approved agent link, and optionally the agent's
// keys.
#endregion

#region Design
// Task 603. Caller checks mirror ApproveAgentHumanLink: no principal -> 401, not a human -> 403,
// unknown link -> 404, a different human's link -> 403, a link that is not Approved -> 409.
// Key-revoke rule (the decision the task asked to record): RevokeAgentKeys is allowed only when no
// OTHER human holds an Approved link to the same agent. A person who is the agent's only approved
// human can stop it outright; an agent approved by two people cannot be cut off by one of them,
// and that caller gets 409 AgentSharedWithOtherHumans with nothing changed (the link stays
// Approved). Pending, Denied and Revoked links from other humans do not count: they grant nothing.
// The other person can revoke their own link first, after which either may stop the agent; an
// administrator can always act through the admin principal tools.
// Order: rule check, then the agent's keys, then the link. Keys go first so a failure part-way
// leaves the link Approved and the same call can be retried; revoking the link first would turn a
// retry into 409 NotRevocable with keys still live. Each key revoke is a bounded optimistic retry
// (same shape as RevokeCredential.Handler): a key a concurrent writer already revoked counts as
// done, and sustained contention returns 409 TooMuchContention.
// Only CredentialType.AgentKey rows are revoked. RevokeCredential's last-credential guard does not
// apply: that guard stops an owner locking THEMSELVES out, and locking the agent out is the point.
// Outstanding bearer tokens end because AgentTokenAuthenticationHandler rejects a token whose
// issuing credential is revoked; this handler does not touch IAgentTokenStore.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks.Application;

using static TimeWarp.Architecture.Features.AgentLinks.RevokeAgentHumanLink;

public sealed class RevokeAgentHumanLink
{
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private const int MaxAttempts = 3;

    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IPrincipalStore PrincipalStore;
    private readonly IAgentHumanLinkStore AgentHumanLinkStore;

    public Handler(
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IPrincipalStore principalStore,
      IAgentHumanLinkStore agentHumanLinkStore)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      PrincipalStore = principalStore;
      AgentHumanLinkStore = agentHumanLinkStore;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Command command,
      CancellationToken cancellationToken)
    {
      PrincipalId? callerPrincipalId = await CurrentPrincipalAccessor.GetCurrentPrincipalIdAsync(cancellationToken).ConfigureAwait(false);
      if (callerPrincipalId is null)
      {
        return AgentLinkProblems.Unauthenticated();
      }

      Principal? callerPrincipal = await PrincipalStore.GetPrincipalAsync(callerPrincipalId.Value, cancellationToken).ConfigureAwait(false);
      if (callerPrincipal is null || callerPrincipal.PrincipalKind != PrincipalKind.Human)
      {
        return AgentLinkProblems.Forbidden("Only a human principal can revoke a link.");
      }

      AgentHumanLink? agentHumanLink = await AgentHumanLinkStore.FindAsync(command.AgentHumanLinkId, cancellationToken).ConfigureAwait(false);
      if (agentHumanLink is null)
      {
        return AgentLinkProblems.NotFound();
      }

      if (agentHumanLink.HumanPrincipalId != callerPrincipalId.Value)
      {
        return AgentLinkProblems.Forbidden("This link belongs to a different human.");
      }

      if (agentHumanLink.AgentHumanLinkStatus != AgentHumanLinkStatus.Approved)
      {
        return AgentLinkProblems.NotRevocable();
      }

      int revokedAgentKeyCount = 0;
      if (command.RevokeAgentKeys)
      {
        IReadOnlyList<AgentHumanLink> agentLinks = await AgentHumanLinkStore
          .ListByPrincipalAsync(agentHumanLink.AgentPrincipalId, cancellationToken)
          .ConfigureAwait(false);
        bool sharedWithOtherHuman = agentLinks.Any(linkAgentHumanLink =>
          linkAgentHumanLink.AgentPrincipalId == agentHumanLink.AgentPrincipalId
          && linkAgentHumanLink.HumanPrincipalId != callerPrincipalId.Value
          && linkAgentHumanLink.AgentHumanLinkStatus == AgentHumanLinkStatus.Approved);
        if (sharedWithOtherHuman)
        {
          return AgentLinkProblems.AgentSharedWithOtherHumans();
        }

        OneOf<int, SharedProblemDetails> revokedKeys =
          await RevokeAgentKeysAsync(agentHumanLink.AgentPrincipalId, cancellationToken).ConfigureAwait(false);
        if (revokedKeys.TryPickT1(out SharedProblemDetails? sharedProblemDetails, out revokedAgentKeyCount))
        {
          return sharedProblemDetails;
        }
      }

      agentHumanLink.Revoke();
      await AgentHumanLinkStore.UpdateAsync(agentHumanLink, cancellationToken).ConfigureAwait(false);
      return new Response(agentHumanLink.Id, agentHumanLink.AgentHumanLinkStatus.ToString(), revokedAgentKeyCount);
    }

    private async Task<OneOf<int, SharedProblemDetails>> RevokeAgentKeysAsync(
      PrincipalId agentPrincipalId,
      CancellationToken cancellationToken)
    {
      IReadOnlyList<Credential> activeCredentials = await PrincipalStore
        .ListCredentialsAsync(agentPrincipalId, includeRevoked: false, cancellationToken)
        .ConfigureAwait(false);

      int revokedAgentKeyCount = 0;
      foreach (Credential activeCredential in activeCredentials.Where(credential => credential.CredentialType == CredentialType.AgentKey))
      {
        bool settled = false;
        for (int attempt = 0; attempt < MaxAttempts && !settled; attempt++)
        {
          Credential? credential = await PrincipalStore.GetCredentialAsync(activeCredential.Id, cancellationToken).ConfigureAwait(false);
          if (credential?.IsRevoked != false)
          {
            settled = true;
            continue;
          }

          credential.Revoke();
          try
          {
            await PrincipalStore.UpdateCredentialAsync(credential, cancellationToken).ConfigureAwait(false);
            revokedAgentKeyCount++;
            settled = true;
          }
          catch (ConcurrencyConflictException)
          {
          }
        }

        if (!settled)
        {
          return AgentLinkProblems.TooMuchContention();
        }
      }

      return revokedAgentKeyCount;
    }
  }
}
