#region Purpose
// Verifies typed [Nav(NavGroup.X, Order = n)] build errors (TWE016–TWE020) in PageSourceGenerator.
#endregion

namespace TimeWarp.Architecture.SourceGenerator.Tests;

using static TimeWarp.Architecture.SourceGenerator.Tests.PageSourceGeneratorTestFixture;

internal class PageSourceGenerator_Nav_Tests
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<PageSourceGenerator_Nav_Tests>();

  public static Task Should_Report_TWE016_When_Nav_Is_On_Non_Navigable_Page()
  {
    (string _, ImmutableArray<Diagnostic> diagnostics) = Run("""
      namespace Test.Pages;
      using TimeWarp.Architecture.Attributes;

      public enum NavGroup
      {
        [NavGroupIn(NavPlacement.Sidebar)] Admin,
      }

      [Page("/Hidden")]
      [Nav(NavGroup.Admin, Order = 1)]
      public partial class HiddenPage { }

      [Page("/Disabled", Navigable = false)]
      [Nav(NavGroup.Admin, Order = 2)]
      public partial class DisabledPage { }
      """);

    Diagnostic[] twe016 = [.. diagnostics.Where(static diagnostic => diagnostic.Id == "TWE016")];
    twe016.ShouldNotBeEmpty();
    twe016.ShouldAllBe(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
    twe016.ShouldContain(static diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("HiddenPage", StringComparison.Ordinal)
      && diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("Navigable = true", StringComparison.Ordinal));
    twe016.ShouldContain(static diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("DisabledPage", StringComparison.Ordinal));
    return Task.CompletedTask;
  }

  public static Task Should_Report_TWE017_When_Nav_Is_On_Parameterized_Primary_Route()
  {
    (string _, ImmutableArray<Diagnostic> diagnostics) = Run("""
      namespace Test.Pages;
      using TimeWarp.Architecture.Attributes;

      public enum NavGroup
      {
        [NavGroupIn(NavPlacement.Sidebar)] Admin,
      }

      [Page("/Admin/Roles/{RoleId:Guid}")]
      [Nav(NavGroup.Admin, Order = 1)]
      public partial class RoleDetailPage { }

      [Page("/Admin/Users/{UserId:Guid}", Navigable = true)]
      [Nav(NavGroup.Admin, Order = 2)]
      public partial class UserDetailPage { }
      """);

    Diagnostic[] twe017 = [.. diagnostics.Where(static diagnostic => diagnostic.Id == "TWE017")];
    twe017.ShouldNotBeEmpty();
    twe017.ShouldAllBe(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
    twe017.ShouldContain(static diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("RoleDetailPage", StringComparison.Ordinal)
      && diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("/Admin/Roles/{RoleId:Guid}", StringComparison.Ordinal));
    twe017.ShouldContain(static diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("UserDetailPage", StringComparison.Ordinal));
    diagnostics.ShouldContain(static diagnostic => diagnostic.Id == "TWE009");
    return Task.CompletedTask;
  }

  public static Task Should_Report_TWE018_When_Two_Pages_Share_Order_In_One_Group()
  {
    (string _, ImmutableArray<Diagnostic> diagnostics) = Run("""
      namespace Test.Pages;
      using TimeWarp.Architecture.Attributes;

      public enum NavGroup
      {
        [NavGroupIn(NavPlacement.Sidebar)] Admin,
        [NavGroupIn(NavPlacement.Sidebar)] Demos,
      }

      [Page("/Admin/Roles", Navigable = true)]
      [Nav(NavGroup.Admin, Order = 1)]
      public partial class RolesPage { }

      [Page("/Admin/Users", Navigable = true)]
      [Nav(NavGroup.Admin, Order = 1)]
      public partial class UsersPage { }

      // Same Order in a different group is legal.
      [Page("/Demos/Counter", Navigable = true)]
      [Nav(NavGroup.Demos, Order = 1)]
      public partial class CounterPage { }
      """);

    Diagnostic[] twe018 = [.. diagnostics.Where(static diagnostic => diagnostic.Id == "TWE018")];
    twe018.ShouldNotBeEmpty();
    twe018.ShouldAllBe(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
    twe018.ShouldContain(static diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("RolesPage", StringComparison.Ordinal)
      && diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("UsersPage", StringComparison.Ordinal)
      && diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("Admin", StringComparison.Ordinal));
    twe018.ShouldContain(static diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("UsersPage", StringComparison.Ordinal)
      && diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("RolesPage", StringComparison.Ordinal));
    twe018.ShouldNotContain(static diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("CounterPage", StringComparison.Ordinal));
    return Task.CompletedTask;
  }

  public static Task Should_Report_TWE019_When_Page_Declares_Same_Group_Twice()
  {
    (string _, ImmutableArray<Diagnostic> diagnostics) = Run("""
      namespace Test.Pages;
      using TimeWarp.Architecture.Attributes;

      public enum NavGroup
      {
        [NavGroupIn(NavPlacement.Sidebar)] Admin,
      }

      [Page("/Admin/Roles", Navigable = true)]
      [Nav(NavGroup.Admin, Order = 1)]
      [Nav(NavGroup.Admin, Order = 2)]
      public partial class RolesPage { }
      """);

    Diagnostic twe019Diagnostic = diagnostics.First(static diagnostic => diagnostic.Id == "TWE019");
    twe019Diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    twe019Diagnostic.GetMessage(CultureInfo.InvariantCulture).ShouldContain("RolesPage");
    twe019Diagnostic.GetMessage(CultureInfo.InvariantCulture).ShouldContain("Admin");
    return Task.CompletedTask;
  }

  public static Task Should_Report_TWE020_When_Nav_Group_Is_Not_Annotated_With_NavGroupIn()
  {
    (string _, ImmutableArray<Diagnostic> diagnostics) = Run("""
      namespace Test.Pages;
      using TimeWarp.Architecture.Attributes;

      public enum NavGroup
      {
        Unmarked,
      }

      [Page("/Admin/Roles", Navigable = true)]
      [Nav(NavGroup.Unmarked, Order = 1)]
      public partial class RolesPage { }

      [Page("/Admin/Other", Navigable = true)]
      [Nav("Admin", Order = 1)]
      public partial class OtherPage { }
      """);

    Diagnostic[] twe020 = [.. diagnostics.Where(static diagnostic => diagnostic.Id == "TWE020")];
    twe020.ShouldNotBeEmpty();
    twe020.ShouldAllBe(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
    twe020.ShouldContain(static diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("RolesPage", StringComparison.Ordinal));
    twe020.ShouldContain(static diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("OtherPage", StringComparison.Ordinal));
    return Task.CompletedTask;
  }

  public static Task Should_Report_TWE020_With_Distinct_Message_For_Undefined_NavPlacement_Value()
  {
    (string _, ImmutableArray<Diagnostic> diagnostics) = Run("""
      namespace Test.Pages;
      using TimeWarp.Architecture.Attributes;

      public enum NavGroup
      {
        [NavGroupIn((NavPlacement)99)] BadPlacement,
      }

      [Page("/Bad", Navigable = true)]
      [Nav(NavGroup.BadPlacement, Order = 1)]
      public partial class BadPlacementPage { }
      """);

    Diagnostic twe020Diagnostic = diagnostics.First(static diagnostic => diagnostic.Id == "TWE020");
    twe020Diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    string message = twe020Diagnostic.GetMessage(CultureInfo.InvariantCulture);
    message.ShouldContain("BadPlacementPage");
    message.ShouldContain("undefined NavPlacement value 99");
    message.ShouldNotContain("missing [NavGroupIn");
    return Task.CompletedTask;
  }
}
