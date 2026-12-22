#region Purpose
// Render TimeWarpPage with HtmlRenderer and pin the optional description and actions slots.
#endregion

#region Design
// Static render over StaticRenderHost, the SPA's TimeWarp.State container shared with
// DesignSystemPage_Should_. The shell's children (nav, profile, WebMCP surface, passkey prompt)
// resolve from that container; JS import throws so the WebMCP publish treats the browser API as
// absent. CascadingAuthenticationState wraps the page because Profile's AuthorizeView requires
// it and the shell does not host that cascade itself (Routes does).
// Neither slot leaves the title, breadcrumb, and body in page order with no header row.
// A blank title still renders a set description or actions and omits the heading.
// Scope attributes change when the stylesheet changes, so the empty-slot contract is that
// structure, not a byte-for-byte snapshot.
// HtmlRenderer reports RendererInfo.Name "Static", so the footer case pins the Static icon slot,
// its aria-label, and the inline tooltip; RenderModeBadge_Should_ pins the other modes.
// Before a profile snapshot the shell card keeps the initials circle. Once the snapshot
// arrives, that card renders the snapshot avatar as a decorative image.
#endregion

namespace TimeWarpPageRender_;

[TestTag("Unit")]
internal partial class TimeWarpPage_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<TimeWarpPage_Should_>();

  public static async Task Render_Title_And_Body_Without_Header_Slots()
  {
    string html = await RenderAsync(new Dictionary<string, object>
    {
      ["Title"] = "Staff",
      ["ChildContent"] = Text("Page body")
    });

    html.ShouldNotContain("twe-page__header");
    html.ShouldNotContain("twe-page__description");
    html.ShouldNotContain("twe-page__actions");
    StaticRenderHost.Title(html).ShouldBe("Staff");
    html.ShouldContain("twe-page__crumbs");
    html.ShouldContain("Page body");
    int titleAt = html.IndexOf("twe-page__title", StringComparison.Ordinal);
    int crumbsAt = html.IndexOf("twe-page__crumbs", StringComparison.Ordinal);
    int bodyAt = html.IndexOf("twe-page__body", StringComparison.Ordinal);
    int contentAt = html.IndexOf("Page body", StringComparison.Ordinal);
    titleAt.ShouldBeGreaterThan(-1);
    crumbsAt.ShouldBeGreaterThan(titleAt);
    bodyAt.ShouldBeGreaterThan(crumbsAt);
    contentAt.ShouldBeGreaterThan(bodyAt);
    StaticRenderHost.CountOpen(html, "h1").ShouldBe(1);
  }

  public static async Task Show_Description_When_Set_And_Omit_It_When_Unset()
  {
    string shown = await RenderAsync(new Dictionary<string, object>
    {
      ["Title"] = "Staff",
      ["Description"] = Text("Manage the team."),
      ["ChildContent"] = Text("Page body")
    });

    shown.ShouldContain("twe-page__header");
    shown.ShouldContain("twe-page__description");
    shown.ShouldContain("Manage the team.");
    shown.ShouldNotContain("twe-page__actions");
    StaticRenderHost.Title(shown).ShouldBe("Staff");

    string hidden = await RenderAsync(new Dictionary<string, object>
    {
      ["Title"] = "Staff",
      ["Actions"] = Mark("PageAction", "Add item"),
      ["ChildContent"] = Text("Page body")
    });

    hidden.ShouldNotContain("twe-page__description");
    hidden.ShouldNotContain("Manage the team.");
  }

  public static async Task Show_Actions_When_Set_And_Omit_Them_When_Unset()
  {
    string shown = await RenderAsync(new Dictionary<string, object>
    {
      ["Title"] = "Staff",
      ["Actions"] = Mark("PageAction", "Add item"),
      ["ChildContent"] = Text("Page body")
    });

    shown.ShouldContain("twe-page__header");
    shown.ShouldContain("twe-page__actions");
    shown.ShouldContain("data-qa=\"PageAction\"");
    shown.ShouldContain("Add item");

    string hidden = await RenderAsync(new Dictionary<string, object>
    {
      ["Title"] = "Staff",
      ["Description"] = Text("Manage the team."),
      ["ChildContent"] = Text("Page body")
    });

    hidden.ShouldNotContain("twe-page__actions");
    hidden.ShouldNotContain("data-qa=\"PageAction\"");
  }

  public static async Task Keep_Description_And_Actions_When_The_Title_Is_Blank()
  {
    string html = await RenderAsync(new Dictionary<string, object>
    {
      ["Title"] = "   ",
      ["Description"] = Text("Manage the team."),
      ["Actions"] = Mark("PageAction", "Add item"),
      ["ChildContent"] = Text("Page body")
    });

    html.ShouldContain("twe-page__header");
    html.ShouldContain("twe-page__description");
    html.ShouldContain("Manage the team.");
    html.ShouldContain("twe-page__actions");
    html.ShouldContain("data-qa=\"PageAction\"");
    html.ShouldContain("Add item");
    html.ShouldNotContain("twe-page__title");
    StaticRenderHost.CountOpen(html, "h1").ShouldBe(0);

    string actionsOnly = await RenderAsync(new Dictionary<string, object>
    {
      ["Title"] = "",
      ["Actions"] = Mark("PageAction", "Add item"),
      ["ChildContent"] = Text("Page body")
    });

    actionsOnly.ShouldContain("twe-page__header");
    actionsOnly.ShouldContain("twe-page__actions");
    actionsOnly.ShouldContain("Add item");
    actionsOnly.ShouldNotContain("twe-page__description");
    actionsOnly.ShouldNotContain("twe-page__title");
    StaticRenderHost.CountOpen(actionsOnly, "h1").ShouldBe(0);
  }

  public static async Task Render_Exactly_One_H1_With_Slots_And_A_Section_Header()
  {
    string html = await RenderAsync(new Dictionary<string, object>
    {
      ["Title"] = "Staff",
      ["Description"] = Text("Manage the team."),
      ["Actions"] = Mark("PageAction", "Add item"),
      ["ChildContent"] = (RenderFragment)(renderTreeBuilder =>
      {
        renderTreeBuilder.OpenComponent<SectionHeader>(0);
        renderTreeBuilder.AddAttribute(1, "Title", "Reports");
        renderTreeBuilder.AddAttribute(2, "Subtitle", "Current period");
        renderTreeBuilder.CloseComponent();
      })
    });

    StaticRenderHost.CountOpen(html, "h1").ShouldBe(1);
    StaticRenderHost.Title(html).ShouldBe("Staff");
    StaticRenderHost.CountOpen(html, "h2").ShouldBe(1);
    html.ShouldContain("Reports");
    html.ShouldContain("Current period");
    html.ShouldContain("Manage the team.");
    html.ShouldContain("Add item");
  }

  public static async Task Render_The_Configured_Logo_On_The_App_Bar_And_The_Focused_Page()
  {
    BrandOptions defaultBrandOptions = new();
    string html = await RenderAsync(new Dictionary<string, object>
    {
      ["Title"] = "Staff",
      ["ChildContent"] = Text("Page body")
    }, defaultBrandOptions);

    html.ShouldContain("data-qa=\"BrandLogo\"");
    html.ShouldContain("src=\"" + defaultBrandOptions.LogoSrc + "\"");
    html.ShouldContain("alt=\"" + defaultBrandOptions.EffectiveLogoAlt + "\"");
    html.ShouldContain("width=\"" + defaultBrandOptions.LogoWidth.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\"");
    html.ShouldContain("height=\"" + defaultBrandOptions.LogoHeight.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\"");

    BrandOptions brandOptions = new()
    {
      LogoSrc = "https://cdn.example/mark.svg",
      LogoAlt = "Sample Product",
      LogoWidth = 80,
      LogoHeight = 32
    };
    string custom = await RenderAsync
    (
      new Dictionary<string, object>
      {
        ["Title"] = "Staff",
        ["ChildContent"] = Text("Page body")
      },
      brandOptions
    );
    custom.ShouldContain("src=\"" + brandOptions.LogoSrc + "\"");
    custom.ShouldContain("alt=\"" + brandOptions.EffectiveLogoAlt + "\"");
    custom.ShouldContain("width=\"" + brandOptions.LogoWidth.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\"");
    custom.ShouldContain("height=\"" + brandOptions.LogoHeight.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\"");

    string focused = await RenderFocusedAsync(brandOptions);
    focused.ShouldContain("twe-focused__logo");
    focused.ShouldContain("src=\"" + brandOptions.LogoSrc + "\"");
    focused.ShouldContain("alt=\"" + brandOptions.EffectiveLogoAlt + "\"");
    focused.ShouldContain("width=\"" + brandOptions.LogoWidth.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\"");
    focused.ShouldContain("height=\"" + brandOptions.LogoHeight.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\"");
    focused.ShouldContain("data-qa=\"BrandLogo\"");
  }

  public static async Task Keep_The_Palette_Search_And_Omit_The_Signed_Out_User_Card()
  {
    string html = await RenderAsync(new Dictionary<string, object>
    {
      ["Title"] = "Staff",
      ["ChildContent"] = Text("Page body")
    });

    html.ShouldContain("twe-appbar__search");
    html.ShouldContain("Search pages and commands (Ctrl-K)");
    html.ShouldContain("data-command-palette-trigger");
    html.ShouldContain("aria-label=\"Primary\"");
    html.ShouldNotContain("aria-label=\"Pinned\"");
    html.ShouldNotContain("twe-user-card");
    html.ShouldNotContain("data-qa=\"ShellUserCard\"");
  }

  public static async Task Keep_External_In_The_Primary_Nav()
  {
    string html = await RenderAsync(new Dictionary<string, object>
    {
      ["Title"] = "Staff",
      ["ChildContent"] = Text("Page body")
    });

    const string label = "aria-label=\"Primary\"";
    int start = html.IndexOf(label, StringComparison.Ordinal);
    int close = html.IndexOf("</nav>", start, StringComparison.Ordinal);
    int external = html.IndexOf("https://thefreezeteam.com/", StringComparison.Ordinal);
    start.ShouldBeGreaterThanOrEqualTo(0);
    close.ShouldBeGreaterThan(start);
    external.ShouldBeGreaterThan(start);
    external.ShouldBeLessThan(close);
    html[start..close].ShouldContain("https://github.com/TimeWarpEngineering/timewarp-architecture");
    html.ShouldNotContain("aria-label=\"Pinned\"");
    html.ShouldNotContain("twe-nav--pin");
  }

  public static async Task Omit_The_Search_Field_When_SearchMode_Is_Hidden()
  {
    string html = await RenderAsync(new Dictionary<string, object>
    {
      ["Title"] = "Staff",
      ["SearchMode"] = ShellSearchMode.Hidden,
      ["ChildContent"] = Text("Page body")
    });

    html.ShouldNotContain("twe-appbar__search");
    html.ShouldNotContain("Search pages and commands (Ctrl-K)");
    html.ShouldNotContain("data-command-palette-trigger");
  }

  public static async Task Render_A_Custom_Search_Fragment_Without_The_Palette_Field()
  {
    string html = await RenderAsync(new Dictionary<string, object>
    {
      ["Title"] = "Staff",
      ["SearchMode"] = ShellSearchMode.Custom,
      ["Search"] = Mark("CustomSearch", "Find a person"),
      ["ChildContent"] = Text("Page body")
    });

    html.ShouldContain("twe-appbar__search");
    html.ShouldContain("data-qa=\"CustomSearch\"");
    html.ShouldContain("Find a person");
    html.ShouldNotContain("Search pages and commands (Ctrl-K)");
    html.ShouldNotContain("data-command-palette-trigger");
  }

  public static async Task Omit_A_Custom_Search_Slot_When_The_Fragment_Is_Unset()
  {
    string html = await RenderAsync(new Dictionary<string, object>
    {
      ["Title"] = "Staff",
      ["SearchMode"] = ShellSearchMode.Custom,
      ["ChildContent"] = Text("Page body")
    });

    html.ShouldNotContain("twe-appbar__search");
    html.ShouldNotContain("data-command-palette-trigger");
  }

  public static async Task Render_A_User_Card_Fragment_In_Place_Of_The_Default()
  {
    string html = await RenderAsync(new Dictionary<string, object>
    {
      ["Title"] = "Staff",
      ["UserCard"] = Mark("SlotUserCard", "Slot person"),
      ["ChildContent"] = Text("Page body")
    });

    html.ShouldContain("twe-nav-column__user");
    html.ShouldContain("data-qa=\"SlotUserCard\"");
    html.ShouldContain("Slot person");
    html.ShouldNotContain("data-qa=\"ShellUserCard\"");
  }

  public static async Task Render_The_Render_Mode_As_An_Icon_With_A_Tooltip()
  {
    string html = await RenderAsync(new Dictionary<string, object> { ["Title"] = "Staff" });

    int slotAt = html.IndexOf("data-qa=\"RenderMode\"", StringComparison.Ordinal);
    slotAt.ShouldBeGreaterThan(-1, "footer rendered no render-mode slot");
    int start = html.LastIndexOf('<', slotAt, StringComparison.Ordinal);
    int close = html.IndexOf("</span>", slotAt, StringComparison.Ordinal);
    string slot = html.Substring(start, close - start);
    slot.ShouldContain("twe-footer__mode");
    slot.ShouldNotContain("twe-footer__mode--fade");
    slot.ShouldContain("data-mode=\"Static\"");
    slot.ShouldContain("role=\"img\"");
    slot.ShouldContain("aria-label=\"Rendering: Static. Pre-rendered page, not yet interactive.\"");
    slot.ShouldContain("<svg");
    html.ShouldContain("anchor=\"twe-render-mode\"");
    html.ShouldContain("Pre-rendered page, not yet interactive.");
  }

  public static async Task Render_A_Static_User_Card_For_A_Signed_In_Person_Without_Profile_Permission()
  {
    ClaimsPrincipal userClaimsPrincipal = new(new ClaimsIdentity(
      [new Claim(ClaimTypes.Name, "Ada Lovelace")],
      authenticationType: "Test"));

    string html = await RenderAsync
    (
      new Dictionary<string, object>
      {
        ["Title"] = "Staff",
        ["ChildContent"] = Text("Page body")
      },
      userClaimsPrincipal: userClaimsPrincipal
    );

    string root = UserCardTag(html);
    root.ShouldStartWith("<div ");
    root.ShouldContain("twe-user-card");
    root.ShouldContain("data-qa=\"ShellUserCard\"");
    root.ShouldNotContain("href");
    html.ShouldContain("Ada Lovelace");
  }

  public static async Task Make_The_User_Card_A_Button_When_The_Profile_Policy_Allows_It()
  {
    ClaimsIdentity claimsIdentity = new("Test");
    claimsIdentity.AddClaim(new Claim(ClaimTypes.Name, "Ada Lovelace"));
    claimsIdentity.AddClaim(new Claim(PermissionIds.ClaimType, PermissionIds.ProfileRead));

    string html = await RenderAsync
    (
      new Dictionary<string, object>
      {
        ["Title"] = "Staff",
        ["ChildContent"] = Text("Page body")
      },
      userClaimsPrincipal: new ClaimsPrincipal(claimsIdentity)
    );

    string root = UserCardTag(html);
    root.ShouldStartWith("<button ");
    root.ShouldNotContain("href");
    root.ShouldContain("data-qa=\"ShellUserCard\"");
    html.ShouldContain("Ada Lovelace");
    html.ShouldNotContain("title=\"GitHub\"");
  }

  public static async Task Show_The_Profile_Alias_When_It_Arrives_After_The_First_Render()
  {
    ClaimsPrincipal userClaimsPrincipal = new(new ClaimsIdentity(
      [new Claim(ClaimTypes.Name, "Ada Lovelace")],
      authenticationType: "Test"));

    await using ServiceProvider serviceProvider = StaticRenderHost.CreateServices(new BrandOptions(), userClaimsPrincipal).BuildServiceProvider();
    await using HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    HtmlRootComponent htmlRootComponent = await htmlRenderer.Dispatcher.InvokeAsync(() =>
      htmlRenderer.RenderComponentAsync<ShellHost>(ParameterView.FromDictionary(new Dictionary<string, object?>
      {
        ["PageParameters"] = new Dictionary<string, object>
        {
          ["Title"] = "Staff",
          ["ChildContent"] = Text("Page body")
        }
      })));

    string first = WebUtility.HtmlDecode(await htmlRenderer.Dispatcher.InvokeAsync(htmlRootComponent.ToHtmlString));
    first.ShouldContain("Ada Lovelace");
    first.ShouldNotContain("Countess");
    first.ShouldContain("twe-avatar");
    first.ShouldNotContain("twe-user-card__avatar");

    ProfileState profileState = serviceProvider.GetRequiredService<IStore>().GetState<ProfileState>();
    SetProperty(
      profileState,
      nameof(ProfileState.ProfileResponse),
      new GetProfile.Response(
        displayName: "Countess",
        email: "ada@example.test",
        language: "en-US",
        region: "US",
        theme: "system",
        notifications: false,
        avatar: ProfileState.FallbackAvatar));
    await htmlRenderer.Dispatcher.InvokeAsync(() =>
      serviceProvider.GetRequiredService<Subscriptions>().ReRenderSubscribers<ProfileState>());

    string second = "";
    DateTime deadline = DateTime.UtcNow.AddSeconds(2);
    while (DateTime.UtcNow < deadline)
    {
      second = WebUtility.HtmlDecode(await htmlRenderer.Dispatcher.InvokeAsync(htmlRootComponent.ToHtmlString));
      if (second.Contains("Countess", StringComparison.Ordinal))
      {
        break;
      }

      await Task.Delay(20);
    }

    second.ShouldContain("Countess");
    second.ShouldContain("ada@example.test");
    second.ShouldNotContain("Ada Lovelace");
    second.ShouldContain("class=\"twe-user-card__avatar\"");
    second.ShouldContain("alt=\"\"");
    second.ShouldContain("aria-hidden=\"true\"");
    second.ShouldContain(ProfileState.FallbackAvatar);
    second.ShouldNotContain("twe-avatar");
  }

  public static async Task Omit_The_User_Card_When_ShowUserCard_Is_False()
  {
    ClaimsPrincipal userClaimsPrincipal = new(new ClaimsIdentity(
      [new Claim(ClaimTypes.Name, "Ada Lovelace")],
      authenticationType: "Test"));

    string html = await RenderAsync
    (
      new Dictionary<string, object>
      {
        ["Title"] = "Staff",
        ["ShowUserCard"] = false,
        ["ChildContent"] = Text("Page body")
      },
      userClaimsPrincipal: userClaimsPrincipal
    );

    html.ShouldNotContain("twe-user-card");
    html.ShouldNotContain("data-qa=\"ShellUserCard\"");
    html.ShouldNotContain("Ada Lovelace");
  }
}
