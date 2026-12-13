#region Purpose
// The chat-target API key eye button shows and hides the key, re-masks when the parent clears it, and follows Disabled.
#endregion

#region Design
// ClickRenderer (notification-copy-test-doubles.cs) fires the button's real onclick, so the test
// proves the rendered button flips the field, not a method reached by reflection. EditorHost owns
// ApiKey the way AiPage owns its command, and its TestClearKey button stands in for a save that
// empties the key. The first render's attributes come from ClickRenderer.Attributes; later values
// come from UpdatedAttributes, the attributes each diff sets, read last-wins. ChatTargetEditor
// renders alone on StaticRenderHost services, so no page fetch is involved. This file is not a
// standalone Jaribu runfile; CI runs the suite.
#endregion

namespace ChatTargetEditorKeyToggle_;

[TestTag("Unit")]
internal class ApiKeyToggle_Should_
{
  private const string InputQa = "ChatApiKeyInput";
  private const string ToggleQa = "ChatApiKeyToggle";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ApiKeyToggle_Should_>();

  public static async Task Mask_By_Default_With_An_Accessible_Toggle()
  {
    await using ServiceProvider serviceProvider = StaticRenderHost.CreateServices().BuildServiceProvider();
    await using ClickRenderer clickRenderer = new(serviceProvider);

    await clickRenderer.RenderAsync<EditorHost>();

    clickRenderer.Attributes[InputQa]["type"].ShouldBe("password");
    Dictionary<string, object?> toggle = clickRenderer.Attributes[ToggleQa];
    toggle["aria-label"].ShouldBe("Show API key");
    toggle["aria-pressed"].ShouldBe("false");
    toggle["type"].ShouldBe("button", "the toggle must never submit the form");
    toggle.ShouldNotContainKey("disabled");
    clickRenderer.ClickHandlers.ShouldContainKey(ToggleQa);
  }

  public static async Task Show_Then_Hide_The_Key_On_Click()
  {
    await using ServiceProvider serviceProvider = StaticRenderHost.CreateServices().BuildServiceProvider();
    await using ClickRenderer clickRenderer = new(serviceProvider);
    await clickRenderer.RenderAsync<EditorHost>();

    await clickRenderer.ClickAsync(ToggleQa);

    Last(clickRenderer, "type").ShouldBe("text");
    Last(clickRenderer, "aria-pressed").ShouldBe("true");
    clickRenderer.UpdatedLabels[^1].ShouldBe("Hide API key");

    await clickRenderer.ClickAsync(ToggleQa);

    Last(clickRenderer, "type").ShouldBe("password");
    Last(clickRenderer, "aria-pressed").ShouldBe("false");
    clickRenderer.UpdatedLabels[^1].ShouldBe("Show API key");
  }

  public static async Task Remask_When_The_Parent_Clears_The_Key()
  {
    await using ServiceProvider serviceProvider = StaticRenderHost.CreateServices().BuildServiceProvider();
    await using ClickRenderer clickRenderer = new(serviceProvider);
    await clickRenderer.RenderAsync<EditorHost>
    (
      new Dictionary<string, object?> { [nameof(EditorHost.InitialApiKey)] = "xai-test-key-610" }
    );
    await clickRenderer.ClickAsync(ToggleQa);
    Last(clickRenderer, "type").ShouldBe("text");

    await clickRenderer.ClickAsync(EditorHost.ClearKeyQa);

    Last(clickRenderer, "type").ShouldBe("password");
    Last(clickRenderer, "aria-pressed").ShouldBe("false");
    clickRenderer.UpdatedLabels[^1].ShouldBe("Show API key");
  }

  public static async Task Disable_The_Toggle_With_The_Input()
  {
    await using ServiceProvider serviceProvider = StaticRenderHost.CreateServices().BuildServiceProvider();
    await using ClickRenderer clickRenderer = new(serviceProvider);

    await clickRenderer.RenderAsync<EditorHost>
    (
      new Dictionary<string, object?> { [nameof(EditorHost.Disabled)] = true }
    );

    clickRenderer.Attributes[ToggleQa].ShouldContainKey("disabled");
    clickRenderer.Attributes[InputQa].ShouldContainKey("disabled");
  }

  private static object? Last(ClickRenderer clickRenderer, string name) =>
    clickRenderer.UpdatedAttributes.Last(attribute => attribute.Name == name).Value;

  private sealed class EditorHost : ComponentBase
  {
    public const string ClearKeyQa = "TestClearKey";

    [Parameter] public string InitialApiKey { get; set; } = "";

    [Parameter] public bool Disabled { get; set; }

    private string ApiKey { get; set; } = "";

    private bool Seeded { get; set; }

    protected override void OnParametersSet()
    {
      base.OnParametersSet();
      if (!Seeded)
      {
        ApiKey = InitialApiKey;
        Seeded = true;
      }
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<ChatTargetEditor>(0);
      builder.AddAttribute(1, nameof(ChatTargetEditor.ApiKey), ApiKey);
      builder.AddAttribute(2, nameof(ChatTargetEditor.ApiKeyChanged), EventCallback.Factory.Create<string>(this, value => ApiKey = value));
      builder.AddAttribute(3, nameof(ChatTargetEditor.Disabled), Disabled);
      builder.CloseComponent();
      builder.OpenElement(4, "button");
      builder.AddAttribute(5, "type", "button");
      builder.AddAttribute(6, "data-qa", ClearKeyQa);
      builder.AddAttribute(7, "onclick", EventCallback.Factory.Create(this, () => ApiKey = ""));
      builder.CloseElement();
    }
  }
}
