#region Purpose
// Static GetRoute returns RouteTemplate; parameterized GetRoute() forwards to
// GetRoute(...); generated Guid/DateTime members use global::.
// A constraint that names a typed id (an uppercase constraint resolving to a [TypedId] struct, or
// a struct with a Guid Value and static From(Guid) as a referenced typed id has) types the member
// with that id and keeps the guid constraint in RouteTemplate; an uppercase name that resolves to
// no typed id is still a typed-id segment, typed by the name as written.
#endregion

namespace TimeWarp.Architecture.SourceGenerator.Tests;

using static TimeWarp.Architecture.SourceGenerator.Tests.ContractsGeneratorTestFixture;

internal class ContractsGenerator_Route_Tests
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ContractsGenerator_Route_Tests>();

  public static Task Should_Emit_Static_GetRoute_As_RouteTemplate_Return()
  {
    const string source = """
      using TimeWarp.Foundation.Features;

      namespace Test.Features.Admin.Roles;

      public static partial class GetRoles
      {
          [ApiRoute("api/Roles", HttpVerb.Get)]
          public sealed partial class Query { }
      }

      public static partial class CreateRole
      {
          [ApiRoute("api/Roles", HttpVerb.Post)]
          public sealed partial class Command { }
      }
      """;

    string generated = Run(source);

    generated.ShouldContain("""public const string RouteTemplate = "api/Roles";""");
    generated.ShouldContain("public string GetRoute() => RouteTemplate;");
    generated.ShouldNotContain("FormattableString.Invariant");
    generated.ShouldNotContain("public string GetRoute(int");
    return Task.CompletedTask;
  }

  public static Task Should_Type_Route_Member_With_Attributed_TypedId()
  {
    const string source = """
      using TimeWarp.Foundation.Features;

      namespace Test.Ids
      {
          internal sealed class TypedIdAttribute : System.Attribute { }

          [TypedId]
          public readonly partial record struct WidgetId;
      }

      namespace Test.Features.Widgets
      {
          using Test.Ids;

          public static partial class RenameWidget
          {
              [ApiRoute("api/widgets/{WidgetId:WidgetId}/rename", HttpVerb.Post)]
              public sealed partial class Command { }
          }
      }
      """;

    string generated = Run(source);

    generated.ShouldContain("public global::Test.Ids.WidgetId WidgetId { get; set; }");
    generated.ShouldContain("""public const string RouteTemplate = "api/widgets/{WidgetId:guid}/rename";""");
    generated.ShouldContain("""public string GetRoute(global::Test.Ids.WidgetId WidgetId) => global::System.FormattableString.Invariant($"api/widgets/{WidgetId}/rename");""");
    return Task.CompletedTask;
  }

  public static Task Should_Type_Route_Member_With_Referenced_Shape_TypedId()
  {
    const string source = """
      using TimeWarp.Foundation.Features;

      namespace Test.Ids
      {
          public readonly record struct GadgetId
          {
              public System.Guid Value { get; }
              public static GadgetId From(System.Guid value) => default;
          }
      }

      namespace Test.Features.Gadgets
      {
          using Test.Ids;

          public static partial class GetGadget
          {
              [ApiRoute("api/gadgets/{GadgetId:GadgetId}", HttpVerb.Get)]
              public sealed partial class Query { }
          }
      }
      """;

    string generated = Run(source);

    generated.ShouldContain("public global::Test.Ids.GadgetId GadgetId { get; set; }");
    generated.ShouldContain("""public const string RouteTemplate = "api/gadgets/{GadgetId:guid}";""");
    return Task.CompletedTask;
  }

  public static Task Should_Type_Unresolved_Uppercase_Constraint_By_Name_With_Guid_Route()
  {
    const string source = """
      using TimeWarp.Foundation.Features;

      namespace Test.Features.Things;

      public sealed class Slug { }

      public static partial class GetThing
      {
          [ApiRoute("api/things/{Name:Slug}", HttpVerb.Get)]
          public sealed partial class Query { }
      }
      """;

    string generated = Run(source);

    generated.ShouldContain("public Slug Name { get; set; }");
    generated.ShouldContain("""public const string RouteTemplate = "api/things/{Name:guid}";""");
    return Task.CompletedTask;
  }
}
