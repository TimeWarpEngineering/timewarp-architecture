#region Purpose
// In-memory fixture for the shared IPrincipalStore contract.
#endregion

#region Design
// Jaribu discovers only public static methods on the registered type, so each leaf re-exports
// a base instance case as a static wrapper. The cast to the base avoids CS0176 when that static
// hides the inherited instance name. Abstract bases stay instance-shaped. The shared suite lives
// in timewarp-testing; both fixtures re-export the wrappers.
#endregion

namespace PrincipalStoreContract_.InMemory;

file sealed class InMemoryPrincipalStoreFactory : IPrincipalStoreFactory
{
  public IPrincipalStore CreateStore() => new InMemoryPrincipalStore();
}

file static class Fixture
{
  public static readonly IPrincipalStoreFactory PrincipalStoreFactory = new InMemoryPrincipalStoreFactory();
}

internal class Principals : PrincipalStoreContract_.Principals
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Principals>();

  protected override IPrincipalStoreFactory PrincipalStoreFactory => Fixture.PrincipalStoreFactory;

  public static new Task Add_and_get_round_trips() =>
    ((PrincipalStoreContract_.Principals)new Principals()).Add_and_get_round_trips();

  public static new Task Duplicate_principal_id_fails() =>
    ((PrincipalStoreContract_.Principals)new Principals()).Duplicate_principal_id_fails();

  public static new Task Update_persists_display_name_and_tier() =>
    ((PrincipalStoreContract_.Principals)new Principals()).Update_persists_display_name_and_tier();

  public static new Task Update_missing_principal_fails() =>
    ((PrincipalStoreContract_.Principals)new Principals()).Update_missing_principal_fails();

  public static new Task List_principals_returns_snapshots_ordered_by_created_at() =>
    ((PrincipalStoreContract_.Principals)new Principals()).List_principals_returns_snapshots_ordered_by_created_at();

  public static new Task List_principals_empty_store_returns_empty() =>
    ((PrincipalStoreContract_.Principals)new Principals()).List_principals_empty_store_returns_empty();
}

internal class Credentials : PrincipalStoreContract_.Credentials
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Credentials>();

  protected override IPrincipalStoreFactory PrincipalStoreFactory => Fixture.PrincipalStoreFactory;

  public static new Task First_credential_promotes_provisional_to_keyed() =>
    ((PrincipalStoreContract_.Credentials)new Credentials()).First_credential_promotes_provisional_to_keyed();

  public static new Task First_credential_promotes_to_keyed_even_when_quarantined() =>
    ((PrincipalStoreContract_.Credentials)new Credentials()).First_credential_promotes_to_keyed_even_when_quarantined();

  public static new Task Multi_credential_per_principal_is_allowed() =>
    ((PrincipalStoreContract_.Credentials)new Credentials()).Multi_credential_per_principal_is_allowed();

  public static new Task Find_by_handle_returns_match() =>
    ((PrincipalStoreContract_.Credentials)new Credentials()).Find_by_handle_returns_match();

  public static new Task Find_by_handle_returns_revoked_credential() =>
    ((PrincipalStoreContract_.Credentials)new Credentials()).Find_by_handle_returns_revoked_credential();

  public static new Task Duplicate_type_and_handle_fails() =>
    ((PrincipalStoreContract_.Credentials)new Credentials()).Duplicate_type_and_handle_fails();

  public static new Task Same_handle_different_type_is_allowed() =>
    ((PrincipalStoreContract_.Credentials)new Credentials()).Same_handle_different_type_is_allowed();

  public static new Task Missing_principal_fails_credential_add() =>
    ((PrincipalStoreContract_.Credentials)new Credentials()).Missing_principal_fails_credential_add();

  public static new Task List_excludes_revoked_by_default() =>
    ((PrincipalStoreContract_.Credentials)new Credentials()).List_excludes_revoked_by_default();

  public static new Task Get_credential_by_id() =>
    ((PrincipalStoreContract_.Credentials)new Credentials()).Get_credential_by_id();

  public static new Task Nickname_and_registered_with_round_trip_through_update() =>
    ((PrincipalStoreContract_.Credentials)new Credentials()).Nickname_and_registered_with_round_trip_through_update();

  public static new Task Update_missing_credential_fails() =>
    ((PrincipalStoreContract_.Credentials)new Credentials()).Update_missing_credential_fails();

  public static new Task Update_rejects_PrincipalId_reparent() =>
    ((PrincipalStoreContract_.Credentials)new Credentials()).Update_rejects_PrincipalId_reparent();

  public static new Task Lists_in_ascending_CreatedAt_order() =>
    ((PrincipalStoreContract_.Credentials)new Credentials()).Lists_in_ascending_CreatedAt_order();
}

