#region Purpose
// Tests for TWA0056: a Guid named as an id must be a [TypedId] type or carry [ExternalId(reason)].
#endregion

#region Design
// Should_Require_Typed_Ids: the stubs stand in for the attributes package ([ExternalId], matched by
// simple name), the generated [TypedId] attribute, and the contracts' [ApiRoute] (matched by FQN).
// Cases cover each member kind (field, property, method and constructor parameter, record
// positional parameter reported once), Guid? and Guid collections, names that only look like ids,
// typed ids, the [ExternalId] exemption and its blank-reason report, overrides, locals and lambdas,
// generated code (Razor-generated trees are still checked), and [ApiRoute] guid segments. The three TWA0056 descriptors share the id, so the
// markup matches on the first one (MarkupOptions.UseFirstDescriptor); location and id are checked.
#endregion

namespace GuidIdAnalyzer_;

internal class Should_Require_Typed_Ids
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Should_Require_Typed_Ids>();

  private const string Stubs =
    """
    #region Purpose
    // Test stubs.
    #endregion
    namespace TimeWarp.Architecture.Attributes
    {
      [System.AttributeUsage(System.AttributeTargets.Parameter | System.AttributeTargets.Property | System.AttributeTargets.Field)]
      public sealed class ExternalIdAttribute : System.Attribute
      {
        public ExternalIdAttribute(string reason) { }
      }

      public sealed class TypedIdAttribute : System.Attribute { }
    }
    namespace TimeWarp.Foundation.Features
    {
      public enum HttpVerb { Get, Post, Delete, Put, Patch, Head, Options }
      public sealed class ApiRouteAttribute : System.Attribute
      {
        public ApiRouteAttribute(string routeTemplate, HttpVerb httpVerb) { }
      }
    }
    namespace App.Ids
    {
      [TimeWarp.Architecture.Attributes.TypedId]
      public readonly partial record struct WidgetId(System.Guid Value);
    }
    """;

  private static CSharpAnalyzerTest<GuidIdAnalyzer, RoslynTestVerifier> Test(string source) =>
    new()
    {
      TestState =
      {
        Sources =
        {
          ("Stubs.cs", Stubs),
          ("Feature.cs", source)
        }
      },
      MarkupOptions = MarkupOptions.UseFirstDescriptor
    };

  private static string Feature(string body) =>
    $$"""
    #region Purpose
    // Test feature.
    #endregion
    namespace App.Features
    {
      using System;
      using System.Collections.Generic;
      using App.Ids;
      using TimeWarp.Architecture.Attributes;
      using TimeWarp.Foundation.Features;

      {{body}}
    }
    """;

  public static async Task Given_Guid_Property_Named_Id_Reports_TWA0056() =>
    await Test(Feature("public sealed class Widget { public Guid {|TWA0056:Id|} { get; set; } }")).RunAsync();

  public static async Task Given_Nullable_Guid_Property_Ending_In_Id_Reports_TWA0056() =>
    await Test(Feature("public sealed class Widget { public Guid? {|TWA0056:OwnerWidgetId|} { get; set; } }")).RunAsync();

  public static async Task Given_Guid_Field_Ending_In_Id_Reports_TWA0056() =>
    await Test(Feature("public sealed class Widget { private readonly Guid {|TWA0056:widgetId|}; }")).RunAsync();

  public static async Task Given_Guid_Method_And_Constructor_Parameters_Report_TWA0056() =>
    await Test(Feature(
      """
      public sealed class WidgetStore
      {
        public WidgetStore(Guid {|TWA0056:widgetId|}) { }
        public void Remove(Guid {|TWA0056:widgetId|}, int count) { }
      }
      """)).RunAsync();

  public static async Task Given_Record_Positional_Guid_Id_Reports_Once() =>
    await Test(Feature("public sealed record WidgetRow(Guid {|TWA0056:WidgetId|}, string Name);")).RunAsync();

  public static async Task Given_Guid_Collections_Named_Ids_Report_TWA0056() =>
    await Test(Feature(
      """
      public sealed class Widget
      {
        public List<Guid> {|TWA0056:PartIds|} { get; } = [];
        public void Load(IReadOnlyList<Guid?> {|TWA0056:partIds|}, params Guid[] {|TWA0056:extraIds|}) { }
      }
      """)).RunAsync();

  public static async Task Given_Names_That_Are_Not_Ids_IsClean() =>
    await Test(Feature(
      """
      public sealed class Widget
      {
        public Guid Guid { get; set; }
        public Guid Valid { get; set; }
        public Guid Token { get; set; }
        public List<Guid> PartIdList { get; } = [];
        public string WidgetId { get; set; } = "";
        public List<string> WidgetIds { get; } = [];
      }
      """)).RunAsync();

  public static async Task Given_TypedId_Members_IsClean() =>
    await Test(Feature(
      """
      public sealed class Widget
      {
        public WidgetId Id { get; set; }
        public WidgetId? ParentId { get; set; }
        public List<WidgetId> PartIds { get; } = [];
        public void Remove(WidgetId widgetId) { }
      }
      """)).RunAsync();

  public static async Task Given_ExternalId_With_Reason_IsClean() =>
    await Test(Feature(
      """
      public sealed class Tenant
      {
        [ExternalId("Microsoft Entra mints the tenant id.")]
        public Guid TenantId { get; set; }
        public void Accept([ExternalId("Entra tenant ids.")] IReadOnlyList<Guid> tenantIds) { }
      }
      public sealed record TenantRow([ExternalId("Entra tenant id.")] Guid TenantId);
      """)).RunAsync();

  public static async Task Given_ExternalId_With_Blank_Reason_Reports_TWA0056() =>
    await Test(Feature(
      """
      public sealed class Tenant
      {
        [ExternalId(" ")]
        public Guid {|TWA0056:TenantId|} { get; set; }
      }
      """)).RunAsync();

  public static async Task Given_Override_Reports_Only_The_Base() =>
    await Test(Feature(
      """
      public abstract class WidgetBase { public abstract Guid {|TWA0056:WidgetId|} { get; } public abstract void Load(Guid {|TWA0056:widgetId|}); }
      public sealed class Widget : WidgetBase { public override Guid WidgetId => Guid.Empty; public override void Load(Guid widgetId) { } }
      """)).RunAsync();

  public static async Task Given_Lambda_And_Local_IsClean() =>
    await Test(Feature(
      """
      public sealed class Widget
      {
        public void Run()
        {
          Guid widgetId = Guid.NewGuid();
          Func<Guid, bool> isEmpty = (Guid otherId) => otherId == Guid.Empty;
          _ = isEmpty(widgetId);
        }
      }
      """)).RunAsync();

  public static async Task Given_Generated_Code_IsClean()
  {
    CSharpAnalyzerTest<GuidIdAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(Feature("public sealed class Widget { }"));
    csharpAnalyzerTest.TestState.Sources.Add(("Widget.g.cs", "// <auto-generated/>\nnamespace App.Generated { public sealed class Row { public System.Guid WidgetId { get; set; } } }"));
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Razor_Generated_Code_Member_Reports_TWA0056()
  {
    CSharpAnalyzerTest<GuidIdAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(Feature("public sealed class Widget { }"));
    csharpAnalyzerTest.TestState.Sources.Add(("Pages_WidgetPage_razor.decl.g.cs", "// <auto-generated/>\nnamespace App.Pages { public partial class WidgetPage { private System.Guid {|TWA0056:RequestedId|}; } }"));
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_ApiRoute_Guid_Id_Segment_Reports_TWA0056() =>
    await Test(Feature(
      """
      public static class GetWidget
      {
        [ApiRoute({|TWA0056:"api/widgets/{WidgetId:guid}"|}, HttpVerb.Get)]
        public sealed class Query { }
      }
      """)).RunAsync();

  public static async Task Given_ApiRoute_TypedId_Segment_IsClean() =>
    await Test(Feature(
      """
      public static class GetWidget
      {
        [ApiRoute("api/widgets/{WidgetId:WidgetId}/parts/{Name}", HttpVerb.Get)]
        public sealed class Query { }
      }
      """)).RunAsync();
}
