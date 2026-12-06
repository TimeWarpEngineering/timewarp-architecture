#region Purpose
// Render SignInChoices with HtmlRenderer and pin each offered-method list.
#endregion

#region Design
// SignInChoices hosts Fluent buttons, so the renderer needs FluentUI services and a no-op JS
// runtime. The component injects nothing. Buttons follow SignInMethod declaration order.
// Null paints nothing. A completed failure shows the load-failed line and a retry.
// An empty list is the work-account lead plus the unavailable line.
// Passkey is primary. Account creation stays while PasskeyAudience is Anyone (the parameter
// default) and is hidden under ExistingAccounts. Under AdministratorsOnly there is no passkey
// button or account creation, only the small Administrator sign-in link, and Microsoft 365 is
// primary with the work-account lead. Microsoft 365 is outline beside a passkey button and
// primary otherwise.
#endregion

namespace SignInChoicesRender_;

[TestTag("Unit")]
internal class SignInChoices_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SignInChoices_Should_>();

  public static async Task Render_Nothing_While_The_List_Is_Unknown()
  {
    string html = await RenderAsync(methods: null);
    html.ShouldNotContain("data-qa=\"ContinueWithPasskey\"");
    html.ShouldNotContain("data-qa=\"CreatePasskey\"");
    html.ShouldNotContain("data-qa=\"ContinueWithMicrosoft365\"");
    html.ShouldNotContain("data-qa=\"SignInLead\"");
    html.ShouldNotContain("data-qa=\"Microsoft365Unavailable\"");
  }

  public static async Task Render_A_Retry_When_The_Read_Failed()
  {
    string html = await RenderAsync(methods: null, loadFailed: true);
    html.ShouldContain("data-qa=\"SignInOptionsLoadFailed\"");
    html.ShouldContain("Sign-in options could not be loaded.");
    html.ShouldContain("data-qa=\"RetrySignInOptions\"");
    html.ShouldContain("Try again");
    html.ShouldNotContain("data-qa=\"ContinueWithPasskey\"");
    html.ShouldNotContain("data-qa=\"ContinueWithMicrosoft365\"");
    html.ShouldNotContain("data-qa=\"SignInLead\"");
  }

  public static async Task Render_The_Unavailable_Line_For_An_Empty_List()
  {
    string html = await RenderAsync([]);
    html.ShouldContain("data-qa=\"SignInLead\"");
    html.ShouldContain(SignInCopy.WorkAccountLead);
    html.ShouldContain("data-qa=\"Microsoft365Unavailable\"");
    html.ShouldContain(SignInCopy.Microsoft365UnavailableMessage);
    html.ShouldNotContain("data-qa=\"ContinueWithPasskey\"");
    html.ShouldNotContain("data-qa=\"ContinueWithMicrosoft365\"");
  }

  public static async Task Render_Passkey_Only()
  {
    string html = await RenderAsync([SignInMethod.Passkey]);
    html.ShouldContain("data-qa=\"ContinueWithPasskey\"");
    html.ShouldContain("Sign in with a passkey");
    html.ShouldContain("data-qa=\"CreatePasskey\"");
    html.ShouldNotContain("data-qa=\"AdministratorSignIn\"");
    html.ShouldNotContain("data-qa=\"ContinueWithMicrosoft365\"");
    html.ShouldNotContain("data-qa=\"SignInLead\"");
    html.ShouldNotContain("<style");
    ButtonTag(html, "ContinueWithPasskey").ShouldContain("appearance=\"primary\"");
  }

  public static async Task Render_Passkey_Without_New_Accounts()
  {
    string html = await RenderAsync([SignInMethod.Passkey], passkeyAudience: PasskeyAudience.ExistingAccounts);
    html.ShouldContain("data-qa=\"ContinueWithPasskey\"");
    html.ShouldContain("Sign in with a passkey");
    html.ShouldNotContain("data-qa=\"CreatePasskey\"");
    html.ShouldNotContain("Don't have an account?");
    html.ShouldNotContain("data-qa=\"AdministratorSignIn\"");
  }

  public static async Task Render_Only_An_Administrator_Link_Under_AdministratorsOnly()
  {
    string html = await RenderAsync(
      [SignInMethod.Passkey, SignInMethod.Microsoft365],
      passkeyAudience: PasskeyAudience.AdministratorsOnly);
    html.ShouldNotContain("data-qa=\"ContinueWithPasskey\"");
    html.ShouldNotContain("data-qa=\"CreatePasskey\"");
    html.ShouldContain("data-qa=\"AdministratorSignIn\"");
    html.ShouldContain("Administrator sign-in");
    html.ShouldContain("data-qa=\"SignInLead\"");
    ButtonTag(html, "ContinueWithMicrosoft365").ShouldContain("appearance=\"primary\"");
    html.IndexOf("data-qa=\"ContinueWithMicrosoft365\"", StringComparison.Ordinal)
      .ShouldBeLessThan(html.IndexOf("data-qa=\"AdministratorSignIn\"", StringComparison.Ordinal));
  }

  public static async Task Render_No_Administrator_Link_When_Passkey_Is_Not_Offered()
  {
    string html = await RenderAsync([SignInMethod.Microsoft365], passkeyAudience: PasskeyAudience.AdministratorsOnly);
    html.ShouldNotContain("data-qa=\"AdministratorSignIn\"");
    html.ShouldContain("data-qa=\"ContinueWithMicrosoft365\"");
  }

  public static async Task Render_Microsoft365_Only()
  {
    string html = await RenderAsync([SignInMethod.Microsoft365]);
    html.ShouldContain("data-qa=\"SignInLead\"");
    html.ShouldContain(SignInCopy.WorkAccountLead);
    html.ShouldContain("data-qa=\"ContinueWithMicrosoft365\"");
    html.ShouldContain("Continue with Microsoft 365");
    html.ShouldNotContain("data-qa=\"ContinueWithPasskey\"");
    html.ShouldNotContain("data-qa=\"CreatePasskey\"");
    html.ShouldNotContain("data-qa=\"Microsoft365Unavailable\"");
    ButtonTag(html, "ContinueWithMicrosoft365").ShouldContain("appearance=\"primary\"");
  }

  public static async Task Render_Both_Methods_In_Enum_Order()
  {
    string configuredBackwards = await RenderAsync([SignInMethod.Microsoft365, SignInMethod.Passkey]);
    string configuredForwards = await RenderAsync([SignInMethod.Passkey, SignInMethod.Microsoft365]);
    foreach (string html in new[] { configuredBackwards, configuredForwards })
    {
      html.ShouldContain("data-qa=\"ContinueWithPasskey\"");
      html.ShouldContain("data-qa=\"ContinueWithMicrosoft365\"");
      html.ShouldContain("data-qa=\"CreatePasskey\"");
      html.ShouldNotContain("data-qa=\"SignInLead\"");
      ButtonTag(html, "ContinueWithPasskey").ShouldContain("appearance=\"primary\"");
      ButtonTag(html, "ContinueWithMicrosoft365").ShouldContain("appearance=\"outline\"");
      html.IndexOf("data-qa=\"ContinueWithPasskey\"", StringComparison.Ordinal)
        .ShouldBeLessThan(html.IndexOf("data-qa=\"ContinueWithMicrosoft365\"", StringComparison.Ordinal));
    }
  }

  private static async Task<string> RenderAsync(
    IReadOnlyList<SignInMethod>? methods,
    bool loadFailed = false,
    PasskeyAudience passkeyAudience = PasskeyAudience.Anyone)
  {
    Dictionary<string, object?> parameters = new()
    {
      ["Methods"] = methods,
      ["LoadFailed"] = loadFailed,
      ["PasskeyAudience"] = passkeyAudience
    };
    await using ServiceProvider serviceProvider = Services();
    await using HtmlRenderer htmlRenderer = new(serviceProvider, NullLoggerFactory.Instance);
    string html = await htmlRenderer.Dispatcher.InvokeAsync(async () =>
      (await htmlRenderer.RenderComponentAsync<SignInChoices>(ParameterView.FromDictionary(parameters))).ToHtmlString());
    return WebUtility.HtmlDecode(html);
  }

  private static ServiceProvider Services()
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddLogging();
    serviceCollection.AddFluentUIComponents();
    serviceCollection.AddSingleton<IJSRuntime, NoopJsRuntime>();
    return serviceCollection.BuildServiceProvider();
  }

  private static string ButtonTag(string html, string dataQa)
  {
    string marker = "data-qa=\"" + dataQa + "\"";
    int at = html.IndexOf(marker, StringComparison.Ordinal);
    at.ShouldBeGreaterThan(-1, dataQa);
    int start = html.LastIndexOf('<', at, StringComparison.Ordinal);
    int end = html.IndexOf('>', at, StringComparison.Ordinal);
    return html.Substring(start, end - start + 1);
  }

  private sealed class NoopJsRuntime : IJSRuntime
  {
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
      ValueTask.FromResult(default(TValue)!);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
      ValueTask.FromResult(default(TValue)!);
  }
}
