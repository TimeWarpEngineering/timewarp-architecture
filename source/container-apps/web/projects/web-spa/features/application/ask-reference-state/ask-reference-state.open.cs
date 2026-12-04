#region Purpose
// Open: list the resource types the signed-in user may reference and show the @ picker.
#endregion

#region Design
// Authorization runs here (ResourceReferenceRegistry.PermittedAsync over the current
// AuthenticationState), not in the component, so the permission filter is testable headless.
// The type list is rebuilt on every open, so a sign-in or role change is honoured.
// Handle: one authentication-state read for this dispatch. The list is rebuilt on the next Open.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

partial class AskReferenceState
{
  public static class OpenActionSet
  {
    [CommandPaletteOptOut("Ask composer reference-picker step; only meaningful from the composer.")]
    public sealed class Action : IBaseAction;

    internal sealed class Handler
    (
      IStore store,
      AuthenticationStateProvider authenticationStateProvider,
      IAuthorizationService authorizationService
    ) : BaseHandler<Action>(store)
    {
      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
#pragma warning disable BL0013
        AuthenticationState authenticationState = await authenticationStateProvider.GetAuthenticationStateAsync();
#pragma warning restore BL0013
        IReadOnlyList<ResourceReferenceType> permitted =
          await ResourceReferenceRegistry.PermittedAsync(authenticationState.User, authorizationService);
        List<ResourceReferenceTypeRow> rows = [];
        foreach (ResourceReferenceType resourceReferenceType in permitted)
        {
          rows.Add(resourceReferenceType.ToRow());
        }

        AskReferenceState.Types = rows;
        AskReferenceState.IsOpen = true;
        AskReferenceState.SearchGeneration++;
        AskReferenceState.ShowTypes("");
      }
    }
  }
}
