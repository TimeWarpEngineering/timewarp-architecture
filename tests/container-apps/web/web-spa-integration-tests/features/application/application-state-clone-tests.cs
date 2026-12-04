#region Purpose
// ApplicationState.Clone identity and value semantics under the SPA test host.
#endregion

#region Design
// CleanUpOnce: Session-owned: the Jaribu session hook disposes SpaSessionFixture; do not dispose here.
#endregion

namespace ApplicationState_;

[TestTag("Integration")]
internal class Clone_Should
{
  private static SpaSessionFixture? SpaSessionFixture;
  private static AspireSpaTestApplication? AspireSpaTestApplication;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Clone_Should>();

  public static async Task SetupOnce()
  {
    SpaSessionFixture = await SessionFixture.GetAsync<SpaSessionFixture>();
    AspireSpaTestApplication = new AspireSpaTestApplication(SpaSessionFixture.Inner);
  }

  public static Task CleanUpOnce()
  {
    SpaSessionFixture = null;
    AspireSpaTestApplication = null;
    return Task.CompletedTask;
  }

  public static Task Clone()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    ApplicationState applicationState = spaTestScope.Store.GetState<ApplicationState>();

    applicationState.Initialize(isMenuExpanded: false);

    ApplicationState cloneApplicationState = applicationState.Clone()!;

    applicationState.ShouldNotBeSameAs(cloneApplicationState);
    applicationState.IsMenuExpanded.ShouldBe(cloneApplicationState.IsMenuExpanded);
    cloneApplicationState.IsMenuExpanded.ShouldBeFalse();
    applicationState.Guid.ShouldNotBe(cloneApplicationState.Guid);
    return Task.CompletedTask;
  }
}
