#region Purpose
// Render and state proof: narrow-screen menu button, BrandOptions icon source,
// mobile search button, profile-menu theme toggle, nav drawer state actions, and policy-filtered
// footer placement links in TimeWarpPage.
#endregion

#region Design
// Uses StaticRenderHost and HtmlRenderer to verify the shell's narrow-screen markup contract
// without launching a browser, and verifies ApplicationState.OpenNavDrawer / CloseNavDrawer
// leave HasShellNavChoice and IsMenuExpanded untouched.
#endregion

namespace NarrowShellRender_;

[TestTag("Unit")]
internal sealed class NarrowShell_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<NarrowShell_Should_>();

  public static async Task Render_Menu_Button_Icon_Logo_Search_Button_And_Profile_Theme_Toggle()
  {
    BrandOptions brandOptions = new()
    {
      LogoSrc = "https://cdn.example/lockup.svg",
      Icon192Src = "https://cdn.example/mark-192.png",
      LogoAlt = "Sample Product",
      LogoWidth = 180,
      LogoHeight = 40
    };

    string html = await RenderAsync
    (
      new Dictionary<string, object>
      {
        ["Title"] = "Staff",
        ["ChildContent"] = (RenderFragment)(renderTreeBuilder => renderTreeBuilder.AddContent(0, "Page body"))
      },
      brandOptions
    );

    html.ShouldContain("data-qa=\"NavMenuButton\"");
    html.ShouldContain("aria-expanded=\"false\"");
    html.ShouldContain("aria-label=\"Open navigation menu\"");
    html.ShouldContain("<picture");
    html.ShouldContain("media=\"(max-width: 879px)\"");
    html.ShouldContain("srcset=\"https://cdn.example/mark-192.png\"");
    html.ShouldContain("data-qa=\"SearchButton\"");
    html.ShouldContain("aria-label=\"Search pages and commands\"");
    html.ShouldContain("data-qa=\"ProfileMenuTrigger\"");
    html.ShouldContain("data-qa=\"ProfileThemeToggle\"");
  }

  public static async Task Omit_Search_Button_When_SearchMode_Is_Hidden()
  {
    string html = await RenderAsync
    (
      new Dictionary<string, object>
      {
        ["Title"] = "Staff",
        ["SearchMode"] = ShellSearchMode.Hidden,
        ["ChildContent"] = (RenderFragment)(renderTreeBuilder => renderTreeBuilder.AddContent(0, "Page body"))
      }
    );

    html.ShouldNotContain("data-qa=\"SearchButton\"");
  }

  public static async Task Render_Footer_Links_Only_For_Permitted_Principals_And_Keep_RenderMode_Badge()
  {
    ClaimsPrincipal signedInWithFeedbackClaimsPrincipal = new(new ClaimsIdentity(
      [
        new Claim("sub", Guid.NewGuid().ToString()),
        new Claim(PermissionIds.ClaimType, PermissionIds.FeedbackFileSelf),
      ],
      authenticationType: "test"));

    ClaimsPrincipal signedInWithoutFeedbackClaimsPrincipal = new(new ClaimsIdentity(
      [
        new Claim("sub", Guid.NewGuid().ToString()),
        new Claim(PermissionIds.ClaimType, PermissionIds.DeveloperAccess),
      ],
      authenticationType: "test"));

    Dictionary<string, object> pageParameters = new()
    {
      ["Title"] = "Home",
      ["ChildContent"] = (RenderFragment)(renderTreeBuilder => renderTreeBuilder.AddContent(0, "Page body"))
    };

    string signedInHtml = await RenderAsync(pageParameters, userClaimsPrincipal: signedInWithFeedbackClaimsPrincipal);
    signedInHtml.ShouldContain("data-qa=\"RenderMode\"");
    signedInHtml.ShouldContain("data-qa=\"FooterNav\"");
    signedInHtml.ShouldContain("aria-label=\"Footer\"");
    signedInHtml.ShouldContain("href=\"/SiteMap\"");
    signedInHtml.ShouldContain("data-qa=\"FooterLink\">Site map</a>");
#if postgres
    signedInHtml.ShouldContain("href=\"/Feedback\"");
    signedInHtml.ShouldContain("data-qa=\"FooterLink\">Feedback</a>");
    signedInHtml.IndexOf("href=\"/Feedback\"", StringComparison.Ordinal)
      .ShouldBeLessThan(signedInHtml.IndexOf("href=\"/SiteMap\"", StringComparison.Ordinal));
#else
    signedInHtml.ShouldNotContain("href=\"/Feedback\"");
#endif

    string withoutPermissionHtml = await RenderAsync(pageParameters, userClaimsPrincipal: signedInWithoutFeedbackClaimsPrincipal);
    withoutPermissionHtml.ShouldContain("data-qa=\"RenderMode\"");
    withoutPermissionHtml.ShouldContain("data-qa=\"FooterNav\"");
    withoutPermissionHtml.ShouldContain("href=\"/SiteMap\"");
    withoutPermissionHtml.ShouldNotContain("href=\"/Feedback\"");

    string signedOutHtml = await RenderAsync(pageParameters, userClaimsPrincipal: null);
    signedOutHtml.ShouldContain("data-qa=\"RenderMode\"");
    signedOutHtml.ShouldContain("data-qa=\"FooterNav\"");
    signedOutHtml.ShouldContain("href=\"/SiteMap\"");
    signedOutHtml.ShouldNotContain("href=\"/Feedback\"");

    string zeroFooterHtml = await RenderAsync(pageParameters, userClaimsPrincipal: null, denyAllFooterPolicies: true);
    zeroFooterHtml.ShouldContain("data-qa=\"RenderMode\"");
    zeroFooterHtml.ShouldNotContain("data-qa=\"FooterNav\"");
    zeroFooterHtml.ShouldNotContain("data-qa=\"FooterLink\"");
  }

  public static async Task Open_And_Close_Nav_Drawer_Without_Changing_Desktop_Shell_Nav_Choice()
  {
    await using ServiceProvider serviceProvider = StaticRenderHost.CreateServices(new BrandOptions(), userClaimsPrincipal: null).BuildServiceProvider();
    IStore store = serviceProvider.GetRequiredService<IStore>();
    ApplicationState initialApplicationState = store.GetState<ApplicationState>();

    initialApplicationState.IsNavDrawerOpen.ShouldBeFalse();
    initialApplicationState.HasShellNavChoice.ShouldBeFalse();
    initialApplicationState.IsMenuExpanded.ShouldBeTrue();

    await initialApplicationState.OpenNavDrawer();
    ApplicationState openedApplicationState = store.GetState<ApplicationState>();
    openedApplicationState.IsNavDrawerOpen.ShouldBeTrue();
    openedApplicationState.HasShellNavChoice.ShouldBeFalse();
    openedApplicationState.IsMenuExpanded.ShouldBeTrue();

    await openedApplicationState.CloseNavDrawer();
    ApplicationState closedApplicationState = store.GetState<ApplicationState>();
    closedApplicationState.IsNavDrawerOpen.ShouldBeFalse();
    closedApplicationState.HasShellNavChoice.ShouldBeFalse();
    closedApplicationState.IsMenuExpanded.ShouldBeTrue();
  }

  private static async Task<string> RenderAsync
  (
    Dictionary<string, object> parameters,
    BrandOptions? brandOptions = null,
    ClaimsPrincipal? userClaimsPrincipal = null,
    bool denyAllFooterPolicies = false
  )
  {
    ServiceCollection serviceCollection = StaticRenderHost.CreateServices(brandOptions ?? new BrandOptions(), userClaimsPrincipal);
    if (denyAllFooterPolicies)
    {
      serviceCollection.AddScoped<IAuthorizationService, DenyAllAuthorizationService>();
    }

    await using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    await using HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    string html = await htmlRenderer.Dispatcher.InvokeAsync(async () =>
    {
      Dictionary<string, object?> hostParameters = new()
      {
        ["PageParameters"] = parameters
      };
      HtmlRootComponent htmlRootComponent = await htmlRenderer.RenderComponentAsync<ShellHost>(ParameterView.FromDictionary(hostParameters));
      await htmlRootComponent.QuiescenceTask;
      return htmlRootComponent.ToHtmlString();
    });
    return WebUtility.HtmlDecode(html);
  }

  private sealed class DenyAllAuthorizationService : IAuthorizationService
  {
    public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements) =>
      Task.FromResult(AuthorizationResult.Failed());

    public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName) =>
      Task.FromResult(AuthorizationResult.Failed());
  }

  private sealed class ShellHost : ComponentBase
  {
    [Parameter] public Dictionary<string, object> PageParameters { get; set; } = new();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<CascadingAuthenticationState>(0);
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(childRenderTreeBuilder =>
      {
        childRenderTreeBuilder.OpenComponent<TimeWarpPage>(0);
        childRenderTreeBuilder.AddMultipleAttributes(1, PageParameters);
        childRenderTreeBuilder.CloseComponent();
      }));
      builder.CloseComponent();
    }
  }
}
