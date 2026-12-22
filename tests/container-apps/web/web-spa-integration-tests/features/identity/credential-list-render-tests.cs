#region Purpose
// Render CredentialList with HtmlRenderer and assert the 248-001 row contract: nickname title,
// provider/attachment/client context line, created stamp, monospace fingerprint, and the inline
// rename editor auto-opening (prefilled) only for the pending credential id; plus the server's
// per-row CanRevoke / CanRename flags gating Rename and the first step of the two-step
// revoke with its visible hint; and
// Entra row (provider title, account-hint context line, the label never repeated, empty line hidden).
#endregion

#region Design
// Static render (HtmlRenderer) over a minimal TimeWarp.State container — the SPA assembly's states
// are registered so BaseComponent's Store/Subscriptions resolve, and ISender / IPublisher / IJSRuntime
// are FakeItEasy fakes because nothing is dispatched during a first render; BaseComponent's auth
// injections resolve via AddAuthorizationCore + a fake AuthenticationStateProvider (never consulted here). This pins the markup
// and the OnParametersSet auto-open rule; the click paths (Save / Cancel / two-step revoke) need an
// interactive renderer (no bUnit in this repo — see review disposition).
// CredentialRowPresenter text rules themselves are pinned in credential-row-presenter-tests.cs.
#endregion

namespace CredentialListRender_;

using static TimeWarp.Architecture.Features.Identity.GetCredentials;

