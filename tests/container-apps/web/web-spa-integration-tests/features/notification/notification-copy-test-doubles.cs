#region Purpose
// Test doubles for the clipboard copy tests: an in-proc SPA, a recording IJSRuntime, and a
// minimal click-and-read Renderer.
#endregion

#region Design
// Shared by CopyMessage_Should_ (shell rows) and CopyMessageBar_Should_
// (page-local bars). The clipboard is an externality, so IJSRuntime is a recording fake
// (import → module → "WriteText"); throwing a JSException from the module stands in for a
// denied clipboard, and a TaskCanceledException for a JS-interop timeout.
// ClickRenderer records every element's onclick handler id and aria-label by data-qa, in render
// order, from full element frames; it also records each aria-label a diff sets, so a test can
// see a re-rendered button's new label without painting a fresh host. Attributes keeps every
// attribute of the last full frame for each data-qa, and UpdatedAttributes every attribute a
// diff sets, in order, so a test can read a re-rendered input's type or aria-pressed.
#endregion

namespace NotificationCopy_;

internal sealed class CopySpa : ISpaTestApplication, IDisposable
{
  public IServiceProvider ServiceProvider { get; }
  public RecordingJsRuntime RecordingJsRuntime { get; }

  public CopySpa(bool clipboardThrows, bool clipboardTimesOut = false)
  {
    RecordingJsRuntime = new RecordingJsRuntime(clipboardThrows, clipboardTimesOut);
    ServiceCollection serviceCollection = new();

    serviceCollection.AddLogging();
    serviceCollection.AddFluentUIComponents();
    serviceCollection.AddWebSpaGeneratedMediator();
    serviceCollection.AddTimeWarpState
    (
      timeWarpStateOptions =>
      {
        timeWarpStateOptions.Assemblies =
        [
          typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly,
          typeof(TimeWarp.State.Plus.AssemblyMarker).Assembly
        ];
      }
    );
    serviceCollection.AddTimeWarpStateBlazor();
    serviceCollection.AddAuthorizationCore();

    serviceCollection.AddTimeWarpStatePersistence();
    serviceCollection.AddScoped<AuthenticationStateProvider, AnonymousAuthenticationStateProvider>();
    serviceCollection.AddSingleton<IJSRuntime>(RecordingJsRuntime);
    serviceCollection.AddScoped<NavigationManager, TestNavigationManager>();

    ServiceProvider = serviceCollection.BuildServiceProvider();
  }

  public void Dispose()
  {
    if (ServiceProvider is IDisposable disposable)
    {
      disposable.Dispose();
    }
  }
}

internal sealed class AnonymousAuthenticationStateProvider : AuthenticationStateProvider
{
  public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
    Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));
}

#pragma warning disable BL0006
internal sealed class ClickRenderer : Renderer
{
  public ClickRenderer(IServiceProvider serviceProvider)
    : base(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>())
  {
  }

  public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();

  protected override RendererInfo RendererInfo { get; } = new("Test", isInteractive: false);

  public Dictionary<string, ulong> ClickHandlers { get; } = [];

  public Dictionary<string, string> Labels { get; } = [];

  public Dictionary<string, List<ulong>> AllClickHandlers { get; } = [];

  public Dictionary<string, List<string>> AllLabels { get; } = [];

  public List<string> UpdatedLabels { get; } = [];

  public Dictionary<string, Dictionary<string, object?>> Attributes { get; } = [];

  public List<(string Name, object? Value)> UpdatedAttributes { get; } = [];

  public Task RenderAsync<TComponent>(IDictionary<string, object?>? parameters = null) where TComponent : IComponent =>
    Dispatcher.InvokeAsync(() =>
    {
      IComponent component = InstantiateComponent(typeof(TComponent));
      int componentId = AssignRootComponentId(component);
      ParameterView parameterView = parameters is null ? ParameterView.Empty : ParameterView.FromDictionary(parameters);
      return RenderRootComponentAsync(componentId, parameterView);
    });

  public Task ClickAsync(string dataQa) =>
    Dispatcher.InvokeAsync(() =>
      DispatchEventAsync(ClickHandlers[dataQa], fieldInfo: null, new MouseEventArgs()));

  public Task ClickAsync(string dataQa, int index) =>
    Dispatcher.InvokeAsync(() =>
      DispatchEventAsync(AllClickHandlers[dataQa][index], fieldInfo: null, new MouseEventArgs()));

  protected override void HandleException(Exception exception) =>
    ExceptionDispatchInfo.Capture(exception).Throw();

