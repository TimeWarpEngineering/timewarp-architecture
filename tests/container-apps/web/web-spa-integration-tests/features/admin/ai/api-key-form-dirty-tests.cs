#region Purpose
// The site and personal API-key fields report dirty without storing the secret.
#endregion

#region Design
// Task 543. The suite project is not a standalone Jaribu runfile. Dirty means the password
// field is non-empty. Clearing it, or a successful save that clears it, reports clean.
// Disposal goes through the renderer, which calls DisposeAsync and not Dispose. That path
// clears the key and releases the store subscription. UnsavedChangesState, the key-status
// state, and session storage are checked for the secret string. No navigation is dispatched.
#endregion

namespace ApiKeyFormDirty_;

using System.Reflection;
using System.Security.Claims;
using Blazored.SessionStorage;
using FakeItEasy;
using FakeItEasy.Core;
using Microsoft.AspNetCore.Components;
using TimeWarp.Foundation.Features;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.Extensions.Logging;
using TimeWarp.Architecture.Features.Admin.Ai;
using TimeWarp.Architecture.Features.AgentChats;
using TimeWarp.Architecture.Features.Analytics;
using TimeWarp.Architecture.Features.Profiles;
using TimeWarp.Architecture.Features.Settings;
using TimeWarp.Identity;

[TestTag("Unit")]
internal class ApiKeyForms_Dirty_Should_
{
  private const string Secret = "xai-test-secret";

  private static readonly string SiteForm =
    FormSuggestionState.KeyFor(typeof(XaiApiKeyState.SetXaiApiKeyActionSet.Action));

  private static readonly string UserForm =
    FormSuggestionState.KeyFor(typeof(UserXaiApiKeyState.SetUserXaiApiKeyActionSet.Action));

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ApiKeyForms_Dirty_Should_>();

  public static async Task SiteKey_Should_FlipWithoutStoringTheSecret()
  {
    await using KeySession<AiPage> session = await KeySession<AiPage>.Open(new SiteServer());
    SetXaiApiKey.Command command = Property<SetXaiApiKey.Command>(session.Page, "Command");
    await Exercise(
      session,
      command,
      SiteForm,
      "SaveAsync",
      () => session.Store.GetState<XaiApiKeyState>());
  }

  public static async Task UserKey_Should_FlipWithoutStoringTheSecret()
  {
    await using KeySession<ProfilePage> session = await KeySession<ProfilePage>.Open(new UserServer());
    SetUserXaiApiKey.Command command = Property<SetUserXaiApiKey.Command>(session.Page, "KeyCommand");
    await Exercise(
      session,
      command,
      UserForm,
      "SaveKeyAsync",
      () => session.Store.GetState<UserXaiApiKeyState>());
  }

  private static async Task Exercise<TPage>(
    KeySession<TPage> session,
    object command,
    string form,
    string saveMethod,
    Func<object> keyState)
    where TPage : ComponentBase, IAsyncDisposable
  {
    await session.AfterRender();
    session.Unsaved.IsDirty(form).ShouldBeFalse();

    SetKey(command, Secret);
    await session.AfterRender();
    session.Unsaved.IsDirty(form).ShouldBeTrue();
    SecretIsAbsent(session, keyState());

    SetKey(command, "");
    await session.AfterRender();
    session.Unsaved.IsDirty(form).ShouldBeFalse();

    SetKey(command, Secret);
    await session.AfterRender();
    session.Unsaved.IsDirty(form).ShouldBeTrue();
    await session.Call(saveMethod);
    KeyOf(command).ShouldBeEmpty();
    await session.AfterRender();
    session.Unsaved.IsDirty(form).ShouldBeFalse();
    SecretIsAbsent(session, keyState());

    SetKey(command, Secret);
    await session.AfterRender();
    session.Unsaved.IsDirty(form).ShouldBeTrue();
    await session.ReleaseComponents();
    session.Unsaved.IsDirty(form).ShouldBeFalse();
    SecretIsAbsent(session, keyState());
    ComponentStateDisposal.ShouldHaveReleasedStoreSubscription(session.Page);
  }

