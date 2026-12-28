#region Purpose
// Attribute each lock change to the authenticated actor and enforce delegated rights.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Principals.Application;

using static TimeWarp.Architecture.Features.Admin.Principals.SetAccountLock;

public sealed partial class SetAccountLock
{
  public class Handler(
    AccountLockService accountLockService,
    DelegatedRightsGuard delegatedRightsGuard,
    ICurrentPrincipalAccessor currentPrincipalAccessor,
    CallerPermissionCheck callerPermissionCheck) : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Command command, CancellationToken cancellationToken)
    {
      CurrentCaller? currentCaller = await currentPrincipalAccessor.GetCurrentCallerAsync(cancellationToken).ConfigureAwait(false);
      if (currentCaller is null || !await callerPermissionCheck.HasAsync(PermissionIds.AdminPrincipalsManage, cancellationToken).ConfigureAwait(false))
      {
        return new SharedProblemDetails { Status = 403, Title = "Account management permission required" };
      }

      SharedProblemDetails? refusalSharedProblemDetails = await delegatedRightsGuard.CheckPrincipalAsync(command.PrincipalId, cancellationToken).ConfigureAwait(false);
      if (refusalSharedProblemDetails is not null) return refusalSharedProblemDetails;
      if (command.IsLocked is not bool isLocked)
      {
        return new SharedProblemDetails { Status = 400, Title = "Specify whether to lock the account" };
      }

      string actor = currentCaller.IsDelegated
        ? $"Agent {currentCaller.ActorPrincipalId.Value} for {currentCaller.SubjectPrincipalId.Value}"
        : $"Principal {currentCaller.ActorPrincipalId.Value}";
      SharedProblemDetails? sharedProblemDetails = await accountLockService.SetAsync(
        command.PrincipalId, isLocked, actor, cancellationToken).ConfigureAwait(false);
      if (sharedProblemDetails is not null) return sharedProblemDetails;
      return new Response(isLocked);
    }
  }
}
