#region Purpose
// Render FilterBar with HtmlRenderer and pin the toolbar, search box, and debounced callback.
#endregion

#region Design
// FilterBar is a leaf that needs FluentUI services and a TimeProvider. The markup cases use
// the system clock. The debounce cases use a fake TimeProvider whose Delay completes only when
// the test releases it, so there is no sleep. FilterBar injects that clock and passes it to
// SearchDebouncer. The debouncer tests call that type directly. Two more cases go through the
// component: a zero delay publishes from the renderer, and dispose cancels a pending publish.
// Clear and Escape on a published value publish immediately, with no timer release. A repeat
// of the last published text, including a return to it before the delay, publishes nothing.
// The handlers are internal, so these cases call them on the bar.
#endregion

namespace FilterBarRender_;

[TestTag("Unit")]
internal class FilterBar_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FilterBar_Should_>();

  public static async Task Render_The_Toolbar_Role_And_Twe_Class()
  {
    string html = await RenderAsync([]);

    string root = RootTag(html);
    root.ShouldContain("twe-filter-bar");
    root.ShouldContain("role=\"toolbar\"");
    html.ShouldContain("fluent-text-input");
    html.ShouldNotContain("<style");
  }

  public static async Task Hide_The_Search_Box_When_ShowSearch_Is_False()
  {
    string html = await RenderAsync(new Dictionary<string, object?>
    {
      ["ShowSearch"] = false,
      ["SearchPlaceholder"] = "Find reports"
    });

    html.ShouldNotContain("fluent-text-input");
    html.ShouldNotContain("Find reports");
    RootTag(html).ShouldContain("role=\"toolbar\"");
  }

  public static async Task Render_The_Placeholder_And_The_Value()
  {
    string html = await RenderAsync(new Dictionary<string, object?>
    {
      ["SearchPlaceholder"] = "Find reports",
      ["SearchText"] = "acme"
    });

    html.ShouldContain("Find reports");
    html.ShouldContain("acme");
  }

  public static async Task Render_ChildContent()
  {
    string html = await RenderAsync(new Dictionary<string, object?>
    {
      ["ShowSearch"] = false,
      ["ChildContent"] = (RenderFragment)(renderTreeBuilder =>
      {
        renderTreeBuilder.OpenElement(0, "span");
        renderTreeBuilder.AddAttribute(1, "data-qa", "FilterChild");
        renderTreeBuilder.AddContent(2, "Status");
        renderTreeBuilder.CloseElement();
      })
    });

    html.ShouldContain("data-qa=\"FilterChild\"");
    html.ShouldContain("Status");
  }

  public static async Task Merge_Class_And_Extra_Attributes_On_The_Root()
  {
    string html = await RenderAsync(new Dictionary<string, object?>
    {
      ["ShowSearch"] = false,
      ["Class"] = "is-open",
      ["id"] = "filters",
      ["data-qa"] = "FilterBar"
    });

    string root = RootTag(html);
    root.ShouldContain("twe-filter-bar");
    root.ShouldContain("is-open");
    root.ShouldContain("id=\"filters\"");
    root.ShouldContain("data-qa=\"FilterBar\"");
  }

  public static async Task Several_Keystrokes_Produce_One_Callback_With_The_Last_Text()
  {
    ManualDelay clockManualDelay = new();
    List<string> seen = [];
    SearchDebouncer searchDebouncer = new(clockManualDelay);
    Task first = Schedule(searchDebouncer, seen, "a");
    Task second = Schedule(searchDebouncer, seen, "ac");
    Task third = Schedule(searchDebouncer, seen, "acme");
    clockManualDelay.Release();
    await Task.WhenAll(first, second, third);
    searchDebouncer.Dispose();

    seen.ShouldBe(["acme"]);
  }

  public static async Task A_Clear_Fires_Immediately_And_Drops_The_Pending_Text()
  {
    ManualDelay clockManualDelay = new();
    List<string> seen = [];
    SearchDebouncer searchDebouncer = new(clockManualDelay);
    Task typed = Schedule(searchDebouncer, seen, "acme");
    Task cleared = searchDebouncer.ScheduleAsync("", TimeSpan.FromMilliseconds(300), immediate: true, Publish(seen));
    seen.ShouldBe([""]);
    clockManualDelay.Release();
    await Task.WhenAll(typed, cleared);
    searchDebouncer.Dispose();

    seen.ShouldBe([""]);
  }

  public static async Task Dispose_Cancels_The_Pending_Callback()
  {
    ManualDelay clockManualDelay = new();
    List<string> seen = [];
    SearchDebouncer searchDebouncer = new(clockManualDelay);
#pragma warning disable CA2025 // The pending wait is what dispose must cancel.
    Task pending = Schedule(searchDebouncer, seen, "acme");
    searchDebouncer.Dispose();
#pragma warning restore CA2025
    clockManualDelay.Release();
    await pending;
    await searchDebouncer.ScheduleAsync("later", TimeSpan.FromMilliseconds(300), immediate: true, Publish(seen));

    seen.ShouldBeEmpty();
  }

  public static async Task The_Bar_Publishes_Immediately_When_The_Delay_Is_Zero()
  {
    List<string> seen = [];
    (FilterBar filterBar, HtmlRenderer htmlRenderer) = await MountAsync(new Dictionary<string, object?>
    {
      ["SearchDelay"] = TimeSpan.Zero,
      ["SearchTextChanged"] = EventCallback.Factory.Create<string>(new object(), (string text) => seen.Add(text))
    });
    await using (htmlRenderer)
    {
      await htmlRenderer.Dispatcher.InvokeAsync(() => filterBar.OnSearchChanged("acme"));
    }

    seen.ShouldBe(["acme"]);
  }

  public static async Task Disposing_The_Bar_Drops_The_Pending_Callback()
  {
    ManualDelay clockManualDelay = new();
    List<string> seen = [];
    (FilterBar filterBar, HtmlRenderer htmlRenderer) = await MountAsync(
      new Dictionary<string, object?>
      {
        ["SearchTextChanged"] = EventCallback.Factory.Create<string>(new object(), (string text) => seen.Add(text))
      },
      clockManualDelay);
    await using (htmlRenderer)
    {
#pragma warning disable CA2025 // Dispose must cancel this in-flight wait.
      Task pending = filterBar.OnSearchChanged("acme");
      filterBar.Dispose();
#pragma warning restore CA2025
      clockManualDelay.Release();
      await pending;
    }

    seen.ShouldBeEmpty();
  }

  public static async Task A_Clear_Of_Published_Text_Fires_Immediately_On_The_Bar()
  {
    ManualDelay clockManualDelay = new();
    List<string> seen = [];
    (FilterBar filterBar, HtmlRenderer htmlRenderer) = await MountAsync(Listening(seen, "acme"), clockManualDelay);
    await using (htmlRenderer)
    {
      await htmlRenderer.Dispatcher.InvokeAsync(() => filterBar.OnSearchChanged(""));
    }

    seen.ShouldBe([""]);
  }

  public static async Task Escape_On_Published_Text_Fires_Immediately_On_The_Bar()
  {
    ManualDelay clockManualDelay = new();
    List<string> seen = [];
    (FilterBar filterBar, HtmlRenderer htmlRenderer) = await MountAsync(Listening(seen, "acme"), clockManualDelay);
    await using (htmlRenderer)
    {
      await htmlRenderer.Dispatcher.InvokeAsync(() => filterBar.OnSearchKeyDown(EscapeKey()));
    }

    seen.ShouldBe([""]);
  }

  public static async Task Repeated_Text_Does_Not_Publish_Again()
  {
    ManualDelay clockManualDelay = new();
    List<string> seen = [];
    (FilterBar filterBar, HtmlRenderer htmlRenderer) = await MountAsync(Listening(seen, "acme"), clockManualDelay);
    await using (htmlRenderer)
    {
      await htmlRenderer.Dispatcher.InvokeAsync(async () =>
      {
        await filterBar.OnSearchChanged("acme");
        Task drifted = filterBar.OnSearchChanged("acmex");
        await filterBar.OnSearchChanged("acme");
        clockManualDelay.Release();
        await drifted;
        await filterBar.OnSearchKeyDown(EscapeKey());
        await filterBar.OnSearchChanged("");
        await filterBar.OnSearchKeyDown(EscapeKey());
      });
    }

    seen.ShouldBe([""]);
  }

  public static async Task Text_That_Returns_To_The_Published_Value_Before_The_Delay_Publishes_Nothing()
  {
    ManualDelay clockManualDelay = new();
    List<string> seen = [];
    (FilterBar filterBar, HtmlRenderer htmlRenderer) = await MountAsync(Listening(seen), clockManualDelay);
    await using (htmlRenderer)
    {
      await htmlRenderer.Dispatcher.InvokeAsync(async () =>
      {
        Task pending = filterBar.OnSearchChanged("acme");
        await filterBar.OnSearchChanged("");
        await filterBar.OnSearchKeyDown(EscapeKey());
        clockManualDelay.Release();
        await pending;
      });
    }

    seen.ShouldBeEmpty();
  }

  private static Task Schedule(SearchDebouncer searchDebouncer, List<string> seen, string text) =>
    searchDebouncer.ScheduleAsync(text, TimeSpan.FromMilliseconds(300), immediate: false, Publish(seen));

  private static Func<string, Task> Publish(List<string> seen) =>
    text =>
    {
      seen.Add(text);
      return Task.CompletedTask;
    };

  private static Dictionary<string, object?> Listening(List<string> seen, string? searchText = null)
  {
    Dictionary<string, object?> parameters = new()
    {
      ["SearchTextChanged"] = EventCallback.Factory.Create<string>(new object(), (string text) => seen.Add(text))
    };
    if (searchText is not null)
    {
      parameters["SearchText"] = searchText;
    }

    return parameters;
  }

  private static KeyboardEventArgs EscapeKey() => new() { Key = "Escape" };

  private static async Task<string> RenderAsync(Dictionary<string, object?> parameters)
  {
    await using ServiceProvider serviceProvider = Services(System.TimeProvider.System);
    await using HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    string html = await htmlRenderer.Dispatcher.InvokeAsync(async () =>
      (await htmlRenderer.RenderComponentAsync<FilterBar>(ParameterView.FromDictionary(parameters))).ToHtmlString());
    return WebUtility.HtmlDecode(html);
  }

  private static async Task<(FilterBar Bar, HtmlRenderer Renderer)> MountAsync(
    Dictionary<string, object?> parameters,
    TimeProvider? clockTimeProvider = null)
  {
    ServiceProvider serviceProvider = Services(clockTimeProvider ?? System.TimeProvider.System);
    HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    FilterBar? filterBar = null;
    Dictionary<string, object?> attributes = new(parameters)
    {
      ["Capture"] = (Action<FilterBar>)(capturedFilterBar => filterBar = capturedFilterBar)
    };
    await htmlRenderer.Dispatcher.InvokeAsync(async () =>
      await htmlRenderer.RenderComponentAsync<FilterBarHost>(ParameterView.FromDictionary(attributes)));
    filterBar.ShouldNotBeNull();
    return (filterBar, htmlRenderer);
  }

  private static ServiceProvider Services(TimeProvider clockTimeProvider)
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddLogging();
    serviceCollection.AddFluentUIComponents();
    serviceCollection.AddSingleton(clockTimeProvider);
    serviceCollection.AddSingleton<IJSRuntime, NoopJsRuntime>();
    return serviceCollection.BuildServiceProvider();
  }

  private static string RootTag(string html)
  {
    int classAt = html.IndexOf("twe-filter-bar", StringComparison.Ordinal);
    classAt.ShouldBeGreaterThan(-1, "filter bar rendered no root");
    int start = html.LastIndexOf('<', classAt, StringComparison.Ordinal);
    int end = html.IndexOf('>', classAt, StringComparison.Ordinal);
    return html.Substring(start, end - start + 1);
  }

  internal sealed class FilterBarHost : ComponentBase
  {
    [Parameter] public Action<FilterBar>? Capture { get; set; }
    [Parameter] public TimeSpan SearchDelay { get; set; } = TimeSpan.FromMilliseconds(300);
    [Parameter] public string? SearchText { get; set; }
    [Parameter] public EventCallback<string> SearchTextChanged { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<FilterBar>(0);
      builder.AddAttribute(1, "SearchDelay", SearchDelay);
      builder.AddAttribute(2, "SearchText", SearchText);
      builder.AddAttribute(3, "SearchTextChanged", SearchTextChanged);
      builder.AddComponentReferenceCapture(4, instance => Capture?.Invoke((FilterBar)instance));
      builder.CloseComponent();
    }
  }

  internal sealed class NoopJsRuntime : IJSRuntime
  {
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
      ValueTask.FromResult(default(TValue)!);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
      ValueTask.FromResult(default(TValue)!);
  }

  private sealed class ManualDelay : TimeProvider
  {
    private readonly List<(TimerCallback Callback, object? State)> Waits = [];

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
      lock (Waits)
      {
        Waits.Add((callback, state));
      }

      return new IdleTimer();
    }

    public void Release()
    {
      (TimerCallback Callback, object? State)[] pending;
      lock (Waits)
      {
        pending = [.. Waits];
        Waits.Clear();
      }

      foreach ((TimerCallback timerCallback, object? state) in pending)
      {
        timerCallback(state);
      }
    }

    private sealed class IdleTimer : ITimer
    {
      public bool Change(TimeSpan dueTime, TimeSpan period) => true;

      public void Dispose()
      {
      }

      public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
  }
}
