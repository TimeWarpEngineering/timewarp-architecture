#region Purpose
// Verifies the generated web-spa PageRegistry lists the expected navigation destinations and only those.
#endregion

#region Design
// PageRegistry is the single destination source for NavMenu and the Ctrl-K palette.
// NavMenu renders the registry itself (NavigationDestinations), so this suite pins the registry contents themselves (including that every INavigationDestination type
// is registered, closing the hand-implemented-marker gap): the unconditional demo/product pages are present,
// parameterized and auth-ceremony pages are absent, and every entry is a well-formed static
// destination. Names are compared as strings so the test needs no per-slice usings.
// ContainsChildPath opens a category for a path under an item Url without making that item active.
// Match_Prefix_Only_When_A_Template_Has_A_Parameter: Role detail is its own non-navigable page, so the Roles list item stays an exact match.
// Include_Every_Navigation_Destination: a hand-written INavigationDestination without Navigable
// set would claim to be a destination and still be missing from the registry.
#endregion

namespace PageRegistry_;

[TestTag("Unit")]
internal class All_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<All_Should_>();

  private static string[] PageNames() => [.. PageRegistry.All.Select(static pageRegistryEntry => pageRegistryEntry.PageType.Name)];

  public static Task List_Expected_Destinations()
  {
    string[] names = PageNames();
    foreach (string expected in new[]
    {
      "HomePage", "SettingsPage", "AgentLinksPage", "ProfilePage",
      "RolesListPage", "PrincipalsPage", "AuthenticationPage", "DirectorySyncPage", "MicrosoftSetupPage",
#if postgres
      "FeedbackAdminListPage",
#endif
      "CounterPage", "ChatPage", "PasskeysPage",
      "DesignSystemPage", "TestPage", "ServicesPage", "ClaimsPage",
    })
    {
      names.ShouldContain(expected);
    }

    PageRegistry.All.Single(static pageRegistryEntry => pageRegistryEntry.PageType.Name == "CounterPage").RouteTemplate.ShouldBe("/Counter");
    return Task.CompletedTask;
  }

  public static Task Exclude_Parameterized_And_Ceremony_Pages()
  {
    string[] names = PageNames();
    foreach (string excluded in new[]
    {
      "TodoItemPage", "RoleDetailPage", "FeedbackAdminItemPage", "LoginPage", "LogoutPage", "ChooseMicrosoft365Page",
    })
    {
      names.ShouldNotContain(excluded);
    }

    return Task.CompletedTask;
  }

  public static Task Carry_Well_Formed_Static_Entries()
  {
    PageRegistry.All.ShouldNotBeEmpty();
    PageNames().ShouldBeUnique();
    foreach (PageRegistryEntry pageRegistryEntry in PageRegistry.All)
    {
      pageRegistryEntry.Url.ShouldBe(pageRegistryEntry.RouteTemplate, pageRegistryEntry.PageType.Name);
      pageRegistryEntry.RouteTemplate.ShouldNotContain("{", Case.Sensitive, pageRegistryEntry.PageType.Name);
      pageRegistryEntry.Title.ShouldNotBeNullOrWhiteSpace(pageRegistryEntry.PageType.Name);
      pageRegistryEntry.Description.ShouldNotBeNullOrWhiteSpace(pageRegistryEntry.PageType.Name);
      pageRegistryEntry.Policy.ShouldNotBeNullOrWhiteSpace(pageRegistryEntry.PageType.Name);
      typeof(INavigationDestination).IsAssignableFrom(pageRegistryEntry.PageType).ShouldBeTrue(pageRegistryEntry.PageType.Name);
    }

    PageRegistry.All.Single(static pageRegistryEntry => pageRegistryEntry.PageType.Name == "SettingsPage").Policy.ShouldBe(PermissionIds.SettingsRead);
    return Task.CompletedTask;
  }

  public static Task Keep_The_Design_System_On_Its_Static_Route_Only()
  {
    PageRegistryEntry designSystemPageRegistryEntry = PageRegistry.All.Single(static pageRegistryEntry => pageRegistryEntry.PageType.Name == "DesignSystemPage");
    designSystemPageRegistryEntry.RouteTemplate.ShouldBe("/DesignSystem");
    designSystemPageRegistryEntry.Url.ShouldBe("/DesignSystem");
    designSystemPageRegistryEntry.RouteTemplates.ShouldBe(["/DesignSystem", "/DesignSystem/{Part}"]);
    PageRegistry.All.ShouldNotContain(static pageRegistryEntry =>
      pageRegistryEntry.Url.StartsWith("/DesignSystem/", StringComparison.OrdinalIgnoreCase)
      || pageRegistryEntry.RouteTemplate.Contains("{Part}", StringComparison.Ordinal));
    return Task.CompletedTask;
  }

  public static Task Match_Prefix_Only_When_A_Template_Has_A_Parameter()
  {
    PageRegistryEntry designSystemPageRegistryEntry = PageRegistry.All.Single(static pageRegistryEntry => pageRegistryEntry.PageType.Name == "DesignSystemPage");
    PageRegistryEntry rolesPageRegistryEntry = PageRegistry.All.Single(static pageRegistryEntry => pageRegistryEntry.PageType.Name == "RolesListPage");
    PageRegistryEntry homePageRegistryEntry = PageRegistry.All.Single(static pageRegistryEntry => pageRegistryEntry.PageType.Name == "HomePage");
    NavigationMatch.For(designSystemPageRegistryEntry).ShouldBe(NavLinkMatch.Prefix);
    NavigationMatch.For(rolesPageRegistryEntry).ShouldBe(NavLinkMatch.All);
    NavigationMatch.For(homePageRegistryEntry).ShouldBe(NavLinkMatch.All);
    homePageRegistryEntry.RouteTemplate.ShouldBe("/");
    rolesPageRegistryEntry.RouteTemplates.ShouldBe(["/Admin/Roles"]);
    PageRegistry.All.ShouldAllBe(pageRegistryEntry =>
      pageRegistryEntry.PageType.Name == "DesignSystemPage"
      || pageRegistryEntry.RouteTemplates.All(template => !template.Contains('{', StringComparison.Ordinal)));
    return Task.CompletedTask;
  }

  public static Task Open_A_Group_On_A_Child_Of_An_Item_Without_Activating_It()
  {
    PageRegistryEntry rolesPageRegistryEntry = PageRegistry.All.Single(static pageRegistryEntry => pageRegistryEntry.Url == "/Admin/Roles");
    PageRegistryEntry principalsPageRegistryEntry = PageRegistry.All.Single(static pageRegistryEntry => pageRegistryEntry.Url == "/Admin/Principals");
    PageRegistryEntry homePageRegistryEntry = PageRegistry.All.Single(static pageRegistryEntry => pageRegistryEntry.Url == "/");
#if postgres
    PageRegistryEntry feedbackPageRegistryEntry = PageRegistry.All.Single(static pageRegistryEntry => pageRegistryEntry.Url == "/Admin/Feedback");
    PageRegistryEntry[] admin = [rolesPageRegistryEntry, principalsPageRegistryEntry, feedbackPageRegistryEntry];
#else
    PageRegistryEntry[] admin = [rolesPageRegistryEntry, principalsPageRegistryEntry];
#endif
    const string roleId = "11111111-1111-1111-1111-111111111111";

    NavigationMatch.For(rolesPageRegistryEntry).ShouldBe(NavLinkMatch.All);
    NavigationMatch.ContainsChildPath(admin, "/Admin/Roles/" + roleId).ShouldBeTrue();
    NavigationMatch.ContainsChildPath(PageRegistry.All, "/admin/entra-provisioning?guide=plan").ShouldBeTrue();
    PageRegistryEntry guidePageRegistryEntry = PageRegistry.All.Single(static pageRegistryEntry => pageRegistryEntry.Url == "/admin/microsoft-365");
    NavigationMatch.Destination(guidePageRegistryEntry, "admin/entra-provisioning?guide=start").ShouldBe("/admin/entra-provisioning?guide=start");
    NavigationMatch.Destination(guidePageRegistryEntry, "Admin/Authentication").ShouldBe("/admin/microsoft-365");
    NavigationMatch.ContainsChildPath(admin, "/Admin/Roles/New").ShouldBeTrue();
    NavigationMatch.ContainsChildPath(admin, "/Admin/Principals/" + roleId).ShouldBeTrue();
#if postgres
    NavigationMatch.ContainsChildPath(admin, "/Admin/Feedback/" + roleId).ShouldBeTrue();
#endif
    NavigationMatch.ContainsChildPath(admin, "/Admin/Roles").ShouldBeFalse();
    NavigationMatch.ContainsChildPath(admin, "/Admin/RolesExtra").ShouldBeFalse();
    NavigationMatch.ContainsChildPath([homePageRegistryEntry], "/Admin/Roles/" + roleId).ShouldBeFalse();
    NavigationMatch.ContainsChildPath(admin, "/admin/roles/" + roleId + "?x=1").ShouldBeTrue();
    NavigationMatch.ContainsChildPath(admin, "/ADMIN/ROLES/NEW").ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task Include_Every_Navigation_Destination()
  {
    Type[] registered = [.. PageRegistry.All.Select(static pageRegistryEntry => pageRegistryEntry.PageType)];
    foreach (Type destinationType in typeof(PageRegistry).Assembly.GetTypes()
      .Where(static currentType => currentType is { IsClass: true, IsAbstract: false } && typeof(INavigationDestination).IsAssignableFrom(currentType)))
    {
      registered.ShouldContain(destinationType, destinationType.Name);
    }

    return Task.CompletedTask;
  }
}
