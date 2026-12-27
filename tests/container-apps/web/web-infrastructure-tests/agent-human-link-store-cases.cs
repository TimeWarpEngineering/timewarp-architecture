#region Purpose
// Exercise link snapshots, open-pair uniqueness and persisted transitions on both stores.
#endregion

namespace StoreContract_;

internal sealed class AgentHumanLinkStoreCases(IAgentHumanLinkStore agentHumanLinkStore)
{
  private readonly PrincipalId AgentPrincipalId = PrincipalId.New();
  private readonly PrincipalId HumanPrincipalId = PrincipalId.New();

  private AgentHumanLink Create() => AgentHumanLink.Create(AgentPrincipalId, HumanPrincipalId);

  private async Task<AgentHumanLink> ReadAsync(AgentHumanLinkId agentHumanLinkId) =>
    (await agentHumanLinkStore.FindAsync(agentHumanLinkId)).ShouldNotBeNull();

  public async Task Missing_link_is_absent_and_cannot_be_updated()
  {
    AgentHumanLink agentHumanLink = Create();
    await agentHumanLinkStore.RecordDelegatedUseAsync(agentHumanLink.Id, DateTimeOffset.UtcNow);
    (await agentHumanLinkStore.FindAsync(agentHumanLink.Id)).ShouldBeNull();
    (await agentHumanLinkStore.FindOpenAsync(AgentPrincipalId, HumanPrincipalId)).ShouldBeNull();
    await Should.ThrowAsync<InvalidOperationException>(() => agentHumanLinkStore.UpdateAsync(agentHumanLink));
  }

  public async Task Add_and_reads_isolate_pending_snapshots()
  {
    AgentHumanLink agentHumanLink = Create();
    await agentHumanLinkStore.AddAsync(agentHumanLink);
    agentHumanLink.Deny();
    AgentHumanLink foundAgentHumanLink = await ReadAsync(agentHumanLink.Id);
    foundAgentHumanLink.AgentHumanLinkStatus.ShouldBe(AgentHumanLinkStatus.Pending);
    foundAgentHumanLink.Approve();
    AgentHumanLink openAgentHumanLink =
      (await agentHumanLinkStore.FindOpenAsync(AgentPrincipalId, HumanPrincipalId)).ShouldNotBeNull();
    openAgentHumanLink.Id.ShouldBe(agentHumanLink.Id);
    openAgentHumanLink.Deny();
    (await agentHumanLinkStore.ListByPrincipalAsync(AgentPrincipalId)).Single().Approve();
    (await agentHumanLinkStore.ListByPrincipalAsync(HumanPrincipalId)).Single().Id.ShouldBe(agentHumanLink.Id);
    (await agentHumanLinkStore.ListByPrincipalAsync(PrincipalId.New())).ShouldBeEmpty();
    (await ReadAsync(agentHumanLink.Id)).AgentHumanLinkStatus.ShouldBe(AgentHumanLinkStatus.Pending);
  }

  public async Task Pending_blocks_duplicates_until_denied()
  {
    AgentHumanLink agentHumanLink = Create();
    await agentHumanLinkStore.AddAsync(agentHumanLink);
    await Should.ThrowAsync<InvalidOperationException>(() => agentHumanLinkStore.AddAsync(Create()));
    AgentHumanLink pendingAgentHumanLink = await ReadAsync(agentHumanLink.Id);
    pendingAgentHumanLink.Deny();
    await agentHumanLinkStore.UpdateAsync(pendingAgentHumanLink);
    AgentHumanLink deniedAgentHumanLink = await ReadAsync(agentHumanLink.Id);
    deniedAgentHumanLink.AgentHumanLinkStatus.ShouldBe(AgentHumanLinkStatus.Denied);
    deniedAgentHumanLink.DecidedAt.ShouldNotBeNull();
    await AssertReopensAsync();
  }

  public async Task Approval_persists_grant_and_revocation_releases_pair()
  {
    AgentHumanLink agentHumanLink = Create();
    await agentHumanLinkStore.AddAsync(agentHumanLink);
    AgentHumanLink pendingAgentHumanLink = await ReadAsync(agentHumanLink.Id);
    pendingAgentHumanLink.Approve();
    pendingAgentHumanLink.SetGrant(false, ["profile.read"], null, DateTimeOffset.UtcNow);
    await agentHumanLinkStore.UpdateAsync(pendingAgentHumanLink);
    pendingAgentHumanLink.ClearGrant();

    AgentHumanLink approvedAgentHumanLink =
      (await agentHumanLinkStore.FindOpenAsync(AgentPrincipalId, HumanPrincipalId)).ShouldNotBeNull();
    approvedAgentHumanLink.AgentHumanLinkStatus.ShouldBe(AgentHumanLinkStatus.Approved);
    approvedAgentHumanLink.DecidedAt.ShouldNotBeNull();
    approvedAgentHumanLink.GrantedPermissionIds.ShouldBe(["profile.read"]);
    await Should.ThrowAsync<InvalidOperationException>(() => agentHumanLinkStore.AddAsync(Create()));
    approvedAgentHumanLink.Revoke();
    await agentHumanLinkStore.UpdateAsync(approvedAgentHumanLink);
    AgentHumanLink revokedAgentHumanLink = await ReadAsync(agentHumanLink.Id);
    revokedAgentHumanLink.AgentHumanLinkStatus.ShouldBe(AgentHumanLinkStatus.Revoked);
    revokedAgentHumanLink.RevokedAt.ShouldNotBeNull();
    revokedAgentHumanLink.HasGrant.ShouldBeFalse();
    await AssertReopensAsync();
  }

