#region Purpose
// The Ask composer's settings menu shows the conversation credential's real status
// (active, expired or absent) and sends Configure permissions to the Agent links page.
#endregion

#region Design
// C-create in-proc SPA ServiceProvider per test, the edit-mode pill tests' container shape.
// AskSettingsMenu renders with HtmlRenderer, which has no fluent-menu web component, so opening
// the menu, the keyboard path and the navigation itself are the Playwright Ask surface test. Here
// the rendered markup is pinned for each credential state, with the credential set through the
// real SetConversation and NewConversation actions, never a hand-built state.
#endregion

namespace AskSettingsMenu_;

[TestTag("Unit")]
internal partial class AskSettingsMenu_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AskSettingsMenu_Should_>();

  public static async Task Show_Absent_Without_A_Credential()
  {
    using MenuSpa menuSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(menuSpa);

    string html = await RenderAsync(spaTestScope);

    string button = TagOf(html, "AskSettings");
    button.ShouldContain("aria-label=\"Akili settings\"");
    button.ShouldContain("data-status=\"Absent\"");
    TagOf(html, "AskAgentAccessStatus").ShouldContain("data-status=\"Absent\"");
    html.ShouldContain("No agent credential");
    html.ShouldNotContain("Agent access active");
    html.ShouldNotContain("data-qa=\"AskAgentAccessExpiry\"");
    html.ShouldNotContain("data-qa=\"AskRenewAgentAccess\"");
    html.ShouldContain("Configure permissions");
  }

  public static async Task Show_Active_With_Its_Expiry()
  {
    using MenuSpa menuSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(menuSpa);
    DateTimeOffset expiresAt = DateTimeOffset.UtcNow.AddMinutes(30);

    await SetConversationAsync(spaTestScope, expiresAt);
    string html = await RenderAsync(spaTestScope);

    TagOf(html, "AskSettings").ShouldContain("data-status=\"Active\"");
    TagOf(html, "AskAgentAccessStatus").ShouldContain("data-status=\"Active\"");
    html.ShouldContain("Agent access active");
    html.ShouldContain("Akili can act on this app as you");
    TagOf(html, "AskAgentAccessExpiry")
      .ShouldContain($"datetime=\"{expiresAt.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture)}\"");
    html.ShouldContain("Expires at ");
    string expiry = System.Net.WebUtility.HtmlDecode(ExpiryText().Match(html).Groups["expiry"].Value);
    expiry.ShouldMatch(LocalIsoInstant);
    DateTimeOffset.Parse(expiry, CultureInfo.InvariantCulture).ShouldBe(expiresAt.AddTicks(-(expiresAt.Ticks % TimeSpan.TicksPerSecond)));
    html.ShouldNotContain("data-qa=\"AskRenewAgentAccess\"");
  }

  public static async Task Show_Expired_With_A_Renew_Item()
  {
    using MenuSpa menuSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(menuSpa);

    await SetConversationAsync(spaTestScope, DateTimeOffset.UtcNow.AddMinutes(-1));
    string html = await RenderAsync(spaTestScope);

    TagOf(html, "AskSettings").ShouldContain("data-status=\"Expired\"");
    html.ShouldContain("Agent access expired");
    html.ShouldNotContain("Agent access active");
    html.ShouldNotContain("data-qa=\"AskAgentAccessExpiry\"");
    TagOf(html, "AskRenewAgentAccess").ShouldNotBeNull();

    await spaTestScope.Send(new AgentSurfaceState.NewConversationActionSet.Action());
    html = await RenderAsync(spaTestScope);
    TagOf(html, "AskSettings").ShouldContain("data-status=\"Absent\"");
  }

  public static async Task Keep_The_Status_Item_Out_Of_Reach()
  {
    using MenuSpa menuSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(menuSpa);

    string html = await RenderAsync(spaTestScope);

    TagOf(html, "AskAgentAccessStatus").ShouldContain("disabled");
    TagOf(html, "AskConfigurePermissions").ShouldNotContain("disabled");
  }

  public static Task Send_Configure_Permissions_To_Agent_Links()
  {
    AskSettingsMenu.ConfigurePermissionsRoute.ShouldBe(AgentLinksPage.GetPageUrl());
    AskSettingsMenu.ConfigurePermissionsRoute.ShouldBe("/AgentLinks");
    return Task.CompletedTask;
  }

  private static Task SetConversationAsync(SpaTestScope spaTestScope, DateTimeOffset expiresAt) =>
    spaTestScope.Send
    (
      new AgentSurfaceState.SetConversationActionSet.Action
      (
        AgentConversationId.New(),
        PrincipalId.New(),
        ["counter:read"],
        expiresAt,
        "Test conversation"
      )
    ).AsTask();

  private static async Task<string> RenderAsync(SpaTestScope spaTestScope)
  {
    IServiceProvider serviceProvider = spaTestScope.ServiceProvider;
    await using HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    return await htmlRenderer.Dispatcher.InvokeAsync(async () => (await htmlRenderer.RenderComponentAsync<AskSettingsMenu>()).ToHtmlString());
  }

  private static string TagOf(string html, string dataQa)
  {
    string? tag = OpeningTag().Matches(html)
      .Select(static match => match.Value)
      .FirstOrDefault(value => value.Contains($"data-qa=\"{dataQa}\"", StringComparison.Ordinal));
    tag.ShouldNotBeNull(dataQa);
    return tag;
  }

  [GeneratedRegex("<[^>]+>")]
  private static partial Regex OpeningTag();

  private const string LocalIsoInstant = @"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}[+-]\d{2}:\d{2}$";

  [GeneratedRegex("data-qa=\"AskAgentAccessExpiry\"[^>]*>Expires at (?<expiry>[^<]+)<")]
  private static partial Regex ExpiryText();

  private sealed class MenuSpa : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; }

    public MenuSpa()
    {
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
      serviceCollection.AddActionCatalog(typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly);
      serviceCollection.AddTimeWarpStatePersistence();
      serviceCollection.AddAuthorizationCore(PolicyRegistration.AddPolicies);
      serviceCollection.AddScoped<AuthenticationStateProvider>(_ => new AnonymousAuthenticationStateProvider());
      serviceCollection.AddScoped<IJSRuntime, NoJsRuntime>();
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

  private sealed class NoJsRuntime : IJSRuntime
  {
#pragma warning disable BL0016
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
      InvokeAsync<TValue>(identifier, CancellationToken.None, args);
#pragma warning restore BL0016

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
      throw new NotSupportedException(identifier);
  }

  private sealed class AnonymousAuthenticationStateProvider : AuthenticationStateProvider
  {
    public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
      Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));
  }
}