internal class SnapshotSemantics : PrincipalStoreContract_.SnapshotSemantics
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SnapshotSemantics>();

  protected override IPrincipalStoreFactory PrincipalStoreFactory => Fixture.PrincipalStoreFactory;

  public static new Task Get_twice_returns_distinct_but_equal_instances() =>
    ((PrincipalStoreContract_.SnapshotSemantics)new SnapshotSemantics()).Get_twice_returns_distinct_but_equal_instances();

  public static new Task Mutating_a_snapshot_is_invisible_until_update() =>
    ((PrincipalStoreContract_.SnapshotSemantics)new SnapshotSemantics()).Mutating_a_snapshot_is_invisible_until_update();

  public static new Task Credential_byte_arrays_are_independent_across_snapshots() =>
    ((PrincipalStoreContract_.SnapshotSemantics)new SnapshotSemantics()).Credential_byte_arrays_are_independent_across_snapshots();

  public static new Task Version_is_zero_after_create_and_one_after_update() =>
    ((PrincipalStoreContract_.SnapshotSemantics)new SnapshotSemantics()).Version_is_zero_after_create_and_one_after_update();
}

internal class AddPersistsVersionAsIs : PrincipalStoreContract_.AddPersistsVersionAsIs
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AddPersistsVersionAsIs>();

  protected override IPrincipalStoreFactory PrincipalStoreFactory => Fixture.PrincipalStoreFactory;

  public static new Task Add_of_nonzero_version_snapshot_persists_that_version() =>
    ((PrincipalStoreContract_.AddPersistsVersionAsIs)new AddPersistsVersionAsIs()).Add_of_nonzero_version_snapshot_persists_that_version();
}

internal class StalePrincipalUpdate : PrincipalStoreContract_.StalePrincipalUpdate
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<StalePrincipalUpdate>();

  protected override IPrincipalStoreFactory PrincipalStoreFactory => Fixture.PrincipalStoreFactory;

  public static new Task Conflicting_update_throws_with_expected_and_actual_versions() =>
    ((PrincipalStoreContract_.StalePrincipalUpdate)new StalePrincipalUpdate()).Conflicting_update_throws_with_expected_and_actual_versions();

  public static new Task Retry_after_reGet_succeeds() =>
    ((PrincipalStoreContract_.StalePrincipalUpdate)new StalePrincipalUpdate()).Retry_after_reGet_succeeds();
}

internal class CallerAheadConflict : PrincipalStoreContract_.CallerAheadConflict
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CallerAheadConflict>();

  protected override IPrincipalStoreFactory PrincipalStoreFactory => Fixture.PrincipalStoreFactory;

  public static new Task Ahead_of_store_throws_with_expected_greater_than_actual() =>
    ((PrincipalStoreContract_.CallerAheadConflict)new CallerAheadConflict()).Ahead_of_store_throws_with_expected_greater_than_actual();
}

internal class RevokeResurrectionRace : PrincipalStoreContract_.RevokeResurrectionRace
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<RevokeResurrectionRace>();

  protected override IPrincipalStoreFactory PrincipalStoreFactory => Fixture.PrincipalStoreFactory;

  public static new Task Stale_update_after_revoke_throws_and_store_stays_revoked() =>
    ((PrincipalStoreContract_.RevokeResurrectionRace)new RevokeResurrectionRace()).Stale_update_after_revoke_throws_and_store_stays_revoked();
}

internal class QuarantineLossRace : PrincipalStoreContract_.QuarantineLossRace
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<QuarantineLossRace>();

  protected override IPrincipalStoreFactory PrincipalStoreFactory => Fixture.PrincipalStoreFactory;

  public static new Task Stale_update_throws_and_store_stays_quarantined() =>
    ((PrincipalStoreContract_.QuarantineLossRace)new QuarantineLossRace()).Stale_update_throws_and_store_stays_quarantined();
}

internal class TierDemotionRace : PrincipalStoreContract_.TierDemotionRace
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<TierDemotionRace>();

  protected override IPrincipalStoreFactory PrincipalStoreFactory => Fixture.PrincipalStoreFactory;

  public static new Task Stale_update_throws_and_store_stays_at_promoted_tier() =>
    ((PrincipalStoreContract_.TierDemotionRace)new TierDemotionRace()).Stale_update_throws_and_store_stays_at_promoted_tier();
}

