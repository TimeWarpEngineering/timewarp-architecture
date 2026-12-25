#region Purpose
// Host-free coverage for EntraTicketProcessor link mode: merge of a foreign owner, revoked-handle and
// foreign-tenant refusals, already-linked 409s, and the preferred_username AccountHint.
#endregion

#region Design
// Fake IPrincipalStore: first Find misses, AddPrincipal succeeds, AddCredential throws
// InvalidOperationException, re-Find returns the winner credential — processor must sync-hit the
// winner PrincipalId (not 409). Losing AddPrincipal row is abandoned (no delete-principal port).
// Last-used tests pin the recorder's clock (ManualClock) and advance it between sign-ins: a stamp that
// does not advance is not written, so the hint + stamp single-write is asserted as exactly one
// Version bump per sign-in on InMemoryPrincipalStore.
#endregion

namespace EntraTicketProcessor_;

using static EntraTicketProcessor_.EntraTicketProcessorFixture;

internal class Link_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Link_Given_>();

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
      CancellationToken.None);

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

  public static async Task Link_Second_Active_Entra_Should_409_Already_Linked()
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
        "Steven.Cramer@TimeWarp.Enterprises"));
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore);
    string issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(TrustedTenantId));
    EntraIdTokenClaims entraIdTokenClaims = new(
      TrustedTenantId,
      Guid.NewGuid(),
      issuer,
      "Other User",
      "other@TimeWarp.Enterprises");

    OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails> result = await entraTicketProcessor.ProcessAsync(
      entraIdTokenClaims,
      EntraTicketProcessor.ModeLink,
      callerPrincipal.Id,
      CancellationToken.None);

    result.IsT2.ShouldBeTrue();
    result.AsT2.Title.ShouldBe("Microsoft 365 already linked");
    result.AsT2.Status.ShouldBe(409);
    IReadOnlyList<Credential> credentials = await inMemoryPrincipalStore.ListCredentialsAsync(callerPrincipal.Id);
    credentials.Count(credential => credential.CredentialType == CredentialType.EntraAccount && !credential.IsRevoked).ShouldBe(1);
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
      "Steven.Cramer@TimeWarp.Enterprises");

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
    storedCredential.AccountHint.ShouldBe("Steven.Cramer@TimeWarp.Enterprises");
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
        "Steven.Cramer@TimeWarp.Enterprises"));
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
