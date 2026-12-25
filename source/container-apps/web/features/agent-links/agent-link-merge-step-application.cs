#region Purpose
// Freeze pre-merge delegation and move the winning open link for each agent.
#endregion

#region Design
// Run before role union. Close duplicates before moving a winner to respect open-pair uniqueness.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks.Application;

public sealed class AgentLinkMergeStep(
  IAgentHumanLinkStore agentHumanLinkStore,
  IEffectiveRolesResolver effectiveRolesResolver,
  IRolePermissionStore rolePermissionStore) : IAccountMergeStep
{
  public bool RequiresOriginalRoles => true;

  public async Task ApplyAsync(MergeRequest mergeRequest, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(mergeRequest);
    List<AgentHumanLink> open = [];
    foreach (PrincipalId principalId in new[] { mergeRequest.SourcePrincipalId, mergeRequest.TargetPrincipalId })
    {
      IReadOnlyList<AgentHumanLink> links = await agentHumanLinkStore.ListByPrincipalAsync(principalId, cancellationToken).ConfigureAwait(false);
      open.AddRange(links.Where(agentHumanLink => agentHumanLink.HumanPrincipalId == principalId
        && agentHumanLink.AgentHumanLinkStatus is AgentHumanLinkStatus.Pending or AgentHumanLinkStatus.Approved));
    }

    foreach (IGrouping<PrincipalId, AgentHumanLink> linkGrouping in open.GroupBy(agentHumanLink => agentHumanLink.AgentPrincipalId))
    {
      AgentHumanLink winningAgentHumanLink = linkGrouping
        .OrderByDescending(agentHumanLink => agentHumanLink.AgentHumanLinkStatus == AgentHumanLinkStatus.Approved)
        .ThenByDescending(agentHumanLink => agentHumanLink.HumanPrincipalId == mergeRequest.TargetPrincipalId).First();
      foreach (AgentHumanLink otherAgentHumanLink in linkGrouping.Where(agentHumanLink => agentHumanLink != winningAgentHumanLink))
      {
        if (otherAgentHumanLink.AgentHumanLinkStatus == AgentHumanLinkStatus.Approved) otherAgentHumanLink.Revoke();
        else otherAgentHumanLink.Deny();
        await agentHumanLinkStore.UpdateAsync(otherAgentHumanLink, cancellationToken).ConfigureAwait(false);
      }

      if (winningAgentHumanLink.HasGrant)
      {
        IReadOnlyList<RoleId> roles = await effectiveRolesResolver.GetEffectiveRoleIdsAsync(
          winningAgentHumanLink.HumanPrincipalId, cancellationToken).ConfigureAwait(false);
        HashSet<string> permissions = new(StringComparer.Ordinal);
        foreach (RoleId roleId in roles)
        {
          permissions.UnionWith(await rolePermissionStore.GetPermissionIdsForRoleAsync(roleId, cancellationToken).ConfigureAwait(false));
        }

        IReadOnlyList<string> granted = DelegationRules.Effective([.. permissions],
          winningAgentHumanLink.GrantsAllPermissions, [.. winningAgentHumanLink.GrantedPermissionIds]);
        winningAgentHumanLink.SetGrant(false, granted, winningAgentHumanLink.GrantExpiresAt, DateTimeOffset.MinValue);
      }

      winningAgentHumanLink.TransferTo(mergeRequest.TargetPrincipalId);
      await agentHumanLinkStore.UpdateAsync(winningAgentHumanLink, cancellationToken).ConfigureAwait(false);
    }
  }
}
