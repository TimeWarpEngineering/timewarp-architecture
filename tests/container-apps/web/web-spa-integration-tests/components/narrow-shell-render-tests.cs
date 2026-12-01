#region Purpose
// Render and state proof for task 552: narrow-screen menu button, BrandOptions icon source,
// mobile search button, profile-menu theme toggle, and nav drawer state actions.
#endregion

#region Design
// Uses StaticRenderHost and HtmlRenderer to verify the shell's narrow-screen markup contract
// without launching a browser, and verifies ApplicationState.OpenNavDrawer / CloseNavDrawer
// leave HasShellNavChoice and IsMenuExpanded untouched.
#endregion

namespace NarrowShellRender_;

using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;
using TimeWarp.Architecture;
using TimeWarp.Architecture.Components;
using TimeWarp.Architecture.Configuration;
using TimeWarp.Architecture.Features.Applications;

[TestTag("Unit")]
public sealed class NarrowShell_Should_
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
    ClaimsPrincipal? user = null
  )
  {
    await using ServiceProvider provider = StaticRenderHost.CreateServices(brand ?? new BrandOptions(), user).BuildServiceProvider();
    await using HtmlRenderer renderer = new(provider, provider.GetRequiredService<ILoggerFactory>());
    string html = await renderer.Dispatcher.InvokeAsync(async () =>
    {
      Dictionary<string, object?> hostParameters = new()
      {
        ["PageParameters"] = parameters
      };
      return (await renderer.RenderComponentAsync<ShellHost>(ParameterView.FromDictionary(hostParameters))).ToHtmlString();
    });
    return WebUtility.HtmlDecode(html);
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
