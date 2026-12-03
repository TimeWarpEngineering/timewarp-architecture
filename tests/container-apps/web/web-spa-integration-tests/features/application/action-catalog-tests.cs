#region Purpose
// IActionCatalog (TimeWarp.State [CatalogAction]) as composed by the SPA's ConfigureServices:
// the tagged roster, an entry executing through the store, and excluded actions staying out.
#endregion

#region Design
// ExpectedNames is the full roster on purpose — adding or dropping a
// [CatalogAction] must be a deliberate edit here, not a silent palette/agent surface change.
// Execution goes through ActionCatalogEntry.Execute (the path the Ctrl-K palette and agent tools
// use), then re-reads CounterState via Store.GetState: dispatch replaces the state instance.
// CleanUpOnce: Session-owned: the Jaribu session hook disposes SpaSessionFixture; do not dispose here.
// Execute_IncrementCounter_Through_Store: "5" is the string an agent tool supplies; the catalog converts it to int.
#endregion

namespace ActionCatalog_;

using TimeWarp.Architecture.Features;

[TestTag("Integration")]
internal class ActionCatalog_Should
{
  private static SpaSessionFixture? Session;
  private static AspireSpaTestApplication? Spa;

  private static readonly string[] ExpectedNames =
  [
    "Counter.IncrementCounter",
    "Credentials.AddExistingPasskey",
    "Credentials.AddPasskey",
    "Credentials.FetchCredentials",
    "Credentials.LinkMicrosoft365",
    "Credentials.RenameCredential",
    "Credentials.RevokeCredential",
#if postgres
    "Feedback.ListMyFeedback",
    "Feedback.OpenFeedback",
    "Feedback.RemoveFeedbackAttachment",
    "Feedback.ReplyAsFiler",
    "Feedback.SubmitFeedback",
    "Feedback.UploadFeedbackAttachment",
#endif
    "FormSuggestion.SetFormSuggestion",
    "Profile.SignOut",
    "Profile.UpdateProfile",
    "Role.CreateRole",
    "Role.OpenNewRole",
    "Role.UpdateRole",
    "Screenshot.CaptureScreenshot",
    "SiteSettings.MarkAuthenticationSetupIntended",
    "SiteSettings.ResolveEntraTenant",
    "SiteSettings.UpdateAssistantName",
    "SiteSettings.UpdateSiteSettings",
    "SiteSettings.UpdateXaiByokMode",
  ];

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ActionCatalog_Should>();

  public static async Task SetupOnce()
  {
    Session = await SessionFixture.GetAsync<SpaSessionFixture>();
    Spa = new AspireSpaTestApplication(Session.Inner);
  }

  public static Task CleanUpOnce()
  {
    Session = null;
    Spa = null;
    return Task.CompletedTask;
  }

  public static Task Enumerate_Expected_Names()
  {
    using SpaTestScope scope = SpaTestScope.Create(Spa!);
    IActionCatalog actionCatalog = scope.ServiceProvider.GetRequiredService<IActionCatalog>();

    actionCatalog.Entries.Select(entry => entry.Name).OrderBy(name => name, StringComparer.Ordinal)
      .ShouldBe(ExpectedNames);
    return Task.CompletedTask;
  }

  public static Task Carry_PermissionIds_And_Visibility()
  {
    using SpaTestScope scope = SpaTestScope.Create(Spa!);
    IActionCatalog actionCatalog = scope.ServiceProvider.GetRequiredService<IActionCatalog>();

    ActionCatalogEntry createRole = actionCatalog.Find("Role.CreateRole").ShouldNotBeNull();
    createRole.Permissions.ShouldBe([PermissionIds.AdminRolesManage]);
    createRole.Visibility.ShouldBe(ActionVisibility.Agent);

    ActionCatalogEntry addPasskey = actionCatalog.Find("Credentials.AddPasskey").ShouldNotBeNull();
    addPasskey.Visibility.ShouldBe(ActionVisibility.Both);

    ActionCatalogEntry signOut = actionCatalog.Find("Profile.SignOut").ShouldNotBeNull();
    signOut.Permissions.ShouldBeEmpty();
    signOut.Visibility.ShouldBe(ActionVisibility.Human);
    signOut.DisplayName.ShouldBeNull("The generated \"Profile: Sign out\" reads right; no authored label.");

    ActionCatalogEntry linkMicrosoft365 = actionCatalog.Find("Credentials.LinkMicrosoft365").ShouldNotBeNull();
    linkMicrosoft365.Permissions.ShouldBe([PermissionIds.CredentialManageSelf]);
    linkMicrosoft365.Visibility.ShouldBe(ActionVisibility.Human);
    linkMicrosoft365.Description.ShouldNotBeNullOrWhiteSpace();
    linkMicrosoft365.DisplayName.ShouldBe("Link Microsoft 365");
#if postgres

    foreach (string fileAction in new[] { "Feedback.UploadFeedbackAttachment", "Feedback.RemoveFeedbackAttachment", "Feedback.ReplyAsFiler" })
    {
      ActionCatalogEntry entry = actionCatalog.Find(fileAction).ShouldNotBeNull();
      entry.Visibility.ShouldBe(ActionVisibility.Human, fileAction);
      entry.Permissions.ShouldBe([PermissionIds.FeedbackFileSelf], fileAction);
    }
#endif

    foreach (string itemAction in new[] { "Credentials.RevokeCredential", "Credentials.RenameCredential" })
    {
      ActionCatalogEntry entry = actionCatalog.Find(itemAction).ShouldNotBeNull();
      entry.Visibility.ShouldBe(ActionVisibility.Agent, itemAction);
      entry.Permissions.ShouldBe([PermissionIds.CredentialManageSelf], itemAction);
    }

    return Task.CompletedTask;
  }

  public static async Task Execute_IncrementCounter_Through_Store()
  {
    using SpaTestScope scope = SpaTestScope.Create(Spa!);
    IActionCatalog actionCatalog = scope.ServiceProvider.GetRequiredService<IActionCatalog>();
    ActionCatalogEntry incrementCounter = actionCatalog.Find("Counter.IncrementCounter").ShouldNotBeNull();

    scope.Store.GetState<CounterState>().Initialize(count: 10);

    await incrementCounter.Execute(scope.Store, ["5"], CancellationToken.None);

    scope.Store.GetState<CounterState>().Count.ShouldBe(15);
  }

  [Input("Superhero.FetchSuperhero")]
  [Input("Profile.ClearProfileData")]
  [Input("Application.FiveSecondTask")]
  [Input("Application.TwoSecondTask")]
  [Input("Counter.ThrowException")]
  [Input("Chat.ServerToClientMessage")]
  [Input("Theme.Update")]
  public static Task Exclude_Untagged_Action(string name)
  {
    using SpaTestScope scope = SpaTestScope.Create(Spa!);
    IActionCatalog actionCatalog = scope.ServiceProvider.GetRequiredService<IActionCatalog>();

    actionCatalog.Find(name).ShouldBeNull();
    return Task.CompletedTask;
  }
}
