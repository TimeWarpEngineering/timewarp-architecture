#region Purpose
// TWA0052: FormField wrapping a lone FluentCheckbox is flagged; CheckboxField owns checkbox rows.
#endregion

#region Design
// Gated on the Blazor WASM SDK like TWA0032. Razor-generated trees and ordinary .cs trees are
// analyzed; other .g.cs trees are exempt. Tests cover the stacked lone-checkbox mistake (with
// and without ValidationMessage, and with #line mapping), allowed FormField contents (text input,
// multiple controls, multiple checkboxes, native wrapper div), renamed Components namespace, and
// non-WASM / non-Razor generated exemptions.
#endregion

namespace TimeWarp.Architecture.Analyzers.Tests;

internal class Should_Flag_FormField_Wrapping_A_Lone_Checkbox
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Should_Flag_FormField_Wrapping_A_Lone_Checkbox>();

  private const string BlazorWasmGlobalConfig =
    """
    is_global = true
    build_property.UsingMicrosoftNETSdkBlazorWebAssembly = true
    """;

  private const string Stubs =
    """
    #region Purpose
    // Minimal FluentUI, FormField, and Blazor stubs for TWA0052 tests.
    #endregion
    namespace Microsoft.FluentUI.AspNetCore.Components
    {
      public class FluentCheckbox { }
      public class FluentTextInput { }
    }

    namespace Microsoft.AspNetCore.Components
    {
      public delegate void RenderFragment(Rendering.RenderTreeBuilder builder);
    }

    namespace Microsoft.AspNetCore.Components.Forms
    {
      public class ValidationMessage<TValue> { }
    }

    namespace Microsoft.AspNetCore.Components.Rendering
    {
      public class RenderTreeBuilder
      {
        public void OpenComponent<TComponent>(int sequence) { }
        public void AddComponentParameter(int sequence, string parameterName, object? parameterValue) { }
        public void AddAttribute(int sequence, string attributeName, object? attributeValue) { }
        public void AddMarkupContent(int sequence, string markupContent) { }
        public void AddContent(int sequence, string? textContent) { }
        public void OpenElement(int sequence, string elementName) { }
        public void CloseElement() { }
        public void CloseComponent() { }
      }
    }

    namespace TimeWarp.Architecture.Components
    {
      public class FormField { }
    }

    namespace Contoso.App.Components
    {
      public class FormField { }
    }
    """;

  private const string LoneCheckboxPage =
    """
    #region Purpose
    // Page wrapping a lone FluentCheckbox in FormField.
    #endregion
    using Microsoft.AspNetCore.Components;
    using Microsoft.AspNetCore.Components.Rendering;
    using Microsoft.FluentUI.AspNetCore.Components;
    using TimeWarp.Architecture.Components;

    public class SettingsPage
    {
      protected void BuildRenderTree(RenderTreeBuilder builder)
      {
        builder.OpenComponent<FormField>(1);
        builder.AddComponentParameter(2, "Label", "Notifications");
        builder.AddAttribute(3, "ChildContent", (RenderFragment)(child =>
        {
          child.AddMarkupContent(4, "\n  ");
          child.OpenComponent<FluentCheckbox>(5);
          child.CloseComponent();
          child.AddMarkupContent(6, "\n");
        }));
        builder.CloseComponent();
      }
    }
    """;

  private static CSharpAnalyzerTest<FormFieldCheckboxAnalyzer, RoslynTestVerifier> Test
  (
    string source,
    string sourcePath = "SettingsPage_razor.g.cs",
    string? globalConfig = BlazorWasmGlobalConfig
  )
  {
    CSharpAnalyzerTest<FormFieldCheckboxAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = new();
    if (globalConfig is not null)
    {
      csharpAnalyzerTest.TestState.AnalyzerConfigFiles.Add(("/.globalconfig", globalConfig));
    }

    csharpAnalyzerTest.TestState.Sources.Add(("Stubs.cs", Stubs));
    csharpAnalyzerTest.TestState.Sources.Add((sourcePath, source));
    return csharpAnalyzerTest;
  }

  private static DiagnosticResult Flag(string path, int line, int startColumn, int endColumn) =>
    new DiagnosticResult(id: "TWA0052", DiagnosticSeverity.Warning)
      .WithSpan(path, line, startColumn, line, endColumn);

  public static async Task Given_Lone_FluentCheckbox_In_FormField_Flags()
  {
    CSharpAnalyzerTest<FormFieldCheckboxAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(LoneCheckboxPage);
    csharpAnalyzerTest.ExpectedDiagnostics.Add(Flag("SettingsPage_razor.g.cs", 13, 5, 40));
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Hidden_OpenComponent_Reports_On_The_Mapped_Parameter()
  {
    const string source =
      """
      #region Purpose
      // Razor-shaped tree: OpenComponent is hidden, parameter maps to .razor tag.
      #endregion
      using Microsoft.AspNetCore.Components;
      using Microsoft.AspNetCore.Components.Rendering;
      using Microsoft.FluentUI.AspNetCore.Components;
      using TimeWarp.Architecture.Components;

      public class SettingsPage
      {
        protected void BuildRenderTree(RenderTreeBuilder builder)
        {
      #line hidden
          builder.OpenComponent<FormField>(1);
          builder.AddComponentParameter(2, "Label",
      #line 12 "/src/SettingsPage.razor"
            "Notifications"
      #line hidden
          );
          builder.AddAttribute(3, "ChildContent", (RenderFragment)(child =>
          {
            child.OpenComponent<FluentCheckbox>(4);
            child.CloseComponent();
          }));
          builder.CloseComponent();
      #line default
        }
      }
      """;

    CSharpAnalyzerTest<FormFieldCheckboxAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(source);
    csharpAnalyzerTest.ExpectedDiagnostics.Add(Flag("SettingsPage_razor.g.cs", 17, 7, 22));
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Lone_Checkbox_With_ValidationMessage_Still_Flags()
  {
    const string source =
      """
      #region Purpose
      // FormField with FluentCheckbox and ValidationMessage is still a lone checkbox field.
      #endregion
      using Microsoft.AspNetCore.Components;
      using Microsoft.AspNetCore.Components.Forms;
      using Microsoft.AspNetCore.Components.Rendering;
      using Microsoft.FluentUI.AspNetCore.Components;
      using TimeWarp.Architecture.Components;

      public class SettingsPage
      {
        protected void BuildRenderTree(RenderTreeBuilder builder)
        {
          builder.OpenComponent<FormField>(1);
          builder.AddAttribute(2, "ChildContent", (RenderFragment)(child =>
          {
            child.OpenComponent<FluentCheckbox>(3);
            child.CloseComponent();
            child.OpenComponent<ValidationMessage<bool>>(4);
            child.CloseComponent();
          }));
          builder.CloseComponent();
        }
      }
      """;

    CSharpAnalyzerTest<FormFieldCheckboxAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(source);
    csharpAnalyzerTest.ExpectedDiagnostics.Add(Flag("SettingsPage_razor.g.cs", 14, 5, 40));
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Renamed_Components_Namespace_Flags()
  {
    string source = LoneCheckboxPage.Replace(
      "using TimeWarp.Architecture.Components;",
      "using Contoso.App.Components;",
      StringComparison.Ordinal);
    CSharpAnalyzerTest<FormFieldCheckboxAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(source);
    csharpAnalyzerTest.ExpectedDiagnostics.Add(Flag("SettingsPage_razor.g.cs", 13, 5, 40));
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_FluentTextInput_In_FormField_Does_Not_Flag()
  {
    string source = LoneCheckboxPage.Replace("FluentCheckbox", "FluentTextInput", StringComparison.Ordinal);
    await Test(source).RunAsync();
  }

  public static async Task Given_Checkbox_With_Sibling_Input_Does_Not_Flag()
  {
    const string source =
      """
      #region Purpose
      // FormField with both a checkbox and another input is not a lone checkbox.
      #endregion
      using Microsoft.AspNetCore.Components;
      using Microsoft.AspNetCore.Components.Rendering;
      using Microsoft.FluentUI.AspNetCore.Components;
      using TimeWarp.Architecture.Components;

      public class SettingsPage
      {
        protected void BuildRenderTree(RenderTreeBuilder builder)
        {
          builder.OpenComponent<FormField>(1);
          builder.AddAttribute(2, "ChildContent", (RenderFragment)(child =>
          {
            child.OpenComponent<FluentCheckbox>(3);
            child.CloseComponent();
            child.OpenComponent<FluentTextInput>(4);
            child.CloseComponent();
          }));
          builder.CloseComponent();
        }
      }
      """;

    await Test(source).RunAsync();
  }

  public static async Task Given_Multiple_Checkboxes_In_FormField_Does_Not_Flag()
  {
    const string source =
      """
      #region Purpose
      // FormField grouping multiple checkboxes is not a lone checkbox.
      #endregion
      using Microsoft.AspNetCore.Components;
      using Microsoft.AspNetCore.Components.Rendering;
      using Microsoft.FluentUI.AspNetCore.Components;
      using TimeWarp.Architecture.Components;

      public class SettingsPage
      {
        protected void BuildRenderTree(RenderTreeBuilder builder)
        {
          builder.OpenComponent<FormField>(1);
          builder.AddAttribute(2, "ChildContent", (RenderFragment)(child =>
          {
            child.OpenComponent<FluentCheckbox>(3);
            child.CloseComponent();
            child.OpenComponent<FluentCheckbox>(4);
            child.CloseComponent();
          }));
          builder.CloseComponent();
        }
      }
      """;

    await Test(source).RunAsync();
  }

  public static async Task Given_Native_Element_Alongside_Checkbox_Does_Not_Flag()
  {
    const string source =
      """
      #region Purpose
      // FormField containing a native wrapper element is not a lone checkbox.
      #endregion
      using Microsoft.AspNetCore.Components;
      using Microsoft.AspNetCore.Components.Rendering;
      using Microsoft.FluentUI.AspNetCore.Components;
      using TimeWarp.Architecture.Components;

      public class SettingsPage
      {
        protected void BuildRenderTree(RenderTreeBuilder builder)
        {
          builder.OpenComponent<FormField>(1);
          builder.AddAttribute(2, "ChildContent", (RenderFragment)(child =>
          {
            child.OpenElement(3, "div");
            child.OpenComponent<FluentCheckbox>(4);
            child.CloseComponent();
            child.CloseElement();
          }));
          builder.CloseComponent();
        }
      }
      """;

    await Test(source).RunAsync();
  }

  public static async Task Given_Non_Razor_Generated_Tree_Does_Not_Flag()
  {
    await Test(LoneCheckboxPage, "Something.g.cs").RunAsync();
  }

  public static async Task Given_Non_Wasm_Compilation_Does_Not_Flag()
  {
    await Test(LoneCheckboxPage, globalConfig: null).RunAsync();
  }
}
