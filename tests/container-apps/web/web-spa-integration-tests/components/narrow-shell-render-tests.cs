#region Purpose
// Render and state proof for tasks 552 and 557: narrow-screen menu button, BrandOptions icon source,
// mobile search button, profile-menu theme toggle, nav drawer state actions, and policy-filtered
// footer placement links in TimeWarpPage.
#endregion

#region Design
// Uses StaticRenderHost and HtmlRenderer to verify the shell's narrow-screen markup contract
// without launching a browser, and verifies ApplicationState.OpenNavDrawer / CloseNavDrawer
// leave HasShellNavChoice and IsMenuExpanded untouched.
#endregion

namespace NarrowShellRender_;

using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.Extensions.Logging;
using TimeWarp.Architecture;
using TimeWarp.Architecture.Components;
using TimeWarp.Architecture.Configuration;
using TimeWarp.Architecture.Features;
using TimeWarp.Architecture.Features.Applications;

[TestTag("Unit")]
internal sealed class NarrowShell_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<NarrowShell_Should_>();

  public static async Task Render_Menu_Button_Icon_Logo_Search_Button_And_Profile_Theme_Toggle()
  {
    BrandOptions brand = new()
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
        ["ChildContent"] = (RenderFragment)(builder => builder.AddContent(0, "Page body"))
      },
      brand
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
        ["ChildContent"] = (RenderFragment)(builder => builder.AddContent(0, "Page body"))
      }
    );

    html.ShouldNotContain("data-qa=\"SearchButton\"");
  }

  public static async Task Render_Footer_Links_Only_For_Permitted_Principals_And_Keep_RenderMode_Badge()
  {
    ClaimsPrincipal signedInWithFeedback = new(new ClaimsIdentity(
      [
        new Claim("sub", Guid.NewGuid().ToString()),
        new Claim(PermissionIds.ClaimType, PermissionIds.FeedbackFileSelf),
      ],
      authenticationType: "test"));

    ClaimsPrincipal signedInWithoutFeedback = new(new ClaimsIdentity(
      [
        new Claim("sub", Guid.NewGuid().ToString()),
        new Claim(PermissionIds.ClaimType, PermissionIds.DeveloperAccess),
      ],
      authenticationType: "test"));

    Dictionary<string, object> pageParameters = new()
    {
      ["Title"] = "Home",
      ["ChildContent"] = (RenderFragment)(builder => builder.AddContent(0, "Page body"))
    };

    string signedInHtml = await RenderAsync(pageParameters, user: signedInWithFeedback);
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

    string withoutPermissionHtml = await RenderAsync(pageParameters, user: signedInWithoutFeedback);
    withoutPermissionHtml.ShouldContain("data-qa=\"RenderMode\"");
    withoutPermissionHtml.ShouldContain("data-qa=\"FooterNav\"");
    withoutPermissionHtml.ShouldContain("href=\"/SiteMap\"");
    withoutPermissionHtml.ShouldNotContain("href=\"/Feedback\"");

    string signedOutHtml = await RenderAsync(pageParameters, user: null);
    signedOutHtml.ShouldContain("data-qa=\"RenderMode\"");
    signedOutHtml.ShouldContain("data-qa=\"FooterNav\"");
    signedOutHtml.ShouldContain("href=\"/SiteMap\"");
    signedOutHtml.ShouldNotContain("href=\"/Feedback\"");

    // When a principal may open none of the footer's pages, the link row is omitted and the badge stays.
    string zeroFooterHtml = await RenderAsync(pageParameters, user: null, denyAllFooterPolicies: true);
    zeroFooterHtml.ShouldContain("data-qa=\"RenderMode\"");
    zeroFooterHtml.ShouldNotContain("data-qa=\"FooterNav\"");
    zeroFooterHtml.ShouldNotContain("data-qa=\"FooterLink\"");
  }

  public static async Task Open_And_Close_Nav_Drawer_Without_Changing_Desktop_Shell_Nav_Choice()
  {
    await using ServiceProvider provider = StaticRenderHost.CreateServices(new BrandOptions(), user: null).BuildServiceProvider();
    IStore store = provider.GetRequiredService<IStore>();
    ApplicationState initial = store.GetState<ApplicationState>();

    initial.IsNavDrawerOpen.ShouldBeFalse();
    initial.HasShellNavChoice.ShouldBeFalse();
    initial.IsMenuExpanded.ShouldBeTrue();

    await initial.OpenNavDrawer();
    ApplicationState opened = store.GetState<ApplicationState>();
    opened.IsNavDrawerOpen.ShouldBeTrue();
    opened.HasShellNavChoice.ShouldBeFalse();
    opened.IsMenuExpanded.ShouldBeTrue();

    await opened.CloseNavDrawer();
    ApplicationState closed = store.GetState<ApplicationState>();
    closed.IsNavDrawerOpen.ShouldBeFalse();
    closed.HasShellNavChoice.ShouldBeFalse();
    closed.IsMenuExpanded.ShouldBeTrue();
  }

  private static async Task<string> RenderAsync
  (
    Dictionary<string, object> parameters,
    BrandOptions? brand = null,
    ClaimsPrincipal? user = null,
    bool denyAllFooterPolicies = false
  )
  {
    ServiceCollection services = StaticRenderHost.CreateServices(brand ?? new BrandOptions(), user);
    if (denyAllFooterPolicies)
    {
      services.AddScoped<IAuthorizationService, DenyAllAuthorizationService>();
    }

    await using ServiceProvider provider = services.BuildServiceProvider();
    await using HtmlRenderer renderer = new(provider, provider.GetRequiredService<ILoggerFactory>());
    string html = await renderer.Dispatcher.InvokeAsync(async () =>
    {
      Dictionary<string, object?> hostParameters = new()
      {
        ["PageParameters"] = parameters
      };
      HtmlRootComponent root = await renderer.RenderComponentAsync<ShellHost>(ParameterView.FromDictionary(hostParameters));
      await root.QuiescenceTask;
      return root.ToHtmlString();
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
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(child =>
      {
        child.OpenComponent<TimeWarpPage>(0);
        child.AddMultipleAttributes(1, PageParameters);
        child.CloseComponent();
      }));
      builder.CloseComponent();
    }
  }
}
