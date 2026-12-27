#region Purpose
// Jaribu wrappers for the shared role and link cases using fresh Ef stores.
#endregion

namespace StoreContract_.Ef;

internal class EfRoleStoreContract
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<EfRoleStoreContract>();

  public static Task All_cases_have_wrappers()
  {
    StoreContractCoverage.AssertCases(typeof(RoleStoreCases), typeof(EfRoleStoreContract));
    return Task.CompletedTask;
  }

  private static async Task RunAsync(Func<RoleStoreCases, Task> run)
  {
    await using PostgresDbContext postgresDbContext = RoleStore_.Ef.RoleDatabase.Context(await RoleStore_.Ef.RoleDatabase.CreateAsync());
    await run(new RoleStoreCases(new EfRoleStore(postgresDbContext)));
  }

  public static Task NewStore_Should_HoldTheProductRolesWithSeedGrants() =>
    RunAsync(roleStoreCases => roleStoreCases.NewStore_Should_HoldTheProductRolesWithSeedGrants());

  public static Task Reads_Should_BeSnapshotsUntilUpdate() =>
    RunAsync(roleStoreCases => roleStoreCases.Reads_Should_BeSnapshotsUntilUpdate());

  public static Task Add_Should_RejectDuplicatesAndFindMany_Should_SkipMissing() =>
    RunAsync(roleStoreCases => roleStoreCases.Add_Should_RejectDuplicatesAndFindMany_Should_SkipMissing());

  public static Task UpdateAndRemove_Should_RejectUnknownIds() =>
    RunAsync(roleStoreCases => roleStoreCases.UpdateAndRemove_Should_RejectUnknownIds());

  public static Task Remove_Should_DeleteCustomRolesAndRefuseProductRoles() =>
    RunAsync(roleStoreCases => roleStoreCases.Remove_Should_DeleteCustomRolesAndRefuseProductRoles());

  public static Task Add_and_update_round_trip_details_and_replace_children() =>
    RunAsync(roleStoreCases => roleStoreCases.Add_and_update_round_trip_details_and_replace_children());
}

internal class EfAgentHumanLinkStoreContract
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<EfAgentHumanLinkStoreContract>();

  public static Task All_cases_have_wrappers()
  {
    StoreContractCoverage.AssertCases(typeof(AgentHumanLinkStoreCases), typeof(EfAgentHumanLinkStoreContract));
    return Task.CompletedTask;
  }

  private static async Task RunAsync(Func<AgentHumanLinkStoreCases, Task> run)
  {
    await using PostgresDbContext postgresDbContext = RoleStore_.Ef.RoleDatabase.Context(await RoleStore_.Ef.RoleDatabase.CreateAsync());
    await run(new AgentHumanLinkStoreCases(new EfAgentHumanLinkStore(postgresDbContext)));
  }

  public static Task Missing_link_is_absent_and_cannot_be_updated() =>
    RunAsync(agentHumanLinkStoreCases => agentHumanLinkStoreCases.Missing_link_is_absent_and_cannot_be_updated());

  public static Task Add_and_reads_isolate_pending_snapshots() =>
    RunAsync(agentHumanLinkStoreCases => agentHumanLinkStoreCases.Add_and_reads_isolate_pending_snapshots());

  public static Task Pending_blocks_duplicates_until_denied() =>
    RunAsync(agentHumanLinkStoreCases => agentHumanLinkStoreCases.Pending_blocks_duplicates_until_denied());

  public static Task Approval_persists_grant_and_revocation_releases_pair() =>
    RunAsync(agentHumanLinkStoreCases => agentHumanLinkStoreCases.Approval_persists_grant_and_revocation_releases_pair());

  public static Task Update_cannot_skip_approval_to_revoke_pending_link() =>
    RunAsync(agentHumanLinkStoreCases => agentHumanLinkStoreCases.Update_cannot_skip_approval_to_revoke_pending_link());

  public static Task Transfer_to_an_occupied_pair_preserves_both_links() =>
    RunAsync(agentHumanLinkStoreCases => agentHumanLinkStoreCases.Transfer_to_an_occupied_pair_preserves_both_links());

  public static Task Transfer_and_grant_clear_preserve_latest_use() =>
    RunAsync(agentHumanLinkStoreCases => agentHumanLinkStoreCases.Transfer_and_grant_clear_preserve_latest_use());
}
