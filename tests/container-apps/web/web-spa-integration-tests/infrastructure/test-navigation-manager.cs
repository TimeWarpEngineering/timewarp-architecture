#region Purpose
// Headless NavigationManager for the SPA test host: NavigateTo updates Uri and raises LocationChanged.
#endregion

#region Design
// The SPA host has no renderer, so Blazor's WebAssembly/remote NavigationManager is unavailable.
// RouteState.ChangeRoute's handler and NotificationState.NavigationListener both take
// NavigationManager; this stub lets a test drive a real route change through the state
// pipeline and observe LocationChanged subscribers.
// Registered scoped so the handler and the listener share one instance per SpaTestScope.
#endregion

namespace TimeWarp.Architecture.Web.Spa.Integration.Tests.Infrastructure;

internal sealed class TestNavigationManager : NavigationManager
{
  public TestNavigationManager(string baseUri = "http://localhost/")
  {
    Initialize(baseUri, baseUri);
  }

  protected override void NavigateToCore(string uri, NavigationOptions options)
  {
    Uri = ToAbsoluteUri(uri).ToString();
    NotifyLocationChanged(isInterceptedLink: false);
  }
}
