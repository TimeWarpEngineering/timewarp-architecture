#region Purpose
// Read the current browser offer for directory navigation without coupling the application and identity slices.
#endregion

namespace TimeWarp.Architecture.Components;

internal sealed class DirectoryAvailable : IAuthorizationRequirement;

internal sealed class DirectoryAvailabilityHandler(IStore store) : AuthorizationHandler<DirectoryAvailable>
{
  protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, DirectoryAvailable requirement)
  {
    if (store.GetState<SignInState>().DirectorySyncAvailable) context.Succeed(requirement);
    return Task.CompletedTask;
  }
}
