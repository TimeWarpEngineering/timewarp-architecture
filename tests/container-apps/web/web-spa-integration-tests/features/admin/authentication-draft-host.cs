#region Purpose
// Host the interactive Authentication editor with scripted API responses for draft tests.
#endregion

namespace AuthenticationPageDraft_;

internal partial class AuthenticationDraft_Should_
{
  private static async Task<string> RenderAsync
  (
    SpaTestScope spaTestScope,
    Func<AuthenticationPage, Task>? afterOpen = null
  )
  {
    IServiceProvider serviceProvider = spaTestScope.ServiceProvider;
    PageCapture pageCapture = new();
    await using InteractiveHtmlRenderer interactiveHtmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    string html = await interactiveHtmlRenderer.Dispatcher.InvokeAsync(async () =>
    {
      HtmlRootComponent htmlRootComponent = interactiveHtmlRenderer.BeginRenderingComponent(typeof(PageHost), ParameterView.FromDictionary(new Dictionary<string, object?>
      {
        [nameof(PageHost.PageCapture)] = pageCapture,
      }));
      await htmlRootComponent.QuiescenceTask;
      AuthenticationPage authenticationPage = pageCapture.AuthenticationPage ?? throw new InvalidOperationException("AuthenticationPage did not render.");
      if (afterOpen is not null)
      {
        await afterOpen(authenticationPage);
        await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() => { });
      }

      return WebUtility.HtmlDecode(htmlRootComponent.ToHtmlString());
    });
    return html;
  }

  private static void SetAllowBootstrap(AuthenticationPage authenticationPage, bool value)
  {
    UpdateSiteSettings.Command command = (UpdateSiteSettings.Command)Property(authenticationPage, "Command");
    command.EntraAllowBootstrap = value;
  }

  private static void SetText(AuthenticationPage authenticationPage, string propertyName, string value)
  {
    PropertyInfo propertyInfo = PropertyInfoOf(authenticationPage, propertyName);
    propertyInfo.SetValue(authenticationPage, value);
  }

  private static object Property(AuthenticationPage authenticationPage, string name)
  {
    PropertyInfo propertyInfo = PropertyInfoOf(authenticationPage, name);
    return propertyInfo.GetValue(authenticationPage) ?? throw new InvalidOperationException(name);
  }

  private static PropertyInfo PropertyInfoOf(AuthenticationPage authenticationPage, string name) =>
    authenticationPage.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
      ?? throw new InvalidOperationException(name);

  private static void Invoke(AuthenticationPage authenticationPage, string methodName, params object?[] args)
  {
    MethodInfo methodInfo = Method(authenticationPage, methodName, args);
    methodInfo.Invoke(authenticationPage, args);
    StateHasChanged(authenticationPage);
  }

  private static async Task InvokeAsync(AuthenticationPage authenticationPage, string methodName)
  {
    MethodInfo methodInfo = Method(authenticationPage, methodName);
    Task task = (Task?)methodInfo.Invoke(authenticationPage, null) ?? throw new InvalidOperationException(methodName);
    await task;
    StateHasChanged(authenticationPage);
  }

  private static MethodInfo Method(AuthenticationPage authenticationPage, string methodName, object?[]? args = null)
  {
    Type[] types = args is null ? [] : args.Select(static arg => arg?.GetType() ?? typeof(object)).ToArray();
    MethodInfo? methodInfo = types.Length == 0
      ? authenticationPage.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)
      : authenticationPage.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic, types);
    return methodInfo ?? throw new InvalidOperationException(methodName);
  }

  private static void StateHasChanged(AuthenticationPage authenticationPage)
  {
    MethodInfo renderMethodInfo = typeof(ComponentBase).GetMethod
    (
      "StateHasChanged",
      BindingFlags.Instance | BindingFlags.NonPublic
    ) ?? throw new InvalidOperationException("StateHasChanged");
    renderMethodInfo.Invoke(authenticationPage, null);
  }

  private sealed class PageCapture
  {
    public AuthenticationPage? AuthenticationPage { get; set; }
  }

  private sealed class PageHost : ComponentBase
  {
    [Parameter] public PageCapture? PageCapture { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<CascadingAuthenticationState>(0);
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(childRenderTreeBuilder =>
      {
        childRenderTreeBuilder.OpenComponent<AuthenticationPage>(0);
        childRenderTreeBuilder.AddComponentReferenceCapture(1, instance =>
        {
          if (PageCapture is not null)
          {
            PageCapture.AuthenticationPage = (AuthenticationPage)instance;
          }
        });
        childRenderTreeBuilder.CloseComponent();
        childRenderTreeBuilder.OpenComponent<NavMenu>(2);
        childRenderTreeBuilder.CloseComponent();
      }));
      builder.CloseComponent();
    }
  }

  private sealed class DraftSpa(IWebServerApiService webServerApiService) : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; } = Build(webServerApiService);

    public void Dispose()
    {
      if (ServiceProvider is IDisposable disposable)
      {
        disposable.Dispose();
      }
    }

    private static ServiceProvider Build(IWebServerApiService webServerApiService)
    {
      ClaimsIdentity claimsIdentity = new([new Claim(ClaimTypes.Name, "admin"), new Claim(PermissionIds.ClaimType, PermissionIds.SettingsWrite)], authenticationType: "test");
      ServiceCollection serviceCollection = StaticRenderHost.CreateServices(userClaimsPrincipal: new ClaimsPrincipal(claimsIdentity));
      serviceCollection.AddScoped<IWebServerApiService>(_ => webServerApiService);
      return serviceCollection.BuildServiceProvider();
    }
  }

  private sealed class ScriptedWebServer : IWebServerApiService
  {
    public GetSiteSettings.Response? SettingsResponse { get; set; }

    public UpdateAssistantName.Response? RenamedResponse { get; set; }

    public UpdateSiteSettings.Response? SavedResponse { get; set; }

    public IReadOnlyList<object> Lookups { get; set; } = [];

    public int LookupCalls { get; private set; }

    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      _ = apiRequest;
      _ = cancellationToken;
      object? outcome = null;
      if (typeof(TResponse) == typeof(GetSiteSettings.Response))
      {
        outcome = SettingsResponse;
      }
      else if (typeof(TResponse) == typeof(UpdateAssistantName.Response))
      {
        outcome = RenamedResponse;
      }
      else if (typeof(TResponse) == typeof(UpdateSiteSettings.Response))
      {
        outcome = SavedResponse;
      }
      else if (typeof(TResponse) == typeof(GetSignInMethods.Response))
      {
        outcome = new GetSignInMethods.Response([SignInMethod.Passkey], directorySyncAvailable: SavedResponse?.EntraSignInEnabled == true);
      }
      else if (typeof(TResponse) == typeof(ResolveEntraTenant.Response))
      {
        outcome = Lookups[LookupCalls];
        LookupCalls++;
      }

      OneOf<TResponse, FileResponse, SharedProblemDetails> result = outcome switch
      {
        TResponse response => response,
        SharedProblemDetails sharedProblemDetails => sharedProblemDetails,
        _ => new SharedProblemDetails { Status = 500, Title = $"No scripted outcome for {typeof(TResponse).Name}." },
      };
      return Task.FromResult(result);
    }
  }
}
