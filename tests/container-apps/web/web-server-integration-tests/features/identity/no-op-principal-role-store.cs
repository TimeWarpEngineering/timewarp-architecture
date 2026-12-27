#region Purpose
// IPrincipalRoleStore stand-in that stores nothing, for EntraTicketProcessor tests that ignore roles.
#endregion

namespace EntraTicketProcessor_;

internal sealed class NoOpPrincipalRoleStore : IPrincipalRoleStore
{
  public Task<IReadOnlyList<RoleId>> GetRoleIdsAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken = default) =>
    Task.FromResult<IReadOnlyList<RoleId>>([]);

  public Task SetRoleIdsAsync(
    PrincipalId principalId,
    IReadOnlyList<RoleId> roleIds,
    CancellationToken cancellationToken = default) =>
    Task.CompletedTask;

  public Task<bool> TrySetRoleIdsAsync(
    PrincipalId principalId,
    IReadOnlyList<RoleId> roleIds,
    Func<Task<bool>> canWrite,
    CancellationToken cancellationToken = default) =>
    Task.FromResult(false);

  public Task<bool> TryClaimFirstAdministratorAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken = default) =>
    Task.FromResult(false);
}