  private async Task AssertReopensAsync()
  {
    (await agentHumanLinkStore.FindOpenAsync(AgentPrincipalId, HumanPrincipalId)).ShouldBeNull();
    AgentHumanLink retryAgentHumanLink = Create();
    await agentHumanLinkStore.AddAsync(retryAgentHumanLink);
    (await agentHumanLinkStore.FindOpenAsync(AgentPrincipalId, HumanPrincipalId)).ShouldNotBeNull().Id.ShouldBe(retryAgentHumanLink.Id);
  }

  public async Task Update_cannot_skip_approval_to_revoke_pending_link()
  {
    AgentHumanLink agentHumanLink = Create();
    await agentHumanLinkStore.AddAsync(agentHumanLink);
    AgentHumanLink changedAgentHumanLink = await ReadAsync(agentHumanLink.Id);
    changedAgentHumanLink.Approve();
    changedAgentHumanLink.Revoke();
    await agentHumanLinkStore.UpdateAsync(changedAgentHumanLink);
    (await ReadAsync(agentHumanLink.Id)).AgentHumanLinkStatus.ShouldBe(AgentHumanLinkStatus.Pending);
  }

  public async Task Transfer_to_an_occupied_pair_preserves_both_links()
  {
    AgentHumanLink sourceAgentHumanLink = Create();
    sourceAgentHumanLink.Approve();
    PrincipalId targetPrincipalId = PrincipalId.New();
    AgentHumanLink targetAgentHumanLink = AgentHumanLink.Create(AgentPrincipalId, targetPrincipalId);
    await agentHumanLinkStore.AddAsync(sourceAgentHumanLink);
    await agentHumanLinkStore.AddAsync(targetAgentHumanLink);

    AgentHumanLink changedAgentHumanLink = await ReadAsync(sourceAgentHumanLink.Id);
    changedAgentHumanLink.TransferTo(targetPrincipalId);
    await Should.ThrowAsync<InvalidOperationException>(() => agentHumanLinkStore.UpdateAsync(changedAgentHumanLink));

    AgentHumanLink originalAgentHumanLink = await ReadAsync(sourceAgentHumanLink.Id);
    originalAgentHumanLink.HumanPrincipalId.ShouldBe(HumanPrincipalId);
    originalAgentHumanLink.AgentHumanLinkStatus.ShouldBe(AgentHumanLinkStatus.Approved);
    AgentHumanLink existingAgentHumanLink = await ReadAsync(targetAgentHumanLink.Id);
    existingAgentHumanLink.HumanPrincipalId.ShouldBe(targetPrincipalId);
    existingAgentHumanLink.AgentHumanLinkStatus.ShouldBe(AgentHumanLinkStatus.Pending);
  }

  public async Task Transfer_and_grant_clear_preserve_latest_use()
  {
    AgentHumanLink agentHumanLink = Create();
    agentHumanLink.Approve();
    agentHumanLink.SetGrant(true, [], null, DateTimeOffset.UtcNow);
    await agentHumanLinkStore.AddAsync(agentHumanLink);
    AgentHumanLink changedAgentHumanLink = await ReadAsync(agentHumanLink.Id);
    changedAgentHumanLink.GrantsAllPermissions.ShouldBeTrue();
    changedAgentHumanLink.TransferTo(PrincipalId.New());
    changedAgentHumanLink.ClearGrant();
    await agentHumanLinkStore.UpdateAsync(changedAgentHumanLink);
    (await agentHumanLinkStore.FindOpenAsync(AgentPrincipalId, HumanPrincipalId)).ShouldBeNull();
    DateTimeOffset latest = DateTimeOffset.UnixEpoch.AddDays(1);
    await agentHumanLinkStore.RecordDelegatedUseAsync(agentHumanLink.Id, latest);
    await agentHumanLinkStore.RecordDelegatedUseAsync(agentHumanLink.Id, DateTimeOffset.UnixEpoch);
    AgentHumanLink transferredAgentHumanLink =
      (await agentHumanLinkStore.FindOpenAsync(AgentPrincipalId, changedAgentHumanLink.HumanPrincipalId)).ShouldNotBeNull();
    transferredAgentHumanLink.LastDelegatedUseAt.ShouldBe(latest);
    transferredAgentHumanLink.HasGrant.ShouldBeFalse();
  }
}
