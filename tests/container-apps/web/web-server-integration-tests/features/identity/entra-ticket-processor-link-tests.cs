#region Purpose
// Host-free coverage for EntraTicketProcessor link mode: merge of a foreign owner, revoked-handle and
// foreign-tenant refusals, already-linked 409s, and the preferred_username AccountHint.
#endregion

#region Design
// The competing callers share one handle. The losing request may see a conflict or a merge
// prompt, but must never transfer credentials without a separate confirmation.
#endregion

namespace EntraTicketProcessor_;

using static EntraTicketProcessor_.EntraTicketProcessorFixture;

internal class Link_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Link_Given_>();

  public static async Task Distinct_Tenants_Same_Object_And_Hint_Share_Roles_But_Not_Usage_Or_Revocation()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await inMemoryPrincipalStore.AddPrincipalAsync(principal);
    InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
    await inMemoryPrincipalRoleStore.SetRoleIdsAsync(principal.Id, [RoleIds.AdministratorRoleId]);
    Guid other = Guid.NewGuid();
    ManualClock manualClock = new(T0);
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore, manualClock,
      storedTenants: [EntraAcceptedTenant.IdOnly(TrustedTenantId), EntraAcceptedTenant.IdOnly(other)], principalRoleStore: inMemoryPrincipalRoleStore);
    EntraIdTokenClaims firstEntraIdTokenClaims = Claims(Guid.NewGuid(), "alex@example.test");
    EntraIdTokenClaims secondEntraIdTokenClaims = firstEntraIdTokenClaims with { TenantId = other, Issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(other)) };
    (await entraTicketProcessor.ProcessAsync(firstEntraIdTokenClaims, EntraTicketProcessor.ModeLink, principal.Id, default)).AsT0.ShouldBe(principal.Id);
    (await entraTicketProcessor.AttachEntraToPrincipalAsync(secondEntraIdTokenClaims, principal.Id, default)).AsT0.ShouldBe(principal.Id);
    foreach (EntraIdTokenClaims entraIdTokenClaims in new[] { firstEntraIdTokenClaims, secondEntraIdTokenClaims })
    {
      manualClock.Advance(TimeSpan.FromMinutes(1));
      PrincipalId signedInPrincipalId = (await entraTicketProcessor.ProcessAsync(entraIdTokenClaims, EntraTicketProcessor.ModeBootstrap, null, default)).AsT0;
      signedInPrincipalId.ShouldBe(principal.Id);
      (await inMemoryPrincipalRoleStore.GetRoleIdsAsync(signedInPrincipalId)).ShouldContain(RoleIds.AdministratorRoleId);
    }

    Credential[] credentials = [.. (await inMemoryPrincipalStore.ListCredentialsAsync(principal.Id)).OrderBy(credential => credential.LastUsedAt)];
    credentials.Length.ShouldBe(2);
    credentials[0].LastUsedAt.ShouldBe(T0.AddMinutes(1));
    credentials[1].LastUsedAt.ShouldBe(T0.AddMinutes(2));
    credentials[0].Revoke();
    await inMemoryPrincipalStore.UpdateCredentialAsync(credentials[0]);
    (await entraTicketProcessor.ProcessAsync(firstEntraIdTokenClaims, EntraTicketProcessor.ModeBootstrap, null, default)).AsT2.Status.ShouldBe(403);
    (await entraTicketProcessor.ProcessAsync(firstEntraIdTokenClaims, EntraTicketProcessor.ModeLink, principal.Id, default)).AsT2.Status.ShouldBe(403);
    (await entraTicketProcessor.AttachEntraToPrincipalAsync(firstEntraIdTokenClaims, principal.Id, default)).IsT1.ShouldBeTrue();
    (await entraTicketProcessor.ProcessAsync(secondEntraIdTokenClaims, EntraTicketProcessor.ModeBootstrap, null, default)).AsT0.ShouldBe(principal.Id);
    EntraTicketProcessor restrictedEntraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore);
    (await restrictedEntraTicketProcessor.ProcessAsync(secondEntraIdTokenClaims, EntraTicketProcessor.ModeBootstrap, null, default)).AsT2.Status.ShouldBe(403);
    (await restrictedEntraTicketProcessor.AttachEntraToPrincipalAsync(secondEntraIdTokenClaims, principal.Id, default)).AsT1.Status.ShouldBe(403);
  }

  public static async Task Competing_Links_Keep_One_Owner()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal firstPrincipal = Principal.Create(PrincipalKind.Human);
    Principal secondPrincipal = Principal.Create(PrincipalKind.Human);
    await inMemoryPrincipalStore.AddPrincipalAsync(firstPrincipal);
    await inMemoryPrincipalStore.AddPrincipalAsync(secondPrincipal);
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore);
    EntraIdTokenClaims entraIdTokenClaims = Claims(Guid.NewGuid(), null);
    TaskCompletionSource startTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    Task<OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails>>[] attempts = new[] { firstPrincipal.Id, secondPrincipal.Id }.Select(async principalId =>
    {
      await startTaskCompletionSource.Task;
      return await entraTicketProcessor.ProcessAsync(entraIdTokenClaims, EntraTicketProcessor.ModeLink, principalId, default);
    }).ToArray();
    startTaskCompletionSource.SetResult();
    OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails>[] results = await Task.WhenAll(attempts);
    PrincipalId winnerPrincipalId = results.Single(result => result.IsT0).AsT0;
    (await entraTicketProcessor.ProcessAsync(entraIdTokenClaims, EntraTicketProcessor.ModeLink, winnerPrincipalId, default)).AsT2.Status.ShouldBe(409);
    (await inMemoryPrincipalStore.ListCredentialsAsync(firstPrincipal.Id)).Count.ShouldBe(firstPrincipal.Id == winnerPrincipalId ? 1 : 0);
    (await inMemoryPrincipalStore.ListCredentialsAsync(secondPrincipal.Id)).Count.ShouldBe(secondPrincipal.Id == winnerPrincipalId ? 1 : 0);
    (await inMemoryPrincipalStore.GetPrincipalAsync(firstPrincipal.Id))!.IsActive.ShouldBeTrue();
    (await inMemoryPrincipalStore.GetPrincipalAsync(secondPrincipal.Id))!.IsActive.ShouldBeTrue();
  }

  public static async Task Link_Rejects_Changed_Owner_And_Inactive_Caller()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal callerPrincipal = Principal.Create(PrincipalKind.Human);
    Principal ownerPrincipal = Principal.Create(PrincipalKind.Human);
    await inMemoryPrincipalStore.AddPrincipalAsync(callerPrincipal);
    await inMemoryPrincipalStore.AddPrincipalAsync(ownerPrincipal);
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore);
    EntraIdTokenClaims entraIdTokenClaims = Claims(Guid.NewGuid(), null);
    (await entraTicketProcessor.ProcessAsync(entraIdTokenClaims, EntraTicketProcessor.ModeLink, callerPrincipal.Id, default, ownerPrincipal.Id)).AsT2.Title
      .ShouldBe("Microsoft 365 account ownership changed");
    callerPrincipal = (await inMemoryPrincipalStore.GetPrincipalAsync(callerPrincipal.Id))!;
    callerPrincipal.Quarantine();
    await inMemoryPrincipalStore.UpdatePrincipalAsync(callerPrincipal);
    (await entraTicketProcessor.ProcessAsync(entraIdTokenClaims, EntraTicketProcessor.ModeLink, callerPrincipal.Id, default)).AsT2.Title.ShouldBe("Account locked");
    ownerPrincipal = (await inMemoryPrincipalStore.GetPrincipalAsync(ownerPrincipal.Id))!;
    ownerPrincipal.MergeInto(callerPrincipal.Id);
    await inMemoryPrincipalStore.UpdatePrincipalAsync(ownerPrincipal);
    (await entraTicketProcessor.ProcessAsync(entraIdTokenClaims, EntraTicketProcessor.ModeLink, ownerPrincipal.Id, default)).AsT2.Title.ShouldBe("Account merged");
    (await inMemoryPrincipalStore.ListCredentialsAsync(callerPrincipal.Id)).ShouldBeEmpty();
    (await inMemoryPrincipalStore.ListCredentialsAsync(ownerPrincipal.Id)).ShouldBeEmpty();
  }

  public static async Task Quarantine_After_Proof_Blocks_The_Merge()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal ownerPrincipal = Principal.Create(PrincipalKind.Human);
    Principal callerPrincipal = Principal.Create(PrincipalKind.Human);
    await inMemoryPrincipalStore.AddPrincipalAsync(ownerPrincipal);
    await inMemoryPrincipalStore.AddPrincipalAsync(callerPrincipal);
    Guid objectId = Guid.NewGuid();
    await AddEntraCredentialAsync(inMemoryPrincipalStore, ownerPrincipal.Id, objectId, null);
    await AddEntraCredentialAsync(inMemoryPrincipalStore, callerPrincipal.Id, Guid.NewGuid(), null);
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore);
    EntraIdTokenClaims entraIdTokenClaims = Claims(objectId, null);
    EntraChoiceRequired entraChoiceRequired = (await entraTicketProcessor.ProcessAsync(
      entraIdTokenClaims, EntraTicketProcessor.ModeLink, callerPrincipal.Id, default)).AsT1;
    ownerPrincipal = (await inMemoryPrincipalStore.GetPrincipalAsync(ownerPrincipal.Id))!;
    ownerPrincipal.Quarantine();
    await inMemoryPrincipalStore.UpdatePrincipalAsync(ownerPrincipal);
    (await entraTicketProcessor.ProcessAsync(entraIdTokenClaims, EntraTicketProcessor.ModeLink,
      callerPrincipal.Id, default, entraChoiceRequired.OwnerPrincipalId)).AsT2.Title.ShouldBe("Account locked");
    (await inMemoryPrincipalStore.ListCredentialsAsync(ownerPrincipal.Id)).Count.ShouldBe(1);
    (await inMemoryPrincipalStore.ListCredentialsAsync(callerPrincipal.Id)).Count.ShouldBe(1);
  }

  public static async Task Link_refuses_an_agent_on_either_side()
  {
    foreach (bool sourceAgent in new[] { true, false })
    {
      InMemoryPrincipalStore inMemoryPrincipalStore = new();
      Principal sourcePrincipal = Principal.Create(sourceAgent ? PrincipalKind.Agent : PrincipalKind.Human);
      Principal targetPrincipal = Principal.Create(sourceAgent ? PrincipalKind.Human : PrincipalKind.Agent);
      await inMemoryPrincipalStore.AddPrincipalAsync(sourcePrincipal);
      await inMemoryPrincipalStore.AddPrincipalAsync(targetPrincipal);
      Guid objectId = Guid.NewGuid();
      await AddEntraCredentialAsync(inMemoryPrincipalStore, sourcePrincipal.Id, objectId, null);
      EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore);
      OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails> result = await entraTicketProcessor.ProcessAsync(
        Claims(objectId, null), EntraTicketProcessor.ModeLink, targetPrincipal.Id, default);
      result.IsT2.ShouldBeTrue();
      result.AsT2.Status.ShouldBe(403);
      (await inMemoryPrincipalStore.GetPrincipalAsync(sourcePrincipal.Id))!.IsActive.ShouldBeTrue();
      (await inMemoryPrincipalStore.ListCredentialsAsync(sourcePrincipal.Id)).Count.ShouldBe(1);
      (await inMemoryPrincipalStore.ListCredentialsAsync(targetPrincipal.Id)).ShouldBeEmpty();
    }
  }

  public static async Task Link_Foreign_Active_Handle_Should_Merge()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal ownerPrincipal = Principal.Create(PrincipalKind.Human);
    ownerPrincipal.SetDisplayName("Owner");
    await inMemoryPrincipalStore.AddPrincipalAsync(ownerPrincipal);
    Guid objectId = Guid.NewGuid();
    await inMemoryPrincipalStore.AddCredentialAsync(
      Credential.Create(
        ownerPrincipal.Id,
        CredentialType.EntraAccount,
        EntraAccountHandle.Encode(TrustedTenantId, objectId),
        EntraIssuerMaterial.FromTenantId(TrustedTenantId),
        "Microsoft 365"));
    Principal callerPrincipal = Principal.Create(PrincipalKind.Human);
    callerPrincipal.SetDisplayName("Caller");
    await inMemoryPrincipalStore.AddPrincipalAsync(callerPrincipal);
    InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
    await inMemoryPrincipalRoleStore.SetRoleIdsAsync(ownerPrincipal.Id, [RoleIds.AdministratorRoleId]);
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore, principalRoleStore: inMemoryPrincipalRoleStore);
    string issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(TrustedTenantId));
    EntraIdTokenClaims entraIdTokenClaims = new(TrustedTenantId, objectId, issuer, "Owner");

    OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails> result = await entraTicketProcessor.ProcessAsync(
      entraIdTokenClaims,
      EntraTicketProcessor.ModeLink,
      callerPrincipal.Id,
      CancellationToken.None, ownerPrincipal.Id);

    result.IsT0.ShouldBeTrue();
    result.AsT0.ShouldBe(callerPrincipal.Id);
    Principal? retiredPrincipal = await inMemoryPrincipalStore.GetPrincipalAsync(ownerPrincipal.Id);
    retiredPrincipal.ShouldNotBeNull();
    retiredPrincipal.IsActive.ShouldBeFalse();
    retiredPrincipal.MergedIntoPrincipalId.ShouldBe(callerPrincipal.Id);
    (await inMemoryPrincipalRoleStore.GetRoleIdsAsync(ownerPrincipal.Id)).ShouldBeEmpty();
    (await inMemoryPrincipalRoleStore.GetRoleIdsAsync(callerPrincipal.Id)).ShouldContain(RoleIds.AdministratorRoleId);
    (await inMemoryPrincipalRoleStore.GetRoleIdsAsync(callerPrincipal.Id)).ShouldContain(RoleIds.MemberRoleId);
    await AssertLastAdministratorAsync(inMemoryPrincipalStore, inMemoryPrincipalRoleStore, callerPrincipal.Id);
  }

  public static async Task Link_Foreign_Revoked_Handle_Should_Refuse_Without_Merge()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal ownerPrincipal = Principal.Create(PrincipalKind.Human);
    ownerPrincipal.SetDisplayName("Owner");
    await inMemoryPrincipalStore.AddPrincipalAsync(ownerPrincipal);
    Guid objectId = Guid.NewGuid();
    Credential entraCredential = Credential.Create(
      ownerPrincipal.Id,
      CredentialType.EntraAccount,
      EntraAccountHandle.Encode(TrustedTenantId, objectId),
      EntraIssuerMaterial.FromTenantId(TrustedTenantId),
      "Microsoft 365");
    await inMemoryPrincipalStore.AddCredentialAsync(entraCredential);
    Credential? storedCredential = await inMemoryPrincipalStore.GetCredentialAsync(entraCredential.Id);
    storedCredential.ShouldNotBeNull();
    storedCredential.Revoke();
    await inMemoryPrincipalStore.UpdateCredentialAsync(storedCredential);
    Principal callerPrincipal = Principal.Create(PrincipalKind.Human);
    callerPrincipal.SetDisplayName("Caller");
    await inMemoryPrincipalStore.AddPrincipalAsync(callerPrincipal);
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore);
    string issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(TrustedTenantId));
    EntraIdTokenClaims entraIdTokenClaims = new(TrustedTenantId, objectId, issuer, "Owner");

    OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails> result = await entraTicketProcessor.ProcessAsync(
      entraIdTokenClaims,
      EntraTicketProcessor.ModeLink,
      callerPrincipal.Id,
      CancellationToken.None);

    result.IsT2.ShouldBeTrue();
    result.AsT2.Status.ShouldBe(403);
    result.AsT2.Title.ShouldBe("Entra credential revoked");
    Principal? ownerAfterPrincipal = await inMemoryPrincipalStore.GetPrincipalAsync(ownerPrincipal.Id);
    ownerAfterPrincipal.ShouldNotBeNull();
    ownerAfterPrincipal.IsActive.ShouldBeTrue();
    ownerAfterPrincipal.MergedIntoPrincipalId.ShouldBeNull();
  }

  public static async Task Foreign_Tid_On_Link_Should_Refuse()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal callerPrincipal = Principal.Create(PrincipalKind.Human);
    await inMemoryPrincipalStore.AddPrincipalAsync(callerPrincipal);
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore);
    Guid foreignTenant = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
    string issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(foreignTenant));
    EntraIdTokenClaims entraIdTokenClaims = new(foreignTenant, Guid.NewGuid(), issuer, "Foreign");

    OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails> result = await entraTicketProcessor.ProcessAsync(
      entraIdTokenClaims,
      EntraTicketProcessor.ModeLink,
      callerPrincipal.Id,
      CancellationToken.None);

    result.IsT2.ShouldBeTrue();
    result.AsT2.Title.ShouldBe("Untrusted tenant");
    result.AsT2.Status.ShouldBe(403);
  }

  public static async Task Link_Second_Active_Entra_Should_Keep_Both()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal callerPrincipal = Principal.Create(PrincipalKind.Human);
    await inMemoryPrincipalStore.AddPrincipalAsync(callerPrincipal);
    Guid firstObjectId = Guid.NewGuid();
    await inMemoryPrincipalStore.AddCredentialAsync(
      Credential.Create(
        callerPrincipal.Id,
        CredentialType.EntraAccount,
        EntraAccountHandle.Encode(TrustedTenantId, firstObjectId),
        EntraIssuerMaterial.FromTenantId(TrustedTenantId),
        "alex@example.test"));
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore);
    string issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(TrustedTenantId));
    EntraIdTokenClaims entraIdTokenClaims = new(
      TrustedTenantId,
      Guid.NewGuid(),
      issuer,
      "Other User",
      "other@example.test");

    OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails> result = await entraTicketProcessor.ProcessAsync(
      entraIdTokenClaims,
      EntraTicketProcessor.ModeLink,
      callerPrincipal.Id,
      CancellationToken.None);

    result.AsT0.ShouldBe(callerPrincipal.Id);
    IReadOnlyList<Credential> credentials = await inMemoryPrincipalStore.ListCredentialsAsync(callerPrincipal.Id);
    credentials.Count(credential => credential.CredentialType == CredentialType.EntraAccount && !credential.IsRevoked).ShouldBe(2);
  }

  public static async Task Link_Should_Store_Preferred_Username_As_Account_Hint()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal callerPrincipal = Principal.Create(PrincipalKind.Human);
    await inMemoryPrincipalStore.AddPrincipalAsync(callerPrincipal);
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore);
    Guid objectId = Guid.NewGuid();
    string issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(TrustedTenantId));
    EntraIdTokenClaims entraIdTokenClaims = new(
      TrustedTenantId,
      objectId,
      issuer,
      "Steven Cramer",
      "alex@example.test");

    OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails> result = await entraTicketProcessor.ProcessAsync(
      entraIdTokenClaims,
      EntraTicketProcessor.ModeLink,
      callerPrincipal.Id,
      CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    Credential? storedCredential = await inMemoryPrincipalStore.FindCredentialByHandleAsync(
      CredentialType.EntraAccount,
      EntraAccountHandle.Encode(TrustedTenantId, objectId));
    storedCredential.ShouldNotBeNull();
    storedCredential!.Label.ShouldBe(EntraIdTokenClaims.ProviderLabel);
    storedCredential.AccountHint.ShouldBe("alex@example.test");
    storedCredential.Handle.ShouldBe(EntraAccountHandle.Encode(TrustedTenantId, objectId), "the join key stays tid:oid");
  }

  public static async Task Link_Same_Handle_Again_Should_409_Already_On_This_Account()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal callerPrincipal = Principal.Create(PrincipalKind.Human);
    await inMemoryPrincipalStore.AddPrincipalAsync(callerPrincipal);
    Guid objectId = Guid.NewGuid();
    await inMemoryPrincipalStore.AddCredentialAsync(
      Credential.Create(
        callerPrincipal.Id,
        CredentialType.EntraAccount,
        EntraAccountHandle.Encode(TrustedTenantId, objectId),
        EntraIssuerMaterial.FromTenantId(TrustedTenantId),
        "alex@example.test"));
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore);
    string issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(TrustedTenantId));
    EntraIdTokenClaims entraIdTokenClaims = new(TrustedTenantId, objectId, issuer, "Steven Cramer");

    OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails> result = await entraTicketProcessor.ProcessAsync(
      entraIdTokenClaims,
      EntraTicketProcessor.ModeLink,
      callerPrincipal.Id,
      CancellationToken.None);

    result.IsT2.ShouldBeTrue();
    result.AsT2.Title.ShouldBe("Already on this account");
    result.AsT2.Status.ShouldBe(409);
  }
}
