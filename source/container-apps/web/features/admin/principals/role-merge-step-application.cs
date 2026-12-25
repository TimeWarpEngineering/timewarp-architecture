#region Purpose
// Apply the account merge policy for role before the source account retires.
#endregion

namespace TimeWarp.Architecture.Features;

public sealed class RoleMergeStep(IPrincipalRoleStore principalRoleStore) : IAccountMergeStep
{
  public async Task ApplyAsync(MergeRequest mergeRequest, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(mergeRequest);
    PrincipalId sourcePrincipalId = mergeRequest.SourcePrincipalId;
    PrincipalId targetPrincipalId = mergeRequest.TargetPrincipalId;
    IReadOnlyList<RoleId> source = await principalRoleStore.GetRoleIdsAsync(sourcePrincipalId, cancellationToken).ConfigureAwait(false);
    IReadOnlyList<RoleId> target = await principalRoleStore.GetRoleIdsAsync(targetPrincipalId, cancellationToken).ConfigureAwait(false);
    HashSet<RoleId> roles = [.. source, .. target];
    if (source.Count == 0 || target.Count == 0)
    {
      roles.Add(RoleIds.MemberRoleId);
    }

    await principalRoleStore.SetRoleIdsAsync(targetPrincipalId, [.. roles], cancellationToken).ConfigureAwait(false);
    await principalRoleStore.SetRoleIdsAsync(sourcePrincipalId, [], cancellationToken).ConfigureAwait(false);
  }
}
