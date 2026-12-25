#region Purpose
// Implements the principal effective-roles algorithm against the role store, principal kind, and bootstrap options.
#endregion

#region Design
// See IEffectiveRolesResolver Design for the SSOT algorithm. Bootstrap ids are parsed once on
// first resolve (lazy) from BootstrapAdministratorOptions string[]; invalid Guids are ignored
// so a typo does not crash the host — ValidateOnStart is intentionally not used so empty
// Development config stays valid. Ordering follows RoleIds.All so UI and claims stay stable.
// Task 160: IPrincipalRoleStore.GetRoleIdsAsync failures wrap as RoleResolutionFailedException
// (never empty-roles). IPrincipalStore.GetPrincipalAsync failures wrap the same way, and when
// kind decides the Member default. Configured bootstrap ids follow the merge chain on each read. Cancellation is
// not wrapped. RoleResolutionFailedException is rethrown as-is so a store that already throws
// the typed failure is not double-wrapped.
#endregion

namespace TimeWarp.Architecture.Features;

public sealed class EffectiveRolesResolver : IEffectiveRolesResolver
{
  private readonly IPrincipalRoleStore PrincipalRoleStore;
  private readonly IPrincipalStore PrincipalStore;
  private readonly IOptions<BootstrapAdministratorOptions> BootstrapOptions;
  private readonly Lazy<HashSet<PrincipalId>> BootstrapPrincipalIdsLazy;

  public EffectiveRolesResolver(
    IPrincipalRoleStore principalRoleStore,
    IOptions<BootstrapAdministratorOptions> bootstrapOptions,
    IPrincipalStore principalStore)
  {
    PrincipalRoleStore = principalRoleStore;
    BootstrapOptions = bootstrapOptions;
    PrincipalStore = principalStore;
    BootstrapPrincipalIdsLazy = new Lazy<HashSet<PrincipalId>>(ParseBootstrapIds);
  }

  public async Task<IReadOnlyList<RoleId>> GetEffectiveRoleIdsAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken = default)
  {
    IReadOnlyList<RoleId> stored;
    bool bootstrap;
    try
    {
      bootstrap = BootstrapPrincipalIdsLazy.Value.Count > 0 && PrincipalSuccessors.Resolve(
        BootstrapPrincipalIdsLazy.Value, await PrincipalStore.ListPrincipalsAsync(cancellationToken).ConfigureAwait(false)).Contains(principalId);
      stored = await PrincipalRoleStore.GetRoleIdsAsync(principalId, cancellationToken)
        .ConfigureAwait(false);
    }
    catch (Exception exception) when (exception is not OperationCanceledException
      and not RoleResolutionFailedException)
    {
      throw new RoleResolutionFailedException(
        "Failed to resolve effective roles from the principal role store.",
        exception);
    }

    HashSet<RoleId> effective = stored.Count == 0
      ? await DefaultWhenUnassignedAsync(principalId, cancellationToken).ConfigureAwait(false)
      : [.. stored];

    if (bootstrap)
    {
      effective.Add(RoleIds.AdministratorRoleId);
      effective.Add(RoleIds.MemberRoleId);
    }

    return RoleIds.All.Where(effective.Contains).ToArray();
  }

  private HashSet<PrincipalId> ParseBootstrapIds()
  {
    HashSet<PrincipalId> set = [];
    foreach (string raw in BootstrapOptions.Value.BootstrapAdministratorPrincipalIds ?? [])
    {
      if (Guid.TryParse(raw, out Guid guid) && guid != Guid.Empty)
      {
        set.Add(PrincipalId.From(guid));
      }
    }

    return set;
  }

  private async Task<HashSet<RoleId>> DefaultWhenUnassignedAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken)
  {
    Principal? principal;
    try
    {
      principal = await PrincipalStore
        .GetPrincipalAsync(principalId, cancellationToken)
        .ConfigureAwait(false);
    }
    catch (Exception exception) when (exception is not OperationCanceledException
      and not RoleResolutionFailedException)
    {
      throw new RoleResolutionFailedException(
        "Failed to resolve effective roles from the principal store.",
        exception);
    }

    if (principal is null || principal.PrincipalKind == PrincipalKind.Human)
    {
      return [RoleIds.MemberRoleId];
    }

    return [];
  }
}
