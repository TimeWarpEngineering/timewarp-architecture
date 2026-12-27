#region Purpose
// Jaribu wrappers for the shared role and link cases using fresh InMemory stores.
#endregion

namespace StoreContract_.InMemory;

internal class InMemoryRoleStoreContract
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<InMemoryRoleStoreContract>();

  public static Task All_cases_have_wrappers()
  {
    StoreContractCoverage.AssertCases(typeof(RoleStoreCases), typeof(InMemoryRoleStoreContract));
    return Task.CompletedTask;
  }

  public static Task NewStore_Should_HoldTheProductRolesWithSeedGrants() =>
    new RoleStoreCases(new InMemoryRoleStore()).NewStore_Should_HoldTheProductRolesWithSeedGrants();

  public static Task Reads_Should_BeSnapshotsUntilUpdate() =>
    new RoleStoreCases(new InMemoryRoleStore()).Reads_Should_BeSnapshotsUntilUpdate();

  public static Task Add_Should_RejectDuplicatesAndFindMany_Should_SkipMissing() =>
    new RoleStoreCases(new InMemoryRoleStore()).Add_Should_RejectDuplicatesAndFindMany_Should_SkipMissing();

  public static Task UpdateAndRemove_Should_RejectUnknownIds() =>
    new RoleStoreCases(new InMemoryRoleStore()).UpdateAndRemove_Should_RejectUnknownIds();

  public static Task Remove_Should_DeleteCustomRolesAndRefuseProductRoles() =>
    new RoleStoreCases(new InMemoryRoleStore()).Remove_Should_DeleteCustomRolesAndRefuseProductRoles();

  public static Task Add_and_update_round_trip_details_and_replace_children() =>
    new RoleStoreCases(new InMemoryRoleStore()).Add_and_update_round_trip_details_and_replace_children();
}

internal class InMemoryAgentHumanLinkStoreContract
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<InMemoryAgentHumanLinkStoreContract>();

  public static Task All_cases_have_wrappers()
  {
    StoreContractCoverage.AssertCases(typeof(AgentHumanLinkStoreCases), typeof(InMemoryAgentHumanLinkStoreContract));
    return Task.CompletedTask;
  }

  public static Task Missing_link_is_absent_and_cannot_be_updated() =>
    new AgentHumanLinkStoreCases(new InMemoryAgentHumanLinkStore()).Missing_link_is_absent_and_cannot_be_updated();

  public static Task Add_and_reads_isolate_pending_snapshots() =>
    new AgentHumanLinkStoreCases(new InMemoryAgentHumanLinkStore()).Add_and_reads_isolate_pending_snapshots();

  public static Task Pending_blocks_duplicates_until_denied() =>
    new AgentHumanLinkStoreCases(new InMemoryAgentHumanLinkStore()).Pending_blocks_duplicates_until_denied();

  public static Task Approval_persists_grant_and_revocation_releases_pair() =>
    new AgentHumanLinkStoreCases(new InMemoryAgentHumanLinkStore()).Approval_persists_grant_and_revocation_releases_pair();

  public static Task Update_cannot_skip_approval_to_revoke_pending_link() =>
    new AgentHumanLinkStoreCases(new InMemoryAgentHumanLinkStore()).Update_cannot_skip_approval_to_revoke_pending_link();

  public static Task Transfer_to_an_occupied_pair_preserves_both_links() =>
    new AgentHumanLinkStoreCases(new InMemoryAgentHumanLinkStore()).Transfer_to_an_occupied_pair_preserves_both_links();

  public static Task Transfer_and_grant_clear_preserve_latest_use() =>
    new AgentHumanLinkStoreCases(new InMemoryAgentHumanLinkStore()).Transfer_and_grant_clear_preserve_latest_use();
}
