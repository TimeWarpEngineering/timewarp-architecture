#region Purpose
// End a signed-in interactive server circuit before dispatching activity from a locked account.
#endregion

#region Design
// Bind to the original cookie identity when the circuit scope starts. A reconnect cannot
// change the account behind the open page. Use a fresh store scope for each inbound event.
// Keep the renderer synchronization context across the check so the event runs on its dispatcher.
#endregion

namespace TimeWarp.Architecture.Web.Server;

internal sealed class AccountLockCircuitHandler(
  IHttpContextAccessor httpContextAccessor, IServiceScopeFactory serviceScopeFactory,
  Microsoft.AspNetCore.Components.NavigationManager navigationManager) : CircuitHandler
{
  private readonly string? AccountId = httpContextAccessor.HttpContext?.User.FindFirstValue(IdentitySessionDefaults.PrincipalIdClaimType);

  public override Func<CircuitInboundActivityContext, Task> CreateInboundActivityHandler(
    Func<CircuitInboundActivityContext, Task> next)
  {
    if (!Guid.TryParse(AccountId, out Guid id)) return next;
    return async circuitInboundActivityContext =>
    {
      await using (AsyncServiceScope asyncServiceScope = serviceScopeFactory.CreateAsyncScope())
      {
        IPrincipalStore principalStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalStore>();
        Principal? principal = await principalStore.GetPrincipalAsync(PrincipalId.From(id));
        if (principal?.IsActive != true)
        {
          navigationManager.NavigateTo("/Login", forceLoad: true);
          return;
        }
      }

      await next(circuitInboundActivityContext);
    };
  }
}