  protected override Task UpdateDisplayAsync(in RenderBatch renderBatch)
  {
    ArrayRange<RenderTreeFrame> framesArrayRange = renderBatch.ReferenceFrames;
    for (int diff = 0; diff < renderBatch.UpdatedComponents.Count; diff++)
    {
      ArrayBuilderSegment<RenderTreeEdit> editsArrayBuilderSegment = renderBatch.UpdatedComponents.Array[diff].Edits;
      for (int edit = 0; edit < editsArrayBuilderSegment.Count; edit++)
      {
        RenderTreeEdit changeRenderTreeEdit = editsArrayBuilderSegment.Array[editsArrayBuilderSegment.Offset + edit];
        if (changeRenderTreeEdit.Type != RenderTreeEditType.SetAttribute)
        {
          continue;
        }

        RenderTreeFrame setRenderTreeFrame = framesArrayRange.Array[changeRenderTreeEdit.ReferenceFrameIndex];
        UpdatedAttributes.Add((setRenderTreeFrame.AttributeName, setRenderTreeFrame.AttributeValue));
        if (setRenderTreeFrame is { AttributeName: "aria-label", AttributeValue: string updated })
        {
          UpdatedLabels.Add(updated);
        }
      }
    }

    for (int index = 0; index < framesArrayRange.Count; index++)
    {
      if (framesArrayRange.Array[index].FrameType != RenderTreeFrameType.Element)
      {
        continue;
      }

      string? dataQa = null;
      string? label = null;
      ulong onClick = 0;
      Dictionary<string, object?> attributes = [];
      for (int attribute = index + 1;
        attribute < framesArrayRange.Count && framesArrayRange.Array[attribute].FrameType == RenderTreeFrameType.Attribute;
        attribute++)
      {
        RenderTreeFrame renderTreeFrame = framesArrayRange.Array[attribute];
        attributes[renderTreeFrame.AttributeName] = renderTreeFrame.AttributeValue;
        if (renderTreeFrame.AttributeName == "data-qa")
        {
          dataQa = renderTreeFrame.AttributeValue as string;
        }
        else if (renderTreeFrame.AttributeName == "aria-label")
        {
          label = renderTreeFrame.AttributeValue as string;
        }
        else if (renderTreeFrame.AttributeName == "onclick" && renderTreeFrame.AttributeEventHandlerId != 0)
        {
          onClick = renderTreeFrame.AttributeEventHandlerId;
        }
      }

      if (dataQa is null)
      {
        continue;
      }

      Attributes[dataQa] = attributes;

      if (onClick != 0)
      {
        ClickHandlers[dataQa] = onClick;
        Add(AllClickHandlers, dataQa, onClick);
      }

      if (label is not null)
      {
        Labels[dataQa] = label;
        Add(AllLabels, dataQa, label);
      }
    }

    return Task.CompletedTask;
  }

  private static void Add<TValue>(Dictionary<string, List<TValue>> values, string dataQa, TValue value)
  {
    if (!values.TryGetValue(dataQa, out List<TValue>? list))
    {
      list = [];
      values[dataQa] = list;
    }

    list.Add(value);
  }
}
#pragma warning restore BL0006

internal sealed class RecordingJsRuntime : IJSRuntime
{
  public RecordingJsRuntime(bool clipboardThrows, bool clipboardTimesOut)
  {
    RecordingModule = new RecordingModule(clipboardThrows, clipboardTimesOut);
  }

  public string? ImportedSpecifier { get; private set; }
  public RecordingModule RecordingModule { get; }

#pragma warning disable BL0016
  public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
    InvokeAsync<TValue>(identifier, CancellationToken.None, args);
#pragma warning restore BL0016

  public ValueTask<TValue> InvokeAsync<TValue>
  (
    string identifier,
    CancellationToken cancellationToken,
    object?[]? args
  )
  {
    if (identifier == "import" && args is [ClipboardJsModule.Specifier])
    {
      ImportedSpecifier = ClipboardJsModule.Specifier;
      return ValueTask.FromResult((TValue)(object)RecordingModule);
    }

    return ValueTask.FromResult<TValue>(default!);
  }
}

internal sealed class RecordingModule : IJSObjectReference
{
  private readonly bool Throws;
  private readonly bool TimesOut;

  public RecordingModule(bool throws, bool timesOut)
  {
    Throws = throws;
    TimesOut = timesOut;
  }

  public List<(string Export, string Text)> Calls { get; } = [];

#pragma warning disable BL0016
  public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
    InvokeAsync<TValue>(identifier, CancellationToken.None, args);
#pragma warning restore BL0016

  public ValueTask<TValue> InvokeAsync<TValue>
  (
    string identifier,
    CancellationToken cancellationToken,
    object?[]? args
  )
  {
    Calls.Add((identifier, args is [string text] ? text : string.Empty));
    if (Throws)
    {
      throw new JSException("NotAllowedError: Write permission denied.");
    }

    if (TimesOut)
    {
      throw new TaskCanceledException("JS interop call timed out.");
    }

    return ValueTask.FromResult<TValue>(default!);
  }

  public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
