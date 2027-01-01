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

[TestTag("Integration")]
internal class ActionCatalog_Should
{
  private static SpaSessionFixture? SpaSessionFixture;
  private static AspireSpaTestApplication? AspireSpaTestApplication;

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
    "Mail.ReadMail",
    "Mail.SendTestMail",
    "Profile.SignOut",
    "Profile.UpdateProfile",
    "Role.CreateRole",
    "Role.OpenNewRole",
    "Role.UpdateRole",
    "Screenshot.CaptureScreenshot",
    "SiteSettings.MarkAuthenticationSetupIntended",
    "SiteSettings.ResolveEntraTenant",
    "SiteSettings.UpdateAiByokMode",
    "SiteSettings.UpdateAssistantEnabled",
    "SiteSettings.UpdateAssistantName",
    "SiteSettings.UpdateAssistantScopeInstructions",
    "SiteSettings.UpdateAssistantScopeMode",
    "SiteSettings.UpdateSiteSettings",
  ];

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ActionCatalog_Should>();

  public static async Task SetupOnce()
  {
    SpaSessionFixture = await SessionFixture.GetAsync<SpaSessionFixture>();
    AspireSpaTestApplication = new AspireSpaTestApplication(SpaSessionFixture.Inner);
  }

  public static Task CleanUpOnce()
  {
    SpaSessionFixture = null;
    AspireSpaTestApplication = null;
    return Task.CompletedTask;
  }

  public static Task Enumerate_Expected_Names()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();

    actionCatalog.Entries.Select(actionCatalogEntry => actionCatalogEntry.Name).OrderBy(name => name, StringComparer.Ordinal)
      .ShouldBe(ExpectedNames);
    return Task.CompletedTask;
  }

  public static Task Carry_PermissionIds_And_Visibility()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();

    ActionCatalogEntry createRoleActionCatalogEntry = actionCatalog.Find("Role.CreateRole").ShouldNotBeNull();
    createRoleActionCatalogEntry.Permissions.ShouldBe([PermissionIds.AdminRolesManage]);
    createRoleActionCatalogEntry.Visibility.ShouldBe(ActionVisibility.Agent);

    ActionCatalogEntry addPasskeyActionCatalogEntry = actionCatalog.Find("Credentials.AddPasskey").ShouldNotBeNull();
    addPasskeyActionCatalogEntry.Visibility.ShouldBe(ActionVisibility.Both);

    ActionCatalogEntry signOutActionCatalogEntry = actionCatalog.Find("Profile.SignOut").ShouldNotBeNull();
    signOutActionCatalogEntry.Permissions.ShouldBeEmpty();
    signOutActionCatalogEntry.Visibility.ShouldBe(ActionVisibility.Human);
    signOutActionCatalogEntry.DisplayName.ShouldBeNull("The generated \"Profile: Sign out\" reads right; no authored label.");

    ActionCatalogEntry linkMicrosoft365ActionCatalogEntry = actionCatalog.Find("Credentials.LinkMicrosoft365").ShouldNotBeNull();
    linkMicrosoft365ActionCatalogEntry.Permissions.ShouldBe([PermissionIds.CredentialManageSelf]);
    linkMicrosoft365ActionCatalogEntry.Visibility.ShouldBe(ActionVisibility.Human);
    linkMicrosoft365ActionCatalogEntry.Description.ShouldNotBeNullOrWhiteSpace();
    linkMicrosoft365ActionCatalogEntry.DisplayName.ShouldBe("Link Microsoft 365");
#if postgres

    foreach (string fileAction in new[] { "Feedback.UploadFeedbackAttachment", "Feedback.RemoveFeedbackAttachment", "Feedback.ReplyAsFiler" })
    {
      ActionCatalogEntry actionCatalogEntry = actionCatalog.Find(fileAction).ShouldNotBeNull();
      actionCatalogEntry.Visibility.ShouldBe(ActionVisibility.Human, fileAction);
      actionCatalogEntry.Permissions.ShouldBe([PermissionIds.FeedbackFileSelf], fileAction);
    }
#endif

    foreach (string mailAction in new[] { "Mail.ReadMail", "Mail.SendTestMail" })
    {
      ActionCatalogEntry actionCatalogEntry = actionCatalog.Find(mailAction).ShouldNotBeNull();
      actionCatalogEntry.Visibility.ShouldBe(ActionVisibility.Human, mailAction);
      actionCatalogEntry.Permissions.ShouldBe([PermissionIds.AdminAccess], mailAction);
    }

    foreach (string itemAction in new[] { "Credentials.RevokeCredential", "Credentials.RenameCredential" })
    {
      ActionCatalogEntry entryActionCatalogEntry = actionCatalog.Find(itemAction).ShouldNotBeNull();
      entryActionCatalogEntry.Visibility.ShouldBe(ActionVisibility.Agent, itemAction);
      entryActionCatalogEntry.Permissions.ShouldBe([PermissionIds.CredentialManageSelf], itemAction);
    }

    return Task.CompletedTask;
  }

  public static async Task Execute_IncrementCounter_Through_Store()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();
    ActionCatalogEntry incrementCounterActionCatalogEntry = actionCatalog.Find("Counter.IncrementCounter").ShouldNotBeNull();

    spaTestScope.Store.GetState<CounterState>().Initialize(count: 10);

    await incrementCounterActionCatalogEntry.Execute(spaTestScope.Store, ["5"], CancellationToken.None);

    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(15);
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
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();

    actionCatalog.Find(name).ShouldBeNull();
    return Task.CompletedTask;
  }
}
