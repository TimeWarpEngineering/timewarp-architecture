#region Purpose
// Tests for TWA0055: a typed id an agent-visible [CatalogAction] takes has a [ReferenceableResource] list query.
#endregion

#region Design
// Should_Require_Referenceable_List_Query_For_Agent_Ids: the stubs stand in for TimeWarp.State's catalog attribute,
// the attributes package and the generated [TypedId] attribute; attributes other than [CatalogAction] match by simple
// name. WidgetId has a list query (ListWidgets); GadgetId has none. Actions are declared in the analyzed project.
// Given_Referenceable_Contract_In_Marked_Referenced_Assembly_IsClean puts the stubs and the list query in a
// referenced Contracts project carrying [assembly: ApiEndpointsEmbedded], as web-contracts does for the SPA.
// Given_Library_TypedId_Without_Attribute_*: a typed id from a referenced library, as CredentialId comes from
// TimeWarp.Identity, carrying no [TypedId] the analyzer can read: it is known by its Guid Value and static
// From(Guid), so an action moved from Guid onto such an id is checked (task 571).
#endregion

namespace AgentIdReferenceAnalyzer_;

internal class Should_Require_Referenceable_List_Query_For_Agent_Ids
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Should_Require_Referenceable_List_Query_For_Agent_Ids>();

  private const string Stubs =
    """
    #region Purpose
    // Test stubs.
    #endregion
    namespace TimeWarp.State
    {
      [System.Flags]
      public enum ActionVisibility { Human = 1, Agent = 2, Both = 3 }

      public sealed class CatalogActionAttribute : System.Attribute
      {
        public string? Description { get; set; }
        public ActionVisibility Visibility { get; set; } = ActionVisibility.Human;
      }
    }
    namespace TimeWarp.Architecture.Attributes
    {
      public sealed class ApiEndpointAttribute : System.Attribute { }

      public sealed class ApiEndpointsEmbeddedAttribute : System.Attribute { }

      public sealed class EndpointAuthorizeAttribute : System.Attribute
      {
        public string? Policy { get; set; }
      }

      public interface IApiRequest { }

      public sealed class ReferenceableResourceAttribute : System.Attribute
      {
        public ReferenceableResourceAttribute(string prefix, string displayName) { }
        public string IdProperty { get; set; } = "";
        public string LabelProperty { get; set; } = "";
        public string ItemsProperty { get; set; } = "Items";
      }

      public sealed class HandlerStampedAttribute : System.Attribute
      {
        public HandlerStampedAttribute(string reason) { }
      }

      public sealed class TypedIdAttribute : System.Attribute { }
    }
    namespace App.Ids
    {
      [TimeWarp.Architecture.Attributes.TypedId]
      public readonly partial record struct WidgetId(System.Guid Value);

      [TimeWarp.Architecture.Attributes.TypedId]
      public readonly partial record struct GadgetId(System.Guid Value);
    }
    namespace App.Contracts
    {
      public sealed class GadgetCommand
      {
        public App.Ids.GadgetId GadgetId { get; set; }
        public string Name { get; set; } = "";
      }

      public sealed class StampedGadgetCommand
      {
        [TimeWarp.Architecture.Attributes.HandlerStamped("The handler reads the caller's gadget.")]
        public App.Ids.GadgetId GadgetId { get; set; }
      }
    }
    """;

  private static string ListWidgets(string authorize = "[EndpointAuthorize(Policy = \"widgets.read\")]") =>
    $$"""
    #region Purpose
    // Test list query.
    #endregion
    namespace App.Contracts
    {
      using TimeWarp.Architecture.Attributes;

      [ApiEndpoint]
      {{authorize}}
      [ReferenceableResource("widget", "Widgets", IdProperty = "WidgetId", LabelProperty = "Name")]
      public static class ListWidgets
      {
        public sealed class Query : IApiRequest
        {
          public string? Search { get; set; }
        }

        public sealed class Response
        {
          public System.Collections.Generic.IReadOnlyList<Item> Items { get; } = new Item[0];
        }

        public sealed class Item
        {
          public App.Ids.WidgetId WidgetId { get; }
          public string Name { get; } = "";
        }
      }
    }
    """;

  private static string Action(string parameters, string visibility = "ActionVisibility.Agent") =>
    $$"""
    #region Purpose
    // Test action.
    #endregion
    namespace App.Spa
    {
      using TimeWarp.State;
      using TimeWarp.Architecture.Attributes;
      using App.Contracts;
      using App.Ids;

      public static class GadgetActionSet
      {
        [CatalogAction(Description = "Act on a gadget.", Visibility = {{visibility}})]
        public sealed class Action
        {
          public Action({{parameters}}) { }
        }
      }
    }
    """;

  private static CSharpAnalyzerTest<AgentIdReferenceAnalyzer, RoslynTestVerifier> Test(string action, string? listQuery = null)
  {
    CSharpAnalyzerTest<AgentIdReferenceAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = new();
    csharpAnalyzerTest.TestState.Sources.Add(("Stubs.cs", Stubs));
    csharpAnalyzerTest.TestState.Sources.Add(("ListWidgets.cs", listQuery ?? ListWidgets()));
    csharpAnalyzerTest.TestState.Sources.Add(("Action.cs", action));
    return csharpAnalyzerTest;
  }

  public static async Task Given_Referenceable_TypedId_Parameter_IsClean()
  {
    await Test(Action("WidgetId widgetId")).RunAsync();
  }

  public static async Task Given_Unreferenceable_TypedId_Parameter_Flags_With_Message()
  {
    CSharpAnalyzerTest<AgentIdReferenceAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(Action("GadgetId {|#0:gadgetId|}"));
    csharpAnalyzerTest.ExpectedDiagnostics.Add
    (
      new DiagnosticResult(AgentIdReferenceAnalyzer.DiagnosticId, DiagnosticSeverity.Warning)
        .WithLocation(0)
        .WithArguments("App.Spa.GadgetActionSet.Action", "gadgetId", "GadgetId")
    );
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Nullable_TypedId_Parameter_Flags()
  {
    await Test(Action("GadgetId? {|TWA0055:gadgetId|}")).RunAsync();
  }

  public static async Task Given_TypedId_Array_Parameter_Flags()
  {
    await Test(Action("GadgetId[] {|TWA0055:gadgetIds|}")).RunAsync();
  }

  public static async Task Given_Command_Property_TypedId_Flags_With_Property_Name()
  {
    CSharpAnalyzerTest<AgentIdReferenceAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(Action("GadgetCommand {|#0:command|}"));
    csharpAnalyzerTest.ExpectedDiagnostics.Add
    (
      new DiagnosticResult(AgentIdReferenceAnalyzer.DiagnosticId, DiagnosticSeverity.Warning)
        .WithLocation(0)
        .WithArguments("App.Spa.GadgetActionSet.Action", "command.GadgetId", "GadgetId")
    );
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Both_Visibility_Flags()
  {
    await Test(Action("GadgetId {|TWA0055:gadgetId|}", visibility: "ActionVisibility.Both")).RunAsync();
  }

  public static async Task Given_Human_Visibility_IsClean()
  {
    await Test(Action("GadgetId gadgetId", visibility: "ActionVisibility.Human")).RunAsync();
  }

  public static async Task Given_Guid_Parameter_IsClean()
  {
    await Test(Action("System.Guid gadgetId")).RunAsync();
  }

  public static async Task Given_HandlerStamped_Parameter_IsClean()
  {
    await Test(Action("[HandlerStamped(\"The handler reads the caller's gadget.\")] GadgetId gadgetId")).RunAsync();
  }

  public static async Task Given_HandlerStamped_Command_Property_IsClean()
  {
    await Test(Action("StampedGadgetCommand command")).RunAsync();
  }

  public static async Task Given_Blank_HandlerStamped_Reason_Flags()
  {
    await Test(Action("[HandlerStamped(\" \")] GadgetId {|TWA0055:gadgetId|}")).RunAsync();
  }

  public static async Task Given_Misshapen_List_Query_Does_Not_Count()
  {
    await Test(Action("WidgetId {|TWA0055:widgetId|}"), ListWidgets(authorize: "")).RunAsync();
  }

  public static async Task Given_Referenceable_Contract_In_Marked_Referenced_Assembly_IsClean()
  {
    CSharpAnalyzerTest<AgentIdReferenceAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = new();
    ProjectState contractsProjectState = csharpAnalyzerTest.TestState.AdditionalProjects["Contracts"];
    contractsProjectState.Sources.Add(("Stubs.cs", Stubs));
    contractsProjectState.Sources.Add(("ListWidgets.cs", ListWidgets()));
    contractsProjectState.Sources.Add(("Marker.cs", "[assembly: TimeWarp.Architecture.Attributes.ApiEndpointsEmbedded]"));
    csharpAnalyzerTest.TestState.AdditionalProjectReferences.Add("Contracts");
    csharpAnalyzerTest.TestState.Sources.Add(("Action.cs", Action("WidgetId widgetId, GadgetId {|TWA0055:gadgetId|}")));
    await csharpAnalyzerTest.RunAsync();
  }

  private const string LibraryTypedId =
    """
    #region Purpose
    // Test library typed id.
    #endregion
    namespace Lib.Ids
    {
      public readonly record struct LibraryId
      {
        public System.Guid Value { get; }
        public static LibraryId From(System.Guid value) => default;
      }
    }
    """;

  private static string ListLibraryItems =>
    """
    #region Purpose
    // Test list query over a library typed id.
    #endregion
    namespace App.Contracts
    {
      using TimeWarp.Architecture.Attributes;

      [ApiEndpoint]
      [EndpointAuthorize(Policy = "library.read")]
      [ReferenceableResource("library-item", "Library items", IdProperty = "LibraryId", LabelProperty = "Name")]
      public static class ListLibraryItems
      {
        public sealed class Query : IApiRequest
        {
          public string? Search { get; set; }
        }

        public sealed class Response
        {
          public System.Collections.Generic.IReadOnlyList<Item> Items { get; } = new Item[0];
        }

        public sealed class Item
        {
          public Lib.Ids.LibraryId LibraryId { get; }
          public string Name { get; } = "";
        }
      }
    }
    """;

  private static CSharpAnalyzerTest<AgentIdReferenceAnalyzer, RoslynTestVerifier> LibraryTest(string action, bool withListQuery)
  {
    CSharpAnalyzerTest<AgentIdReferenceAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(action, withListQuery ? ListLibraryItems : ListWidgets());
    csharpAnalyzerTest.TestState.AdditionalProjects["Library"].Sources.Add(("LibraryId.cs", LibraryTypedId));
    csharpAnalyzerTest.TestState.AdditionalProjectReferences.Add("Library");
    return csharpAnalyzerTest;
  }

  public static async Task Given_Library_TypedId_Without_Attribute_And_No_List_Query_Flags()
  {
    CSharpAnalyzerTest<AgentIdReferenceAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = LibraryTest(Action("Lib.Ids.LibraryId {|#0:libraryId|}"), withListQuery: false);
    csharpAnalyzerTest.ExpectedDiagnostics.Add
    (
      new DiagnosticResult(AgentIdReferenceAnalyzer.DiagnosticId, DiagnosticSeverity.Warning)
        .WithLocation(0)
        .WithArguments("App.Spa.GadgetActionSet.Action", "libraryId", "LibraryId")
    );
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Library_TypedId_Without_Attribute_And_List_Query_IsClean()
  {
    await LibraryTest(Action("Lib.Ids.LibraryId libraryId"), withListQuery: true).RunAsync();
  }
}
