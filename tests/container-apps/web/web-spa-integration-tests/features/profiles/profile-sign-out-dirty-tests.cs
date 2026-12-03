#region Purpose
// Sign-out clears dirty form bits before the browser form POST.
#endregion

#region Design
// Task 542 review M3. The host is StaticRenderHost: no Aspire boot. A recording IJSRuntime
// snapshots AnyDirty when sign-out.js is imported. When the shell lock has already applied a
// prompt, sign-out waits until NoteApplied(false) before that import. The suite project is
// not a standalone Jaribu runfile; CI runs it.
#endregion

namespace ProfileSignOutDirty_;

using Microsoft.JSInterop;
using TimeWarp.Architecture.Features.Profiles;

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
    await host.Unsaved.SetFormDirty(Form, true);

    await host.SignOut();

    host.Js.DirtyAtImport.ShouldBe(false);
    host.Unsaved.AnyDirty.ShouldBeFalse();
    host.Unsaved.IsDirty(Form).ShouldBeFalse();
  }

  [Proves(typeof(NavigationPromptGate), nameof(NavigationPromptGate.WaitUntilQuietAsync))]
  public static async Task DirtyForm_Should_WaitUntilTheLockDropsThePrompt()
  {
    using Host host = new();
    await host.Unsaved.SetFormDirty(Form, true);
    host.Gate.NoteApplied(true);

    Task signingOut = host.SignOut();
    DateTime started = DateTime.UtcNow;
    while (host.Unsaved.AnyDirty || !host.Gate.IsWaiting)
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

    host.Js.Imports.ShouldBe(0);
    host.Gate.NoteApplied(false);
    await signingOut;

    host.Js.Imports.ShouldBe(1);
    host.Js.DirtyAtImport.ShouldBe(false);
    host.Unsaved.AnyDirty.ShouldBeFalse();
  }

  private sealed class Host : IDisposable
  {
    private readonly ServiceProvider Provider;
    private readonly IServiceScope Scope;
    private readonly RecordingJsRuntime Runtime = new();

    public Host()
    {
      ServiceCollection services = StaticRenderHost.CreateServices();
      for (int index = services.Count - 1; index >= 0; index--)
      {
        if (services[index].ServiceType == typeof(IJSRuntime))
        {
          services.RemoveAt(index);
        }
      }

      services.AddScoped<IJSRuntime>(_ => Runtime);
      Js = Runtime;
      Provider = services.BuildServiceProvider();
      Scope = Provider.CreateScope();
      Store = Scope.ServiceProvider.GetRequiredService<IStore>();
      Gate = Scope.ServiceProvider.GetRequiredService<NavigationPromptGate>();
      Runtime.AnyDirty = () => Unsaved.AnyDirty;
    }

    public IStore Store { get; }

    public NavigationPromptGate Gate { get; }

    public RecordingJsRuntime Js { get; }

    public UnsavedChangesState Unsaved => Store.GetState<UnsavedChangesState>();

    public Task SignOut() => Store.GetState<ProfileState>().SignOut();

    public void Dispose()
    {
      Scope.Dispose();
      Provider.Dispose();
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