internal class AttachBumpsPrincipalVersion : PrincipalStoreContract_.AttachBumpsPrincipalVersion
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AttachBumpsPrincipalVersion>();

  protected override IPrincipalStoreFactory PrincipalStoreFactory => Fixture.PrincipalStoreFactory;

  public static new Task Pre_attach_snapshot_update_conflicts_after_first_credential() =>
    ((PrincipalStoreContract_.AttachBumpsPrincipalVersion)new AttachBumpsPrincipalVersion()).Pre_attach_snapshot_update_conflicts_after_first_credential();

  public static new Task Second_credential_add_does_not_bump_version_again() =>
    ((PrincipalStoreContract_.AttachBumpsPrincipalVersion)new AttachBumpsPrincipalVersion()).Second_credential_add_does_not_bump_version_again();
}

internal class CallerInstanceNotAdvanced : PrincipalStoreContract_.CallerInstanceNotAdvanced
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CallerInstanceNotAdvanced>();

  protected override IPrincipalStoreFactory PrincipalStoreFactory => Fixture.PrincipalStoreFactory;

  public static new Task Version_unchanged_on_callers_instance_after_successful_update() =>
    ((PrincipalStoreContract_.CallerInstanceNotAdvanced)new CallerInstanceNotAdvanced()).Version_unchanged_on_callers_instance_after_successful_update();

  public static new Task Second_update_with_same_instance_throws() =>
    ((PrincipalStoreContract_.CallerInstanceNotAdvanced)new CallerInstanceNotAdvanced()).Second_update_with_same_instance_throws();
}

internal class Merge : PrincipalStoreContract_.Merge
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Merge>();

  protected override IPrincipalStoreFactory PrincipalStoreFactory => Fixture.PrincipalStoreFactory;

  public static async Task Overlapping_add_is_moved_or_refused()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal sourcePrincipal = Principal.Create(PrincipalKind.Human);
    Principal targetPrincipal = Principal.Create(PrincipalKind.Human);
    await inMemoryPrincipalStore.AddPrincipalAsync(sourcePrincipal);
    await inMemoryPrincipalStore.AddPrincipalAsync(targetPrincipal);
    Credential credential = Credential.Create(sourcePrincipal.Id, CredentialType.Passkey, [1], [2]);
    TaskCompletionSource startTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    async Task AddAsync()
    {
      await startTaskCompletionSource.Task;
      try
      {
        await inMemoryPrincipalStore.AddCredentialAsync(credential);
      }
      catch (InvalidOperationException invalidOperationException) when (invalidOperationException.Message == "The account has been merged.")
      {
        (await inMemoryPrincipalStore.GetCredentialAsync(credential.Id)).ShouldBeNull();
      }
    }

    async Task MergeAsync()
    {
      await startTaskCompletionSource.Task;
      await inMemoryPrincipalStore.MergePrincipalAsync(sourcePrincipal.Id, targetPrincipal.Id);
    }

    Task both = Task.WhenAll(AddAsync(), MergeAsync());
    startTaskCompletionSource.SetResult();
    await both;
    (await inMemoryPrincipalStore.ListCredentialsAsync(sourcePrincipal.Id)).ShouldBeEmpty();
    Credential? storedCredential = await inMemoryPrincipalStore.GetCredentialAsync(credential.Id);
    if (storedCredential is not null) storedCredential.PrincipalId.ShouldBe(targetPrincipal.Id);
  }

  public static new Task Retired_account_refuses_a_late_credential() =>
    ((PrincipalStoreContract_.Merge)new Merge()).Retired_account_refuses_a_late_credential();

  public static new Task Moves_active_credentials_and_retires_source() =>
    ((PrincipalStoreContract_.Merge)new Merge()).Moves_active_credentials_and_retires_source();

  public static new Task Target_trust_is_max_and_empty_display_name_is_copied() =>
    ((PrincipalStoreContract_.Merge)new Merge()).Target_trust_is_max_and_empty_display_name_is_copied();

  public static new Task Second_merge_of_same_source_fails() =>
    ((PrincipalStoreContract_.Merge)new Merge()).Second_merge_of_same_source_fails();

  public static new Task Stale_source_update_after_merge_conflicts() =>
    ((PrincipalStoreContract_.Merge)new Merge()).Stale_source_update_after_merge_conflicts();

  public static new Task Same_id_is_rejected() =>
    ((PrincipalStoreContract_.Merge)new Merge()).Same_id_is_rejected();
}

internal class Principal_store_coverage
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Principal_store_coverage>();

  public static Task All_principal_cases_have_wrappers()
  {
    TimeWarp.Architecture.Testing.StoreContractCoverage.AssertPrincipalCases(typeof(Principals));
    return Task.CompletedTask;
  }
}
