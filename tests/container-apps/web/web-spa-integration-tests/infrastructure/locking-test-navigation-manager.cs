#region Purpose
// Headless NavigationManager that accepts a location-changing handler registration.
#endregion

#region Design
// Task 542. RegisterLocationChangingHandler calls SetNavigationLockState, and the base
// implementation throws until a manager overrides it. TestNavigationManager stays as it is:
// its NavigateToCore still does not notify location-changing handlers, so the unsaved-changes
// tests call HandleLocationChangingAsync directly. This manager is registered only by those
// tests, in place of TestNavigationManager, so the listener can be constructed. NavigateToCore
// matches the headless stub so ChangeRoute during a save still updates the URI.
#endregion

namespace TimeWarp.Architecture.Web.Spa.Integration.Tests.Infrastructure;

using Microsoft.AspNetCore.Components;

internal sealed class LockingTestNavigationManager : NavigationManager
{
  public LockingTestNavigationManager()
  {
    Initialize("http://localhost/", "http://localhost/");
  }

  protected override void NavigateToCore(string uri, NavigationOptions options)
  {
    Uri = ToAbsoluteUri(uri).ToString();
    NotifyLocationChanged(isInterceptedLink: false);
  }

  protected override void SetNavigationLockState(bool value)
  {
  }
}
