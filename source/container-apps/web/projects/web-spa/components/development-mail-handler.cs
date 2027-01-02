#region Purpose
// Only Development hosts register this navigation requirement handler.
#endregion

namespace TimeWarp.Architecture.Components;

internal sealed class DevelopmentMail : IAuthorizationRequirement;

internal sealed class DevelopmentMailHandler : AuthorizationHandler<DevelopmentMail>
{
  protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, DevelopmentMail requirement)
  {
    context.Succeed(requirement);
    return Task.CompletedTask;
  }
}
