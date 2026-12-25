#region Purpose
// Shared arrange helpers for the EntraTicketProcessor test classes: trusted tenant, pinned clock origin,
// claims and credential builders, and a processor factory over in-memory stores.
#endregion

namespace EntraTicketProcessor_;

internal static class EntraTicketProcessorFixture
{
  [ExternalId("Microsoft Entra mints the tenant id.")]
  public static readonly Guid TrustedTenantId = Guid.Parse("00000000-0000-0000-0000-000000000001");
  public static readonly DateTimeOffset T0 = new(2026, 9, 24, 12, 0, 0, TimeSpan.Zero);

  public static EntraIdTokenClaims Claims([ExternalId("Microsoft Entra mints the object id (oid claim).")] Guid objectId, string? accountHint) =>
    new(
      TrustedTenantId,
      objectId,
      Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(TrustedTenantId)),
      "Steven Cramer",
      accountHint);

  public static async Task<byte[]> AddEntraCredentialAsync(
    InMemoryPrincipalStore inMemoryPrincipalStore,
    PrincipalId principalId,
    [ExternalId("Microsoft Entra mints the object id (oid claim).")] Guid objectId,
    string? accountHint)
  {
    byte[] handle = EntraAccountHandle.Encode(TrustedTenantId, objectId);
    await inMemoryPrincipalStore.AddCredentialAsync(
      Credential.Create(
        principalId,
        CredentialType.EntraAccount,
        handle,
        EntraIssuerMaterial.FromTenantId(TrustedTenantId),
        EntraIdTokenClaims.ProviderLabel,
        accountHint: accountHint));
    return handle;
  }

  public static SiteSettingsEntraSignInPolicy PolicyOver(ISiteSettingsStore siteSettingsStore, [ExternalId("Microsoft Entra mints the tenant id.")] Guid? homeTenantId = null) =>
    new(
      siteSettingsStore,
      Options.Create(new EntraAuthenticationOptions { TenantId = homeTenantId?.ToString("D") ?? "organizations" }));

  public static async Task<EntraTicketProcessor> ProcessorAsync(
    IPrincipalStore? principalStore = null,
    TimeProvider? clockTimeProvider = null,
    [ExternalId("Microsoft Entra mints the tenant id.")] Guid? homeTenantId = null,
    IReadOnlyList<EntraAcceptedTenant>? storedTenants = null,
    IPrincipalRoleStore? principalRoleStore = null)
  {
    InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
    await inMemorySiteSettingsStore.AddAsync(
      SiteSettings.Create(
        entraSignInEnabled: true,
        entraAllowBootstrap: true,
        passkeyPromptMode: PasskeyPromptMode.Soft,
        entraAcceptedTenants: storedTenants ?? [EntraAcceptedTenant.IdOnly(TrustedTenantId)]));
    principalRoleStore ??= new InMemoryPrincipalRoleStore();
    principalStore ??= new InMemoryPrincipalStore();
    return new EntraTicketProcessor(
      principalStore,
      principalRoleStore,
      PolicyOver(inMemorySiteSettingsStore, homeTenantId),
      new CredentialUsageRecorder(clockTimeProvider ?? new ManualClock(T0)),
      NullLogger<EntraTicketProcessor>.Instance,
      new AccountMerger(principalStore, new MemoryMergeBoundary(), [new RoleMergeStep(principalRoleStore)]));
  }

  private sealed class Caller(PrincipalId principalId) : ICurrentPrincipalAccessor
  {
    public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
      Task.FromResult<PrincipalId?>(principalId);
  }

  public static async Task AssertLastAdministratorAsync(
    IPrincipalStore principalStore, IPrincipalRoleStore principalRoleStore, PrincipalId principalId)
  {
    IOptions<BootstrapAdministratorOptions> options = Options.Create(new BootstrapAdministratorOptions());
    EffectiveRolesResolver effectiveRolesResolver = new(principalRoleStore, options, principalStore);
    var handler = new TimeWarp.Architecture.Features.Admin.Principals.Application.SetPrincipalRoles.Handler(
      principalStore, principalRoleStore, effectiveRolesResolver, new InMemoryRolePermissionStore(new InMemoryRoleStore()),
      options, new DelegatedRightsGuard(new Caller(principalId), effectiveRolesResolver));
    OneOf<TimeWarp.Architecture.Features.Admin.Principals.SetPrincipalRoles.Response, SharedProblemDetails> result =
      await handler.Handle(new TimeWarp.Architecture.Features.Admin.Principals.SetPrincipalRoles.Command
      {
        PrincipalId = principalId,
        RoleIds = [RoleIds.MemberRoleId]
      }, default);
    result.IsT1.ShouldBeTrue();
    result.AsT1.Title.ShouldBe("Last administrator");
  }
}
