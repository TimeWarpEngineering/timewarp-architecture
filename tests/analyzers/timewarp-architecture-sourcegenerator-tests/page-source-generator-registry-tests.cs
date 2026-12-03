#region Purpose
// Verifies PageRegistry (tasks 239-001, 556): Navigable = true opt-in, typed [Nav(NavGroup.X, Order = n)]
// placements, enum declaration group order, build errors (TWE009, TWE016–TWE020), descriptions, and agent actions.
#endregion

namespace TimeWarp.Architecture.SourceGenerator.Tests;

using Microsoft.CodeAnalysis;
using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using static TimeWarp.Architecture.SourceGenerator.Tests.PageSourceGeneratorTestFixture;

internal class PageSourceGenerator_Registry_Tests
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<PageSourceGenerator_Registry_Tests>();

  public static Task Should_List_Only_Navigable_Pages_In_Registry()
  {
    (string generated, ImmutableArray<Diagnostic> diagnostics) = Run("""
      namespace Test.Pages;
      public static class Policies
      {
        public const string SettingsEdit = "settings.edit";
      }
      [Page("/Counter", Navigable = true)]
      public partial class CounterPage { }
      [Page("/settings", Policy = Policies.SettingsEdit, Navigable = true)]
      public partial class SettingsPage { }
      [Page("/Login")]
      public partial class LoginPage { }
      [Page("/Logout", Navigable = false)]
      public partial class LogoutPage { }
      """);

    diagnostics.ShouldBeEmpty();
    generated.ShouldContain("public sealed record PageRegistryEntry(");
    string registry = RegistryOf(generated);
    registry.ShouldContain(
      "new(typeof(global::Test.Pages.CounterPage), \"/Counter\", global::Test.Pages.CounterPage.GetPageUrl(), "
      + "global::Test.Pages.CounterPage.Title, global::Test.Pages.CounterPage.NavIcon, global::Test.Pages.CounterPage.Policy, \"\") "
      + "{ NavPlacements = [], RouteTemplates = [\"/Counter\"] },");
    registry.ShouldContain("new(typeof(global::Test.Pages.SettingsPage), \"/settings\"");
    registry.ShouldNotContain("LoginPage");
    registry.ShouldNotContain("LogoutPage");
    // Unplaced navigable pages sort by ordinal route: "/Counter" before "/settings".
    registry.IndexOf("CounterPage", StringComparison.Ordinal)
      .ShouldBeLessThan(registry.IndexOf("SettingsPage", StringComparison.Ordinal));

    generated.ShouldContain("partial class CounterPage : INavigableComponent, IStaticRoute, INavigationDestination");
    generated.ShouldContain("partial class LoginPage : INavigableComponent, IStaticRoute\n");
    generated.ShouldContain("partial class LogoutPage : INavigableComponent, IStaticRoute\n");
    return Task.CompletedTask;
  }

  public static Task Should_Remove_Old_Nav_Properties_From_PageAttribute()
  {
    (string generated, ImmutableArray<Diagnostic> diagnostics) = Run("""
      namespace Test.Pages;
      [Page("/Counter", Navigable = true)]
      public partial class CounterPage { }
      """);

    diagnostics.ShouldBeEmpty();
    int attrEnd = generated.IndexOf("public static class PageRegistry", StringComparison.Ordinal);
    string attrSurface = generated.Substring(0, attrEnd);
    attrSurface.ShouldNotContain("public string NavGroup");
    attrSurface.ShouldNotContain("public int NavOrder");
    attrSurface.ShouldNotContain("internal enum NavPlacement");
    attrSurface.ShouldNotContain("public NavPlacement NavPlacement");
    return Task.CompletedTask;
  }

  public static Task Should_Emit_A_Description_Literal()
  {
    (string generated, ImmutableArray<Diagnostic> diagnostics) = Run("""
      namespace Test.Pages;
      [Page("/Counter", Navigable = true, Description = "Demo counter.")]
      public partial class CounterPage { }
      """);

    diagnostics.ShouldBeEmpty();
    generated.ShouldContain("public string Description { get; set; }");
    RegistryOf(generated).ShouldContain("\"Demo counter.\"");
    return Task.CompletedTask;
  }

  public static Task Should_Read_Description_And_Nav_Order_From_Constants()
  {
    (string generated, ImmutableArray<Diagnostic> diagnostics) = Run("""
      namespace Test.Pages;
      using TimeWarp.Architecture.Attributes;

      public enum NavGroup
      {
        [NavGroupIn(NavPlacement.Sidebar)] Admin,
      }

      public static class PageMetadata
      {
        public const string About = "Admin page.";
        public const int Order = 200;
      }

      [Page("/Alpha", Navigable = true, Description = PageMetadata.About)]
      [Nav(NavGroup.Admin, Order = PageMetadata.Order)]
      public partial class AlphaPage { }
      """);

    diagnostics.ShouldBeEmpty();
    string registry = RegistryOf(generated);
    registry.ShouldContain("global::Test.Pages.AlphaPage.Policy, \"Admin page.\") { NavPlacements = [new(global::TimeWarp.Architecture.Attributes.NavPlacement.Sidebar, \"Admin\", \"Admin\", 0, 200)], RouteTemplates = [\"/Alpha\"] }");
    return Task.CompletedTask;
  }

  public static Task Should_Order_NavGroups_By_Enum_Declaration_Order_And_Items_By_Group_Order()
  {
    (string generated, ImmutableArray<Diagnostic> diagnostics) = Run("""
      namespace Test.Pages;
      using TimeWarp.Architecture.Attributes;

      public enum NavGroup
      {
        [NavGroupIn(NavPlacement.Sidebar, Title = "")] Main,
        [NavGroupIn(NavPlacement.Account)] Account,
        [NavGroupIn(NavPlacement.Sidebar, Title = "Administration")] Admin,
        [NavGroupIn(NavPlacement.Sidebar)] EmptyGroup,
        [NavGroupIn(NavPlacement.SidebarBottom)] Pinned,
      }

      [Page("/Admin/Users", Navigable = true)]
      [Nav(NavGroup.Admin, Order = 2)]
      public partial class UsersPage { }

      [Page("/Admin/Roles", Navigable = true)]
      [Nav(NavGroup.Admin, Order = 1)]
      public partial class RolesPage { }

      [Page("/Profile", Navigable = true)]
      [Nav(NavGroup.Account, Order = 1)]
      public partial class ProfilePage { }

      [Page("/", Navigable = true)]
      [Nav(NavGroup.Main, Order = 1)]
      public partial class HomePage { }

      [Page("/Support", Navigable = true)]
      [Nav(NavGroup.Pinned, Order = 1)]
      public partial class SupportPage { }
      """);

    diagnostics.ShouldBeEmpty();
    string registry = RegistryOf(generated);

    // Groups follow enum declaration order (Main=0, Account=1, Admin=2, Pinned=4); EmptyGroup is omitted cleanly.
    string groupsSection = registry.Substring(registry.IndexOf("NavGroups", StringComparison.Ordinal));
    groupsSection.ShouldNotContain("EmptyGroup");

    const string mainGroup = "new(global::TimeWarp.Architecture.Attributes.NavPlacement.Sidebar, \"Main\", \"\", 0, [All[0]])";
    const string accountGroup = "new(global::TimeWarp.Architecture.Attributes.NavPlacement.Account, \"Account\", \"Account\", 1, [All[1]])";
    const string adminGroup = "new(global::TimeWarp.Architecture.Attributes.NavPlacement.Sidebar, \"Admin\", \"Administration\", 2, [All[2], All[3]])";
    const string pinnedGroup = "new(global::TimeWarp.Architecture.Attributes.NavPlacement.SidebarBottom, \"Pinned\", \"Pinned\", 4, [All[4]])";

    groupsSection.ShouldContain(mainGroup);
    groupsSection.ShouldContain(accountGroup);
    groupsSection.ShouldContain(adminGroup);
    groupsSection.ShouldContain(pinnedGroup);

    groupsSection.IndexOf(mainGroup, StringComparison.Ordinal)
      .ShouldBeLessThan(groupsSection.IndexOf(accountGroup, StringComparison.Ordinal));
    groupsSection.IndexOf(accountGroup, StringComparison.Ordinal)
      .ShouldBeLessThan(groupsSection.IndexOf(adminGroup, StringComparison.Ordinal));
    groupsSection.IndexOf(adminGroup, StringComparison.Ordinal)
      .ShouldBeLessThan(groupsSection.IndexOf(pinnedGroup, StringComparison.Ordinal));

    // Within Admin, RolesPage (Order = 1) precedes UsersPage (Order = 2).
    registry.IndexOf("RolesPage", StringComparison.Ordinal)
      .ShouldBeLessThan(registry.IndexOf("UsersPage", StringComparison.Ordinal));

    // ForPlacement helper is emitted.
    registry.ShouldContain("ForPlacement(global::TimeWarp.Architecture.Attributes.NavPlacement placement)");
    return Task.CompletedTask;
  }

  public static Task Should_Allow_Navigable_Page_With_No_Nav_Attribute()
  {
    (string generated, ImmutableArray<Diagnostic> diagnostics) = Run("""
      namespace Test.Pages;
      using TimeWarp.Architecture.Attributes;

      public enum NavGroup
      {
        [NavGroupIn(NavPlacement.Sidebar, Title = "")] Main,
      }

      [Page("/", Navigable = true)]
      [Nav(NavGroup.Main, Order = 1)]
      public partial class HomePage { }

      [Page("/Hidden", Navigable = true, Description = "Palette and agent only.")]
      public partial class HiddenPage { }
      """);

    diagnostics.ShouldBeEmpty();
    string registry = RegistryOf(generated);
    registry.ShouldContain("typeof(global::Test.Pages.HiddenPage)");
    registry.ShouldContain("\"Palette and agent only.\") { NavPlacements = [], RouteTemplates = [\"/Hidden\"] }");

    string groupsSection = registry.Substring(registry.IndexOf("NavGroups", StringComparison.Ordinal));
    groupsSection.ShouldContain("[All[0]]");
    groupsSection.ShouldNotContain("All[1]");
    return Task.CompletedTask;
  }

  public static Task Should_Allow_Multiple_Nav_Attributes_In_Different_Groups_On_One_Page()
  {
    (string generated, ImmutableArray<Diagnostic> diagnostics) = Run("""
      namespace Test.Pages;
      using TimeWarp.Architecture.Attributes;

      public enum NavGroup
      {
        [NavGroupIn(NavPlacement.Account)] Account,
        [NavGroupIn(NavPlacement.Sidebar)] Admin,
      }

      [Page("/Shared", Navigable = true)]
      [Nav(NavGroup.Account, Order = 1)]
      [Nav(NavGroup.Admin, Order = 1)]
      public partial class SharedPage { }
      """);

    diagnostics.ShouldBeEmpty();
    string registry = RegistryOf(generated);
    // Listed once in PageRegistry.All with both placements, and referenced by both groups.
    string allSection = registry.Substring(0, registry.IndexOf("NavGroups", StringComparison.Ordinal));
    allSection.Split("typeof(global::Test.Pages.SharedPage)").Length.ShouldBe(2);
    allSection.ShouldContain("NavPlacement.Account, \"Account\", \"Account\", 0, 1");
    allSection.ShouldContain("NavPlacement.Sidebar, \"Admin\", \"Admin\", 1, 1");

    string groupsSection = registry.Substring(registry.IndexOf("NavGroups", StringComparison.Ordinal));
    groupsSection.ShouldContain("new(global::TimeWarp.Architecture.Attributes.NavPlacement.Account, \"Account\", \"Account\", 0, [All[0]])");
    groupsSection.ShouldContain("new(global::TimeWarp.Architecture.Attributes.NavPlacement.Sidebar, \"Admin\", \"Admin\", 1, [All[0]])");
    return Task.CompletedTask;
  }

  public static Task Should_Emit_Footer_Placement_Ordered_And_Shared_With_Account()
  {
    (string generated, ImmutableArray<Diagnostic> diagnostics) = Run("""
      namespace Test.Pages;
      using TimeWarp.Architecture.Attributes;

      public enum NavGroup
      {
        [NavGroupIn(NavPlacement.Account)] Account,
        [NavGroupIn(NavPlacement.Footer)] Footer,
      }

      [Page("/SiteMap", Navigable = true)]
      [Nav(NavGroup.Footer, Order = 2)]
      public partial class SiteMapPage { }

      [Page("/Feedback", Navigable = true)]
      [Nav(NavGroup.Account, Order = 4)]
      [Nav(NavGroup.Footer, Order = 1)]
      public partial class FeedbackPage { }
      """);

    diagnostics.ShouldBeEmpty();
    string registry = RegistryOf(generated);
    string allSection = registry.Substring(0, registry.IndexOf("NavGroups", StringComparison.Ordinal));
    allSection.Split("typeof(global::Test.Pages.FeedbackPage)").Length.ShouldBe(2);
    allSection.ShouldContain("NavPlacement.Account, \"Account\", \"Account\", 0, 4");
    allSection.ShouldContain("NavPlacement.Footer, \"Footer\", \"Footer\", 1, 1");

    string groupsSection = registry.Substring(registry.IndexOf("NavGroups", StringComparison.Ordinal));
    groupsSection.ShouldContain("new(global::TimeWarp.Architecture.Attributes.NavPlacement.Account, \"Account\", \"Account\", 0, [All[0]])");
    groupsSection.ShouldContain("new(global::TimeWarp.Architecture.Attributes.NavPlacement.Footer, \"Footer\", \"Footer\", 1, [All[0], All[1]])");
    return Task.CompletedTask;
  }

  public static Task Should_Allow_Parameterized_Alias_On_Static_Nav_Page()
  {
    (string generated, ImmutableArray<Diagnostic> diagnostics) = Run("""
      namespace Test.Pages;
      using TimeWarp.Architecture.Attributes;

      public enum NavGroup
      {
        [NavGroupIn(NavPlacement.Sidebar)] Developer,
      }

      [Page("/DesignSystem", "/DesignSystem/{Part}", Navigable = true)]
      [Nav(NavGroup.Developer, Order = 1)]
      public partial class DesignSystemPage { }
      """);

    diagnostics.ShouldBeEmpty();
    RegistryOf(generated).ShouldContain("RouteTemplates = [\"/DesignSystem\", \"/DesignSystem/{Part}\"]");
    return Task.CompletedTask;
  }

  public static Task Should_Emit_AgentActions_Fully_Qualified_With_Every_Route()
  {
    (string generated, ImmutableArray<Diagnostic> diagnostics) = Run("""
      namespace Test.States
      {
        public partial class CounterState
        {
          public static class IncrementActionSet
          {
            public sealed class Action { }
          }
        }
      }

      namespace Test.Pages
      {
        using Test.States;

        [Page("/Counter", "/Counter/{Amount:int}", Description = "Count.", AgentActions = [typeof(CounterState.IncrementActionSet.Action)])]
        public partial class CounterPage { }

        [Page("/Plain", Navigable = true)]
        public partial class PlainPage { }
      }
      """);

    diagnostics.ShouldBeEmpty();
    generated.ShouldContain("public System.Type[] AgentActions { get; set; }");
    string registry = RegistryOf(generated);
    generated.ShouldContain("public string Policy { get; init; } = \"\";");
    generated.ShouldContain("public string Title { get; init; } = \"\";");
    generated.ShouldContain("public string Description { get; init; } = \"\";");
    registry.ShouldContain(
      "new(typeof(global::Test.Pages.CounterPage), [\"/Counter\", \"/Counter/{Amount:int}\"], "
      + "[typeof(global::Test.States.CounterState.IncrementActionSet.Action)]) "
      + "{ Policy = global::Test.Pages.CounterPage.Policy, Title = global::Test.Pages.CounterPage.Title, Description = \"Count.\" },");
    // A page without AgentActions is not an action scope; a non-navigable page with them is.
    generated.ShouldContain("RouteTemplates { get; init; }");
    generated.ShouldNotContain("RouteTemplates { get; set; }");
    registry.ShouldNotContain("RouteTemplatesByPage");
    registry.ShouldNotContain("static PageRegistry()");
    registry.ShouldContain("RouteTemplates = [\"/Plain\"]");
    string scopes = registry.Substring(registry.IndexOf("ActionScopes", StringComparison.Ordinal));
    scopes.ShouldNotContain("PlainPage");
    return Task.CompletedTask;
  }

  public static Task Should_Escape_A_Description_With_Quotes_And_A_Newline()
  {
    (string generated, ImmutableArray<Diagnostic> diagnostics) = Run("""
      namespace Test.Pages;
      [Page("/Counter", Navigable = true, Description = "Line one.\nSay \"hi\" \\ done.")]
      public partial class CounterPage { }
      """);

    diagnostics.ShouldBeEmpty();
    RegistryOf(generated).ShouldContain("""
      "Line one.\nSay \"hi\" \\ done.") { NavPlacements = [], RouteTemplates = [
      """.Trim());
    return Task.CompletedTask;
  }

  public static Task Should_Carry_Policy_Through_Registry_Entry()
  {
    (string generated, _) = Run("""
      namespace Test.Pages;
      public static class Policies
      {
        public const string SettingsEdit = "settings.edit";
      }
      [Page("/settings", Policy = Policies.SettingsEdit, Navigable = true)]
      public partial class SettingsPage { }
      """);

    // The entry reads the page's generated Policy member, which is the const expression.
    generated.ShouldContain("public static string Policy { get; } = Policies.SettingsEdit;");
    RegistryOf(generated).ShouldContain("global::Test.Pages.SettingsPage.Policy, \"\") { NavPlacements = [], RouteTemplates = [");
    return Task.CompletedTask;
  }

  public static Task Should_Report_TWE009_And_Exclude_Navigable_Parameterized_Route()
  {
    (string generated, ImmutableArray<Diagnostic> diagnostics) = Run("""
      namespace Test.Pages;
      [Page("/todoitems/{TodoItemId:Guid}", Navigable = true)]
      public partial class TodoItemPage { }
      [Page("/todoitems", Navigable = true)]
      public partial class TodoItemsPage { }
      """);

    // Run() concatenates driver + per-generator diagnostics, so the one report appears twice.
    Diagnostic twe009 = diagnostics.First(d => d.Id == "TWE009");
    twe009.Severity.ShouldBe(DiagnosticSeverity.Error);
    twe009.GetMessage(CultureInfo.InvariantCulture).ShouldContain("TodoItemPage");
    RegistryOf(generated).ShouldNotContain("TodoItemPage)");
    RegistryOf(generated).ShouldContain("typeof(global::Test.Pages.TodoItemsPage)");
    // The page surface itself still generates (only registry membership is refused).
    generated.ShouldContain("public static string GetPageUrl(Guid TodoItemId)");
    generated.ShouldNotContain("partial class TodoItemPage : INavigableComponent, INavigationDestination");
    return Task.CompletedTask;
  }

  public static Task Should_Exclude_Parameterized_Routes_Without_Opt_In()
  {
    (string generated, ImmutableArray<Diagnostic> diagnostics) = Run("""
      namespace Test.Pages;
      [Page("/todoitems/{TodoItemId:Guid}")]
      public partial class TodoItemPage { }
      """);

    diagnostics.ShouldBeEmpty();
    RegistryOf(generated).ShouldNotContain("TodoItemPage");
    return Task.CompletedTask;
  }

  public static Task Should_Report_TWE009_For_Non_Literal_Navigable()
  {
    (string generated, ImmutableArray<Diagnostic> diagnostics) = Run("""
      namespace Test.Pages;
      public static class Flags
      {
        public const bool On = true;
      }
      [Page("/Counter", Navigable = Flags.On)]
      public partial class CounterPage { }
      """);

    diagnostics.ShouldContain(d => d.Id == "TWE009");
    RegistryOf(generated).ShouldNotContain("CounterPage");
    return Task.CompletedTask;
  }

  public static Task Should_Not_Emit_Registry_Without_Pages()
  {
    (string generated, _) = Run("""
      namespace Test.Pages;
      public partial class NotAPage { }
      """);

    generated.ShouldNotContain("class PageRegistry");
    return Task.CompletedTask;
  }
}