[TestTag("Unit")]
internal class CredentialList_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CredentialList_Should_>();

  public static async Task Render_Nickname_Title_Context_Created_And_Fingerprint()
  {
    CredentialSummary credentialSummary = Summary(nickname: "Work laptop", label: "1Password",
      registeredWith: new RegisteredWith(AuthenticatorAttachment.Platform, "Chrome", "Windows"), fingerprint: "3f9a1c2e");

    string html = await RenderAsync(new Dictionary<string, object?>
    {
      ["Credentials"] = new List<CredentialSummary> { credentialSummary },
      ["FallbackLabel"] = "Passkey",
      ["TitleDataQa"] = "PasskeyLabel"
    });

    CountOf(html, "CredentialRow").ShouldBe(1);
    TextOf(html, "PasskeyLabel").ShouldBe("Work laptop");
    TextOf(html, "CredentialContext").ShouldBe("1Password · Built-in · Chrome on Windows");
    TextOf(html, "CredentialCreated").ShouldBe("Created " + CredentialRowPresenter.CreatedText(credentialSummary));
    TextOf(html, "CredentialLastUsed").ShouldBe("Never used");
    TextOf(html, "CredentialFingerprint").ShouldBe("3f9a1c2e");
    CountOf(html, "RenameCredential").ShouldBe(1);
    CountOf(html, "RevokePasskey").ShouldBe(1);
    CountOf(html, "CredentialRenameEditor").ShouldBe(0);
    CountOf(html, "RevokeConfirm").ShouldBe(0);
  }

  public static async Task Auto_Open_Rename_Editor_Prefilled_For_Pending_Credential_Only()
  {
    CredentialSummary pendingCredentialSummary = Summary(nickname: null, label: "Proton Pass");
    CredentialSummary otherCredentialSummary = Summary(nickname: "Phone", label: "1Password");

    string html = await RenderAsync(new Dictionary<string, object?>
    {
      ["Credentials"] = new List<CredentialSummary> { pendingCredentialSummary, otherCredentialSummary },
      ["FallbackLabel"] = "Passkey",
      ["TitleDataQa"] = "PasskeyLabel",
      ["PendingRenameCredentialId"] = pendingCredentialSummary.CredentialId,
      ["PendingRenameDefault"] = "Proton Pass"
    });

    CountOf(html, "CredentialRenameEditor").ShouldBe(1);
    CountOf(html, "CredentialNicknameInput").ShouldBe(1);
    html.ShouldContain("value=\"Proton Pass\" data-qa=\"CredentialNicknameInput\"");
    CountOf(html, "CredentialRenameSave").ShouldBe(1);
    CountOf(html, "CredentialRenameCancel").ShouldBe(1);
    CountOf(html, "PasskeyLabel").ShouldBe(1);
    TextOf(html, "PasskeyLabel").ShouldBe("Phone");
  }

  public static async Task Pending_Id_Not_In_List_Does_Not_Open_An_Editor()
  {
    CredentialSummary credentialSummary = Summary(nickname: null, label: "Proton Pass");

    string html = await RenderAsync(new Dictionary<string, object?>
    {
      ["Credentials"] = new List<CredentialSummary> { credentialSummary },
      ["FallbackLabel"] = "Passkey",
      ["TitleDataQa"] = "PasskeyLabel",
      ["PendingRenameCredentialId"] = CredentialId.New(),
      ["PendingRenameDefault"] = "Proton Pass"
    });

    CountOf(html, "CredentialRenameEditor").ShouldBe(0);
    TextOf(html, "PasskeyLabel").ShouldBe("Proton Pass");
  }

  public static async Task CanRevoke_False_Disables_First_Step_And_Shows_Hint()
  {
    CredentialSummary credentialSummary = Summary(nickname: "Only one", label: "1Password", canRevoke: false);

    string html = await RenderAsync(new Dictionary<string, object?>
    {
      ["Credentials"] = new List<CredentialSummary> { credentialSummary },
      ["FallbackLabel"] = "Passkey",
      ["RevokeDisabledHint"] = "Add another passkey or agent key before revoking this one.",
      ["RevokeDisabledHintDataQa"] = "RevokePasskeyHint"
    });

    TagOf(html, "RevokePasskey").ShouldContain("disabled");
    TagOf(html, "RenameCredential").ShouldNotContain("disabled");
    TextOf(html, "RevokePasskeyHint").ShouldBe("Add another passkey or agent key before revoking this one.");
    CountOf(html, "RevokeConfirm").ShouldBe(0);
  }

  public static async Task CanRevoke_True_Enables_Revoke_Without_Hint()
  {
    CredentialSummary credentialSummary = Summary(nickname: "Laptop", label: "1Password");

    string html = await RenderAsync(new Dictionary<string, object?>
    {
      ["Credentials"] = new List<CredentialSummary> { credentialSummary },
      ["FallbackLabel"] = "Passkey",
      ["RevokeDisabledHint"] = "Add another passkey or agent key before revoking this one.",
      ["RevokeDisabledHintDataQa"] = "RevokePasskeyHint"
    });

    TagOf(html, "RevokePasskey").ShouldNotContain("disabled");
    CountOf(html, "RevokePasskeyHint").ShouldBe(0);
  }

  public static async Task CanRename_False_Disables_Rename()
  {
    CredentialSummary credentialSummary = Summary(nickname: "Laptop", label: "1Password", canRename: false);

    string html = await RenderAsync(new Dictionary<string, object?>
    {
      ["Credentials"] = new List<CredentialSummary> { credentialSummary },
      ["FallbackLabel"] = "Passkey"
    });

    TagOf(html, "RenameCredential").ShouldContain("disabled");
  }

  public static async Task Render_Entra_Row_With_Account_Hint_And_No_Repeated_Label()
  {
    CredentialSummary entraCredentialSummary = new
    (
      CredentialId.New(), CredentialType.EntraAccount, "Microsoft 365", nickname: null,
      new DateTimeOffset(2026, 9, 23, 12, 0, 0, TimeSpan.Zero), revokedAt: null, isActive: true,
      RegisteredWith.UnknownRegisteredWith, "5c7d9e01", accountHint: "steve@contoso.com"
    );

    string html = await RenderAsync(new Dictionary<string, object?>
    {
      ["Credentials"] = new List<CredentialSummary> { entraCredentialSummary },
      ["FallbackLabel"] = "Microsoft 365",
      ["TitleDataQa"] = "Microsoft365AccountLabel",
      ["RevokeLabel"] = "Unlink",
      ["RevokeDataQa"] = "Unlink"
    });

    TextOf(html, "Microsoft365AccountLabel").ShouldBe("Microsoft 365");
    TextOf(html, "CredentialContext").ShouldBe("steve@contoso.com");
    OccurrencesOf(html, "Microsoft 365").ShouldBe(1, "the label renders once — the title only");
  }

  public static async Task Hide_Context_Line_When_Nothing_Differs_From_Title()
  {
    CredentialSummary unrenamedCredentialSummary = Summary(nickname: null, label: "Proton Pass");

    string html = await RenderAsync(new Dictionary<string, object?>
    {
      ["Credentials"] = new List<CredentialSummary> { unrenamedCredentialSummary },
      ["FallbackLabel"] = "Passkey",
      ["TitleDataQa"] = "PasskeyLabel"
    });

    TextOf(html, "PasskeyLabel").ShouldBe("Proton Pass");
    CountOf(html, "CredentialContext").ShouldBe(0);
    OccurrencesOf(html, "Proton Pass").ShouldBe(1);
  }

  public static async Task Empty_List_Renders_Empty_Message()
  {
    string html = await RenderAsync(new Dictionary<string, object?>
    {
      ["Credentials"] = new List<CredentialSummary>(),
      ["EmptyMessage"] = "No passkeys on this account yet."
    });

    html.ShouldContain("No passkeys on this account yet.");
    CountOf(html, "CredentialRow").ShouldBe(0);
  }

  private static async Task<string> RenderAsync(Dictionary<string, object?> parameters)
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddLogging();
    serviceCollection.AddFluentUIComponents();
    serviceCollection.AddTimeWarpState(timeWarpStateOptions => timeWarpStateOptions.Assemblies = [typeof(CredentialList).Assembly]);
    serviceCollection.AddTimeWarpStateBlazor();
    serviceCollection.AddAuthorizationCore();
    serviceCollection.AddScoped(_ => A.Fake<AuthenticationStateProvider>());
    serviceCollection.AddScoped(_ => A.Fake<IJSRuntime>());
    serviceCollection.AddScoped(_ => A.Fake<ISender<ClientPipeline>>());
    serviceCollection.AddScoped(_ => A.Fake<IPublisher<ClientPipeline>>());

    await using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    await using HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());

    string html = await htmlRenderer.Dispatcher.InvokeAsync(async () =>
      (await htmlRenderer.RenderComponentAsync<CredentialList>(ParameterView.FromDictionary(parameters))).ToHtmlString());
    return WebUtility.HtmlDecode(html);
  }

  private static int CountOf(string html, string dataQa) =>
    Regex.Count(html, $"data-qa=\"{Regex.Escape(dataQa)}\"");

  private static int OccurrencesOf(string html, string text) =>
    (html.Length - html.Replace(text, string.Empty, StringComparison.Ordinal).Length) / text.Length;

  private static string TagOf(string html, string dataQa)
  {
    Match match = Regex.Match(html, $"<[^<>]*data-qa=\"{Regex.Escape(dataQa)}\"[^<>]*>");
    match.Success.ShouldBeTrue($"no element with data-qa={dataQa}");
    return match.Value;
  }

  private static string TextOf(string html, string dataQa)
  {
    Match match = Regex.Match(html, $"data-qa=\"{Regex.Escape(dataQa)}\"[^>]*>([^<]*)<");
    match.Success.ShouldBeTrue($"no element with data-qa={dataQa}");
    return match.Groups[1].Value.Trim();
  }

  private static CredentialSummary Summary
  (
    string? nickname,
    string? label,
    RegisteredWith? registeredWith = null,
    string fingerprint = "0123abcd",
    bool canRevoke = true,
    bool canRename = true
  ) =>
    new
    (
      CredentialId.New(),
      CredentialType.Passkey,
      label,
      nickname,
      new DateTimeOffset(2026, 9, 23, 12, 0, 0, TimeSpan.Zero),
      revokedAt: null,
      isActive: true,
      registeredWith ?? RegisteredWith.UnknownRegisteredWith,
      fingerprint,
      canRevoke: canRevoke,
      canRename: canRename
    );
}
