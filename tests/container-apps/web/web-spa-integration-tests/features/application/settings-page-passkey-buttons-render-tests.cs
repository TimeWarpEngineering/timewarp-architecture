#region Purpose
// Render Settings and Passkeys to check the pending nickname and pin that the passkey buttons follow the offered list and CanAddPasskey.
#endregion

#region Design
// HtmlRenderer over StaticRenderHost, the same host as TimeWarpPage_Should_. A scripted
// IWebServerApiService answers the offered-methods read and the credential list, so the
// page can finish OnInitializedAsync without a server. The principal is signed in because the
// credentials fetch runs only for a signed-in user, and CanAddPasskey comes from that fetch.
// Static render is not interactive, so
// the site-settings fetch stays off. CascadingAuthenticationState supplies the cascade Routes
// hosts. The credential list stays; only Create and Add existing follow PasskeyOffered and
// GetCredentials CanAddPasskey (false for a non-administrator under AdministratorsOnly).
#endregion

namespace SettingsPagePasskeyButtonsRender_;

[TestTag("Unit")]
internal class SettingsPagePasskeyButtons_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SettingsPagePasskeyButtons_Should_>();

  public static async Task Show_Create_And_Add_When_Passkey_Is_Offered()
  {
    string html = await RenderAsync([SignInMethod.Passkey]);
    html.ShouldContain("Passkeys");
    html.ShouldContain("data-qa=\"CreatePasskey\"");
    html.ShouldContain("data-qa=\"AddExistingPasskey\"");
  }

  public static async Task Hide_Create_And_Add_When_The_Server_Refuses_Adding_A_Passkey()
  {
    string html = await RenderAsync([SignInMethod.Passkey, SignInMethod.Microsoft365], canAddPasskey: false);
    html.ShouldContain("Passkeys");
    html.ShouldContain("No passkeys on this account yet.");
    html.ShouldNotContain("data-qa=\"CreatePasskey\"");
    html.ShouldNotContain("data-qa=\"AddExistingPasskey\"");
  }

  public static async Task Hide_Create_And_Add_When_Only_Microsoft365_Is_Offered()
  {
    string html = await RenderAsync([SignInMethod.Microsoft365]);
    html.ShouldContain("Passkeys");
    html.ShouldNotContain("data-qa=\"CreatePasskey\"");
    html.ShouldNotContain("data-qa=\"AddExistingPasskey\"");
  }

  public static async Task Prefill_The_New_Passkey_Nickname_With_The_Provider_On_Both_Pages()
  {
    GetCredentials.CredentialSummary credentialSummary = new(
      CredentialId.New(), CredentialType.Passkey, "Test Provider", null, DateTimeOffset.UtcNow,
      revokedAt: null, isActive: true, RegisteredWith.UnknownRegisteredWith, "0123abcd", canRename: true);

    foreach (Type pageType in new[] { typeof(SettingsPage), typeof(PasskeysPage) })
    {
      string html = await RenderAsync([SignInMethod.Passkey], pendingCredentialSummary: credentialSummary, pageType: pageType);
      html.ShouldContain("value=\"Test Provider\" data-qa=\"CredentialNicknameInput\"");
    }
  }

  private static async Task<string> RenderAsync
  (
    IReadOnlyList<SignInMethod> methods,
    bool canAddPasskey = true,
    GetCredentials.CredentialSummary? pendingCredentialSummary = null,
    Type? pageType = null
  )
  {
    ClaimsPrincipal userClaimsPrincipal = new(new ClaimsIdentity([new Claim(ClaimTypes.Name, "Ada")], "test"));
    ServiceCollection serviceCollection = StaticRenderHost.CreateServices(userClaimsPrincipal: userClaimsPrincipal);
    serviceCollection.AddSingleton<IWebServerApiService>(new ScriptedApi(methods, canAddPasskey, pendingCredentialSummary));
    await using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    await using HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    string html = await htmlRenderer.Dispatcher.InvokeAsync(async () =>
    {
      if (pendingCredentialSummary is not null)
      {
        await serviceProvider.GetRequiredService<IStore>().GetState<CredentialsState>()
          .SetPendingNickname(pendingCredentialSummary.CredentialId, "Test Provider");
      }

      ParameterView parameterView = ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(PageHost.PageType)] = pageType ?? typeof(SettingsPage) });
      return (await htmlRenderer.RenderComponentAsync<PageHost>(parameterView)).ToHtmlString();
    });
    return WebUtility.HtmlDecode(html);
  }

  private sealed class PageHost : ComponentBase
  {
    [Parameter] public Type PageType { get; set; } = typeof(SettingsPage);

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<CascadingAuthenticationState>(0);
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(childRenderTreeBuilder =>
      {
        childRenderTreeBuilder.OpenComponent(0, PageType);
        childRenderTreeBuilder.CloseComponent();
      }));
      builder.CloseComponent();
    }
  }

  private sealed class ScriptedApi(IReadOnlyList<SignInMethod> methods, bool canAddPasskey, GetCredentials.CredentialSummary? pendingCredentialSummary) : IWebServerApiService
  {
    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      _ = cancellationToken;
      object answer = apiRequest switch
      {
        GetCurrentSession.Query => new GetCurrentSession.Response(true, PrincipalId.New()),
        GetSignInMethods.Query => new GetSignInMethods.Response(methods),
        GetCredentials.Query => new GetCredentials.Response(pendingCredentialSummary is null ? [] : [pendingCredentialSummary], canAddPasskey: canAddPasskey),
        _ => throw new InvalidOperationException("No scripted response for " + apiRequest.GetType().Name + ".")
      };

      return Task.FromResult((OneOf<TResponse, FileResponse, SharedProblemDetails>)(TResponse)answer);
    }
  }
}