  private static void SetKey(object command, string value) =>
    command.GetType().GetProperty("ApiKey")?.SetValue(command, value);

  private static string KeyOf(object command) =>
    (string)(command.GetType().GetProperty("ApiKey")?.GetValue(command) ?? "");

  private static void SecretIsAbsent<TPage>(KeySession<TPage> session, object keyState)
    where TPage : ComponentBase
  {
    foreach (string form in session.Unsaved.Forms.Keys)
    {
      form.ShouldNotContain(Secret);
    }

    foreach (object state in new[] { session.Unsaved, keyState })
    {
      foreach (PropertyInfo property in state.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public))
      {
        if (property.GetValue(state) is string text)
        {
          text.ShouldNotContain(Secret);
        }
      }
    }

    ISessionStorageService storage = session.Services.GetRequiredService<ISessionStorageService>();
    foreach (ICompletedFakeObjectCall call in Fake.GetCalls(storage))
    {
      foreach (object? argument in call.Arguments)
      {
        if (argument is string text)
        {
          text.ShouldNotContain(Secret);
        }
      }
    }
  }

  private static T Property<T>(object page, string name)
  {
    PropertyInfo property = page.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic)
      ?? throw new InvalidOperationException(name);
    return (T)(property.GetValue(page) ?? throw new InvalidOperationException(name));
  }

  private sealed class KeySession<TPage> : IAsyncDisposable
    where TPage : ComponentBase
  {
    private readonly ServiceProvider Provider;
    private readonly IServiceScope Scope;
    private readonly InteractiveHtmlRenderer Renderer;

    private KeySession(ServiceProvider provider, IServiceScope scope, InteractiveHtmlRenderer renderer, TPage page)
    {
      Provider = provider;
      Scope = scope;
      Renderer = renderer;
      Page = page;
      Services = scope.ServiceProvider;
      Store = Services.GetRequiredService<IStore>();
    }

    public TPage Page { get; }

    public IServiceProvider Services { get; }

    public IStore Store { get; }

    public UnsavedChangesState Unsaved => Store.GetState<UnsavedChangesState>();

    public static async Task<KeySession<TPage>> Open(IWebServerApiService server)
    {
      ClaimsIdentity identity = new([new Claim(ClaimTypes.Name, "ada")], authenticationType: "test");
      ServiceCollection services = StaticRenderHost.CreateServices(user: new ClaimsPrincipal(identity));
      services.AddScoped<IWebServerApiService>(_ => server);
      ServiceProvider provider = services.BuildServiceProvider();
      IServiceScope scope = provider.CreateScope();
      InteractiveHtmlRenderer renderer = new(scope.ServiceProvider, scope.ServiceProvider.GetRequiredService<ILoggerFactory>());
      Capture<TPage> capture = new();
      await renderer.Dispatcher.InvokeAsync(async () =>
      {
        HtmlRootComponent root = renderer.BeginRenderingComponent(
          typeof(PageHost<TPage>),
          ParameterView.FromDictionary(new Dictionary<string, object?>
          {
            [nameof(PageHost<>.Capture)] = capture,
          }));
        await root.QuiescenceTask;
      });
      TPage page = capture.Page ?? throw new InvalidOperationException(typeof(TPage).Name + " did not render.");
      return new KeySession<TPage>(provider, scope, renderer, page);
    }

    public Task ReleaseComponents() => ((IAsyncDisposable)Renderer).DisposeAsync().AsTask();

    public Task AfterRender() =>
      Renderer.Dispatcher.InvokeAsync(() => InteractiveHtmlRenderer.InvokeAfterRenderAsync(Page));

    public Task Call(string name) =>
      Renderer.Dispatcher.InvokeAsync(async () =>
      {
        MethodInfo method = typeof(TPage).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)
          ?? throw new InvalidOperationException(name);
        Task task = (Task?)method.Invoke(Page, null) ?? throw new InvalidOperationException(name);
        await task;
      });

    public async ValueTask DisposeAsync()
    {
      await ((IAsyncDisposable)Renderer).DisposeAsync();
      Scope.Dispose();
      await Provider.DisposeAsync();
    }
  }

  private sealed class Capture<TPage>
    where TPage : class
  {
    public TPage? Page { get; set; }
  }

  private sealed class PageHost<TPage> : ComponentBase
    where TPage : ComponentBase
  {
    [Parameter] public Capture<TPage>? Capture { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<CascadingAuthenticationState>(0);
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(child =>
      {
        child.OpenComponent<TPage>(0);
        child.AddComponentReferenceCapture(1, instance =>
        {
          if (Capture is not null)
          {
            Capture.Page = (TPage)instance;
          }
        });
        child.CloseComponent();
      }));
      builder.CloseComponent();
    }
  }

  private sealed class SiteServer : IWebServerApiService
  {
    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest request,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      _ = request;
      cancellationToken.ThrowIfCancellationRequested();
      object outcome;
      if (typeof(TResponse) == typeof(GetSiteSettings.Response))
      {
        outcome = new GetSiteSettings.Response(
          entraSignInEnabled: true,
          entraAllowBootstrap: false,
          passkeyPromptMode: PasskeyPromptMode.Soft,
          assistantName: "Akili",
          version: 1,
          xaiByokMode: XaiByokMode.Allow);
      }
      else if (typeof(TResponse) == typeof(GetXaiApiKeyStatus.Response))
      {
        outcome = new GetXaiApiKeyStatus.Response(
          managedByHost: false,
          configured: false,
          storageAvailable: true,
          canChange: true,
          needsReplacement: false,
          suffix: null,
          setAt: null,
          setByPrincipalId: null,
          setupHint: XaiChatDefaults.DeployedSetupHint);
      }
      else if (typeof(TResponse) == typeof(SetXaiApiKey.Response))
      {
        outcome = new SetXaiApiKey.Response(
          managedByHost: false,
          configured: true,
          storageAvailable: true,
          canChange: true,
          needsReplacement: false,
          suffix: "tail",
          setAt: null,
          setByPrincipalId: null,
          setupHint: XaiChatDefaults.DeployedSetupHint);
      }
      else if (typeof(TResponse) == typeof(GetAssistantIdentity.Response))
      {
        outcome = new GetAssistantIdentity.Response("Akili", GetAssistantIdentity.MockAvatar);
      }
      else if (typeof(TResponse) == typeof(TrackEvent.Response))
      {
        outcome = new TrackEvent.Response();
      }
      else
      {
        throw new InvalidOperationException("No scripted response for " + typeof(TResponse).Name + ".");
      }

      return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>((TResponse)outcome);
    }
  }

  private sealed class UserServer : IWebServerApiService
  {
    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest request,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      _ = request;
      cancellationToken.ThrowIfCancellationRequested();
      object outcome;
      if (typeof(TResponse) == typeof(GetProfile.Response))
      {
        outcome = new GetProfile.Response("Ada", null, "en-US", "US", "system", false, "data:image/svg+xml;base64,fetched");
      }
      else if (typeof(TResponse) == typeof(GetUserXaiApiKeyStatus.Response))
      {
        outcome = new GetUserXaiApiKeyStatus.Response(
          visible: true,
          mode: XaiByokMode.Allow,
          configured: false,
          needsReplacement: false,
          canChange: true,
          storageAvailable: true,
          supersededByHost: false,
          suffix: null);
      }
      else if (typeof(TResponse) == typeof(SetUserXaiApiKey.Response))
      {
        outcome = new SetUserXaiApiKey.Response(
          visible: true,
          mode: XaiByokMode.Allow,
          configured: true,
          needsReplacement: false,
          canChange: true,
          storageAvailable: true,
          supersededByHost: false,
          suffix: "tail");
      }
      else if (typeof(TResponse) == typeof(TrackEvent.Response))
      {
        outcome = new TrackEvent.Response();
      }
      else
      {
        throw new InvalidOperationException("No scripted response for " + typeof(TResponse).Name + ".");
      }

      return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>((TResponse)outcome);
    }
  }
}
