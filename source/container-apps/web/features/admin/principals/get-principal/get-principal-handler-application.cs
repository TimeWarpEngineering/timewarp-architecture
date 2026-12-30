#region Purpose
// Server-side handler for GetPrincipal: one principal with effective roles and a gated profile.
#endregion

#region Design
// 404 when IPrincipalStore has no principal. The profile is read through IProfileDirectory
// (platform port, TWA0009) only when the caller holds admin.profiles.read, checked through
// CallerPermissionCheck (a human session on its roles, a linked agent on its human's permissions
// ∩ its grant, task 409). Without the permission Profile is null. Missing rows
// use the same defaults as the list. This handler never creates a profile. Agent-scope grants and the
// effective approved set come from IAgentScopeApproval (task 466). Source kinds are the
// contract strings, mapped here so Authorization does not depend on this slice's DTOs.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Principals.Application;

using static TimeWarp.Architecture.Features.Admin.Principals.GetPrincipal;

public sealed partial class GetPrincipal
{
  public class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private readonly IPrincipalStore PrincipalStore;
    private readonly IAccountLockStore AccountLockStore;
    private readonly IEffectiveRolesResolver EffectiveRolesResolver;
    private readonly CallerPermissionCheck CallerPermissionCheck;
    private readonly IProfileDirectory ProfileDirectory;
    private readonly IAgentScopeApproval AgentScopeApproval;

    public Handler(
      IPrincipalStore principalStore,
      IEffectiveRolesResolver effectiveRolesResolver,
      CallerPermissionCheck callerPermissionCheck,
      IProfileDirectory profileDirectory,
      IAgentScopeApproval agentScopeApproval,
      IAccountLockStore accountLockStore)
    {
      PrincipalStore = principalStore;
      EffectiveRolesResolver = effectiveRolesResolver;
      CallerPermissionCheck = callerPermissionCheck;
      ProfileDirectory = profileDirectory;
      AgentScopeApproval = agentScopeApproval;
      AccountLockStore = accountLockStore;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Query query,
      CancellationToken cancellationToken)
    {
      PrincipalId principalId = query.PrincipalId;
      Principal? principal = await PrincipalStore
        .GetPrincipalAsync(principalId, cancellationToken)
        .ConfigureAwait(false);
      if (principal is null)
      {
        return PrincipalProblems.NotFound(principalId);
      }

      IReadOnlyList<RoleId> roles = await EffectiveRolesResolver
        .GetEffectiveRoleIdsAsync(principalId, cancellationToken)
        .ConfigureAwait(false);

      PrincipalProfileDto? principalProfileDto = null;
      bool canReadProfiles = await CanReadProfilesAsync(cancellationToken).ConfigureAwait(false);
      AdminAccountLookup adminAccountLookup = await AdminAccountLookup.LoadAsync(
        PrincipalStore, ProfileDirectory, canReadProfiles,
        principal.MergedIntoPrincipalId is null ? [] : [principalId], [principalId], cancellationToken,
        new Dictionary<PrincipalId, Principal> { [principalId] = principal }).ConfigureAwait(false);
      if (canReadProfiles)
      {
        ProfileDirectoryEntry profileDirectoryEntry = adminAccountLookup.Profiles[principalId];
        principalProfileDto = new PrincipalProfileDto(
          profileDirectoryEntry.DisplayName,
          profileDirectoryEntry.Email,
          profileDirectoryEntry.Language,
          profileDirectoryEntry.Region,
          profileDirectoryEntry.Theme,
          profileDirectoryEntry.Notifications);
      }

      AgentScopeApprovalSnapshot agentScopeApprovalSnapshot = await AgentScopeApproval
        .GetSnapshotAsync(principalId, cancellationToken)
        .ConfigureAwait(false);

      return new Response(new PrincipalDetailDto(
        principal.Id,
        principal.PrincipalKind,
        principal.TrustTier,
        principal.IsActive,
        principal.IsQuarantined,
        [.. roles],
        principalProfileDto,
        [.. agentScopeApprovalSnapshot.PrincipalGrants],
        agentScopeApprovalSnapshot.Effective.Select(ToDto).ToList(),
        adminAccountLookup.FindSurvivor(principalId),
        (await AccountLockStore.HistoryAsync(principalId, cancellationToken).ConfigureAwait(false))
          .ConvertAll(accountLockEntry => new LockChangeDto(accountLockEntry.IsLocked, accountLockEntry.ActorPrincipalId,
            accountLockEntry.SubjectPrincipalId, accountLockEntry.SyncName, accountLockEntry.ChangedAt))));
    }

    private static ApprovedAgentScopeDto ToDto(ApprovedAgentScope approvedAgentScope) =>
      new(
        approvedAgentScope.Scope,
        approvedAgentScope.Sources.Select(agentScopeGrantSource => new ApprovedAgentScopeSourceDto(KindName(agentScopeGrantSource.AgentScopeGrantKind), agentScopeGrantSource.RoleId)).ToList());

    private static string KindName(AgentScopeGrantKind agentScopeGrantKind) => agentScopeGrantKind switch
    {
      AgentScopeGrantKind.Default => AgentScopeSourceKinds.Default,
      AgentScopeGrantKind.Role => AgentScopeSourceKinds.Role,
      AgentScopeGrantKind.Principal => AgentScopeSourceKinds.Principal,
      _ => throw new InvalidOperationException($"Unknown agent scope source '{agentScopeGrantKind}'.")
    };

    private Task<bool> CanReadProfilesAsync(CancellationToken cancellationToken) =>
      CallerPermissionCheck.HasAsync(PermissionIds.AdminProfilesRead, cancellationToken);
  }
}
