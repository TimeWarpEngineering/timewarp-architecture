#region Purpose
// Sign-out clears dirty form bits before the browser form POST.
#endregion

#region Design
// Review M3. The host is StaticRenderHost: no Aspire boot. A recording IJSRuntime
// snapshots AnyDirty when sign-out.js is imported. When the shell lock has already applied a
// prompt, sign-out waits until NoteApplied(false) before that import. The suite project is
// not a standalone Jaribu runfile; CI runs it.
#endregion

namespace ProfileSignOutDirty_;

[TestTag("Unit")]
internal class SignOut_Given_
{
  private const string Form = "test-form";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SignOut_Given_>();

  [Proves(typeof(ProfileState.SignOutActionSet.Handler), nameof(ProfileState.SignOutActionSet.Handler.Handle))]
  public static async Task DirtyForm_Should_ClearBeforeTheBrowserPost()
  {
    using Host host = new();
    await host.UnsavedChangesState.SetFormDirty(Form, true);

    await host.SignOut();

    host.JsRecordingJsRuntime.DirtyAtImport.ShouldBe(false);
    host.UnsavedChangesState.AnyDirty.ShouldBeFalse();
    host.UnsavedChangesState.IsDirty(Form).ShouldBeFalse();
  }

  [Proves(typeof(NavigationPromptGate), nameof(NavigationPromptGate.WaitUntilQuietAsync))]
  public static async Task DirtyForm_Should_WaitUntilTheLockDropsThePrompt()
  {
    using Host host = new();
    await host.UnsavedChangesState.SetFormDirty(Form, true);
    host.NavigationPromptGate.NoteApplied(true);

    Task signingOut = host.SignOut();
    DateTime started = DateTime.UtcNow;
    while (host.UnsavedChangesState.AnyDirty || !host.NavigationPromptGate.IsWaiting)
    {
      if (signingOut.IsFaulted)
      {
        await signingOut;
      }

      if (DateTime.UtcNow - started > TimeSpan.FromSeconds(2))
      {
        throw new TimeoutException("Sign-out did not wait for the navigation prompt.");
      }

      await Task.Delay(10);
    }

    host.JsRecordingJsRuntime.Imports.ShouldBe(0);
    host.NavigationPromptGate.NoteApplied(false);
    await signingOut;

    host.JsRecordingJsRuntime.Imports.ShouldBe(1);
    host.JsRecordingJsRuntime.DirtyAtImport.ShouldBe(false);
    host.UnsavedChangesState.AnyDirty.ShouldBeFalse();
  }

  private sealed class Host : IDisposable
  {
    private readonly ServiceProvider ServiceProvider;
    private readonly IServiceScope ServiceScope;
    private readonly RecordingJsRuntime RecordingJsRuntime = new();

    public Host()
    {
      ServiceCollection serviceCollection = StaticRenderHost.CreateServices();
      for (int index = serviceCollection.Count - 1; index >= 0; index--)
      {
        if (serviceCollection[index].ServiceType == typeof(IJSRuntime))
        {
          serviceCollection.RemoveAt(index);
        }
      }

      serviceCollection.AddScoped<IJSRuntime>(_ => RecordingJsRuntime);
      JsRecordingJsRuntime = RecordingJsRuntime;
      ServiceProvider = serviceCollection.BuildServiceProvider();
      ServiceScope = ServiceProvider.CreateScope();
      Store = ServiceScope.ServiceProvider.GetRequiredService<IStore>();
      NavigationPromptGate = ServiceScope.ServiceProvider.GetRequiredService<NavigationPromptGate>();
      RecordingJsRuntime.AnyDirty = () => UnsavedChangesState.AnyDirty;
    }

    public IStore Store { get; }

    public NavigationPromptGate NavigationPromptGate { get; }

    public RecordingJsRuntime JsRecordingJsRuntime { get; }

    public UnsavedChangesState UnsavedChangesState => Store.GetState<UnsavedChangesState>();

    public Task SignOut() => Store.GetState<ProfileState>().SignOut();

    public void Dispose()
    {
      ServiceScope.Dispose();
      ServiceProvider.Dispose();
    }
  }

  private sealed class RecordingJsRuntime : IJSRuntime
  {
    public int Imports { get; private set; }

    public bool? DirtyAtImport { get; private set; }

    public Func<bool> AnyDirty { get; set; } = () => false;

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
      if (identifier == "import")
      {
        Imports++;
        DirtyAtImport = AnyDirty();
        throw new JSException("no browser");
      }

      return ValueTask.FromResult(default(TValue)!);
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
      _ = cancellationToken;
      if (identifier == "import")
      {
        Imports++;
        DirtyAtImport = AnyDirty();
        throw new JSException("no browser");
      }

      return ValueTask.FromResult(default(TValue)!);
    }
  }
}
