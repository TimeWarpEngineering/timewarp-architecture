#region Purpose
// Resolve every ChangeRoute action against the same document base as the rendered links.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

internal sealed class AppRouteBehavior(NavigationManager navigationManager)
  : IPipelineBehavior<RouteState.ChangeRouteActionSet.Action, Unit>
{
  public ValueTask<Unit> Handle
  (
    RouteState.ChangeRouteActionSet.Action request,
    MessageHandlerDelegate<RouteState.ChangeRouteActionSet.Action, Unit> next,
    CancellationToken cancellationToken
  )
  {
    ArgumentNullException.ThrowIfNull(request);
    ArgumentNullException.ThrowIfNull(next);
    string path = NavigationMatch.AppPath(navigationManager, request.NewRoute);
    return next(path == request.NewRoute ? request : new RouteState.ChangeRouteActionSet.Action(path), cancellationToken);
  }
}
