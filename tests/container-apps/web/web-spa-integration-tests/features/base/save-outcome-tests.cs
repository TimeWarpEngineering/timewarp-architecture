#region Purpose
// Exercise the actual page submit handlers and list renders across refused and thrown requests.
#endregion

#region Design
// Capture components as Blazor constructs them. The dispatcher calls the same private callbacks
// as the buttons. Reuse the store across renders to distinguish a stale list from a missing one.
#endregion

namespace SaveOutcome_;

[TestTag("Unit")]
internal class FailedRequests_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FailedRequests_Should_>();

  private const BindingFlags MemberBindingFlags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

  private static T Read<T>(object page, string name) =>
    (T)(page.GetType().GetProperty(name, MemberBindingFlags)?.GetValue(page) ?? page.GetType().GetField(name, MemberBindingFlags)!.GetValue(page))!;

  private static void Set(object page, string name, object value)
  {
    if (page.GetType().GetProperty(name, MemberBindingFlags) is PropertyInfo propertyInfo)
      propertyInfo.SetValue(page, value);
    else
      page.GetType().GetField(name, MemberBindingFlags)!.SetValue(page, value);
  }

  private static Task Invoke(object page, string name, params object[] args) =>
    page.GetType().GetMethod(name, MemberBindingFlags)!.Invoke(page, args) as Task ?? Task.CompletedTask;

  public static Task Keep_Authentication_Policy() => Exercise<AuthenticationPage>(async (authenticationPage, _) =>
  {
    UpdateSiteSettings.Command command = Read<UpdateSiteSettings.Command>(authenticationPage, "Command");
    bool edited = !command.EntraSignInEnabled;
    command.EntraSignInEnabled = edited;
    await Invoke(authenticationPage, "HandleValidSubmit");
    Read<UpdateSiteSettings.Command>(authenticationPage, "Command").EntraSignInEnabled.ShouldBe(edited);
  });

  public static Task Keep_Manual_Nickname() => Exercise<PasskeysPage>(async (_, scenario) =>
  {
    CredentialList credentialList = scenario.CredentialList;
    CredentialId credentialId = CredentialId.From(Guid.NewGuid());
    Set(credentialList, "EditingId", credentialId);
    Set(credentialList, "Draft", "Work laptop");
    await Invoke(credentialList, "SaveRenameAsync");
    Read<CredentialId?>(credentialList, "EditingId").ShouldBe(credentialId);
    Read<string>(credentialList, "Draft").ShouldBe("Work laptop");
  });

  public static Task Keep_Role_Permissions() => SaveRoleTwice("PermissionDraft", "OnSave");
  public static Task Keep_Role_Scopes() => SaveRoleTwice("ScopeDraft", "OnSaveAgentScopes");

  private static Task SaveRoleTwice(string draft, string method) => Exercise<RoleDetailPage>(async (roleDetailPage, scenario) =>
  {
    GetRole.Response roleResponse = GetRole.GetMockResponseFactory()(new GetRole.Query());
    Set(roleDetailPage, "RoleId", roleResponse.RoleId.Value);
    Set(scenario.SpaTestScope.Store.GetState<RoleState>(), "RoleSnapshotResponse", roleResponse);
    string mode = scenario.Mode;
    scenario.Mode = "";
    await Invoke(roleDetailPage, method);
    scenario.Mode = mode;
    Set(roleDetailPage, draft, new HashSet<string> { "edited" });
    await Invoke(roleDetailPage, method);
    Read<IReadOnlySet<string>>(roleDetailPage, draft).ShouldContain("edited");
  });

  public static Task Keep_Principal_Roles() => SavePrincipalTwice("RoleDraft", "OnSave", RoleId.From(Guid.NewGuid()));
  public static Task Keep_Principal_Scopes() => SavePrincipalTwice("ScopeDraft", "OnSaveAgentScopes", "edited");

  private static Task SavePrincipalTwice<T>(string draft, string method, T edit) => Exercise<PrincipalDetailPage>(async (principalDetailPage, scenario) =>
  {
    PrincipalId principalId = PrincipalId.New();
    Set(principalDetailPage, "RequestedPrincipalId", principalId);
    string mode = scenario.Mode;
    scenario.Mode = "";
    await Invoke(principalDetailPage, method, principalId);
    scenario.SpaTestScope.Store.GetState<PrincipalState>().CurrentPrincipalDetailDto.ShouldNotBeNull();
    scenario.Mode = mode;
    Set(principalDetailPage, draft, new HashSet<T> { edit });
    await Invoke(principalDetailPage, method, principalId);
    Read<HashSet<T>>(principalDetailPage, draft).ShouldContain(edit);
  });
#if postgres

  public static Task Retry_Feedback_Restore() => CheckFeedbackRestore(false);

  public static Task Keep_Edits_During_Deferred_Restore() => CheckFeedbackRestore(true);

  private static async Task CheckFeedbackRestore(bool edit)
  {
    using Scenario scenario = new();
    await scenario.Render<FeedbackListPage>(async feedbackListPage =>
    {
      Set(feedbackListPage, "PasteAttached", true);
      SubmitFeedback.Command command = Read<SubmitFeedback.Command>(feedbackListPage, "Draft");
      string key = FormSuggestionState.KeyFor(typeof(FeedbackState.SubmitFeedbackActionSet.Action));
      string saved = FormDraftJson.Of(new SubmitFeedback.Command { FeedbackKind = FeedbackKind.Complaint, Title = "Saved title" });
      await scenario.StoreDraft(key, FormDraftJson.Of(command), saved);
      scenario.Mode = "Throw";
      await InteractiveHtmlRenderer.InvokeAfterRenderAsync(feedbackListPage, firstRender: true);
      scenario.SpaTestScope.Store.GetState<FormDraftState>().Drafts[key].DraftJson.ShouldBe(saved);
      if (edit)
      {
        command.Title = "New title";
      }

      scenario.Mode = "";
      await InteractiveHtmlRenderer.InvokeAfterRenderAsync(feedbackListPage);
      command.Title.ShouldBe(edit ? "New title" : "Saved title");
    });
  }
#endif

  public static async Task Retry_Profile_Restore()
  {
    using Scenario scenario = new();
    await scenario.Render<ProfilePage>(async profilePage =>
    {
      UpdateProfile.Command command = Read<UpdateProfile.Command>(profilePage, "Command");
      FormPrefillScope<ProfileState.UpdateProfileActionSet.Action> formPrefillScope = scenario.ProfileFormPrefillScope;
      string key = FormSuggestionState.KeyFor(typeof(ProfileState.UpdateProfileActionSet.Action));
      string saved = FormDraftJson.Of(new UpdateProfile.Command { DisplayName = "Saved name" });
      await scenario.StoreDraft(key, FormDraftJson.Of(command), saved);
      scenario.Mode = "Throw";
      await InteractiveHtmlRenderer.InvokeAfterRenderAsync(formPrefillScope, firstRender: true);
      scenario.SpaTestScope.Store.GetState<FormDraftState>().Drafts[key].DraftJson.ShouldBe(saved);
      scenario.Mode = "";
      await InteractiveHtmlRenderer.InvokeAfterRenderAsync(formPrefillScope);
      command.DisplayName.ShouldBe("Saved name");
    });
  }

  public static async Task Preserve_Adopted_Session_When_Listener_Cannot_Read_Identity()
  {
    using Scenario scenario = new();
    await scenario.Render<AuthenticationStateListener>(async _ =>
    {
      await scenario.StoreDraft();
      scenario.Mode = "Refuse";
      IdentitySessionAuthenticationStateProvider identitySessionAuthenticationStateProvider = (IdentitySessionAuthenticationStateProvider)scenario.SpaTestScope.ServiceProvider.GetRequiredService<AuthenticationStateProvider>();
      scenario.Requests.Clear();
      identitySessionAuthenticationStateProvider.NotifySessionChanged();
      scenario.Requests.ShouldContain(typeof(GetSignInMethods.Query));
      scenario.Requests.ShouldContain(typeof(GetAgentChatConfiguration.Query));
      scenario.SpaTestScope.Store.GetState<AskReferenceState>().SessionPrincipalId.ShouldBe(scenario.OwnerPrincipalId.ToString());
      scenario.SpaTestScope.Store.GetState<FormDraftState>().Drafts.ShouldContainKey("feedback");
    });
  }

  public static Task Keep_Profile() => Exercise<ProfilePage>(async (profilePage, _) =>
  {
    Read<UpdateProfile.Command>(profilePage, "Command").DisplayName = "New name";
    await Invoke(profilePage, "HandleValidSubmit");
    Read<UpdateProfile.Command>(profilePage, "Command").DisplayName.ShouldBe("New name");
  });

  public static Task Keep_Role() => Exercise<RoleEditForm>(async (roleEditForm, scenario) =>
  {
    GetRole.Response roleResponse = GetRole.GetMockResponseFactory()(new GetRole.Query());
    Set(scenario.SpaTestScope.Store.GetState<RoleState>(), "RoleSnapshotResponse", roleResponse);
    await Invoke(roleEditForm, "Bind", roleResponse);
    Read<UpdateRole.Command>(roleEditForm, "Command").Name = "New name";
    await Invoke(roleEditForm, "HandleValidSubmit");
    Read<UpdateRole.Command>(roleEditForm, "Command").Name.ShouldBe("New name");
  });

  public static Task Keep_Nickname() => Exercise<AddPasskeyPrompt>(async (addPasskeyPrompt, scenario) =>
  {
    CredentialsState credentialsState = scenario.SpaTestScope.Store.GetState<CredentialsState>();
    Set(credentialsState, "PendingNicknameCredentialId", CredentialId.From(Guid.NewGuid()));
    Set(credentialsState, "PendingNicknameOwnedByPrompt", true);
    Set(addPasskeyPrompt, "ShowNicknameForm", true);
    Set(addPasskeyPrompt, "NicknameDraft", "Laptop");
    await Invoke(addPasskeyPrompt, "SaveNicknameAsync");
    Read<bool>(addPasskeyPrompt, "ShouldShowNicknameForm").ShouldBeTrue();
    Read<string>(addPasskeyPrompt, "NicknameDraft").ShouldBe("Laptop");
  });

  public static Task Keep_Grant() => Exercise<AgentLinksPage>(async (agentLinksPage, scenario) =>
  {
    await Invoke(agentLinksPage, "BeginEditGrant", scenario.LinkSummary);
    Set(agentLinksPage, "DraftExpiry", "7");
    await Invoke(agentLinksPage, "SaveGrantAsync", scenario.LinkSummary);
    Read<AgentHumanLinkId?>(agentLinksPage, "EditingGrantId").ShouldBe(scenario.LinkSummary.AgentHumanLinkId);
    Read<string>(agentLinksPage, "DraftExpiry").ShouldBe("7");
  });

  public static Task Keep_Key() => Exercise<AiPage>((aiPage, _) => CheckTarget(aiPage, "Command", "SaveAsync"));
  public static Task Keep_Personal_Key() => Exercise<ProfilePage>((profilePage, _) => CheckTarget(profilePage, "KeyCommand", "SaveKeyAsync"));
  public static Task Keep_Site_Clear() => Exercise<AiPage>((aiPage, _) => CheckTarget(aiPage, "Command", "ClearAsync"), clear: true);
  public static Task Keep_Personal_Clear() => Exercise<ProfilePage>((profilePage, _) => CheckTarget(profilePage, "KeyCommand", "ClearKeyAsync"), clear: true);

  private static async Task CheckTarget(object page, string name, string method)
  {
    object command = Read<object>(page, name);
    Set(command, "Endpoint", "https://example.org/v1");
    Set(command, "Model", "draft");
    Set(command, "ApiKey", "test-key");
    await Invoke(page, method);
    Read<string>(command, "Endpoint").ShouldBe("https://example.org/v1");
    Read<string>(command, "Model").ShouldBe("draft");
    Read<string>(command, "ApiKey").ShouldBe("test-key");
  }
#if postgres

  public static Task Keep_Second_Reply() => Exercise<FeedbackItemPage>(async (feedbackItemPage, scenario) =>
  {
    FeedbackItemId feedbackItemId = FeedbackItemId.From(feedbackItemPage.FeedbackItemId);
    scenario.AcceptReply = true;
    Set(feedbackItemPage, "ReplyDraft", "first");
    await Invoke(feedbackItemPage, "SendReplyAsync", feedbackItemId);
    Read<string>(feedbackItemPage, "ReplyDraft").ShouldBeEmpty();
    scenario.AcceptReply = false;
    Set(feedbackItemPage, "ReplyDraft", "second");
    await Invoke(feedbackItemPage, "SendReplyAsync", feedbackItemId);
    Read<string>(feedbackItemPage, "ReplyDraft").ShouldBe("second");
  });

  public static Task Keep_Admin_Reply() => Exercise<FeedbackAdminItemPage>(async (feedbackAdminItemPage, _) =>
  {
    var feedbackAdminView = FeedbackAdminView.Sample(FeedbackItemId.From(feedbackAdminItemPage.FeedbackItemId));
    Set(feedbackAdminItemPage, "ReplyDraft", "admin draft");
    await Invoke(feedbackAdminItemPage, "SendReplyAsync", feedbackAdminView);
    Read<string>(feedbackAdminItemPage, "ReplyDraft").ShouldBe("admin draft");
  });

  public static async Task Distinguish_Unavailable_Session_From_Signed_Out()
  {
    using Scenario scenario = new();
    FeedbackState feedbackState = scenario.SpaTestScope.Store.GetState<FeedbackState>();
    scenario.Mode = "SignedOut";
    (await ApiDispatch<FeedbackState.ListMyFeedbackActionSet.Action>.Run(() => feedbackState.ListMyFeedback())).ShouldBe(ApiOutcome.Skipped);
    scenario.Errors.ShouldBe(0);
    scenario.Mode = "Throw";
    (await ApiDispatch<FeedbackState.ListMyFeedbackActionSet.Action>.Run(() => feedbackState.ListMyFeedback())).ShouldBe(ApiOutcome.Failed);
    scenario.Errors.ShouldBe(1);
  }
#endif

  private static async Task Exercise<T>(Func<T, Scenario, Task> submit, bool clear = false) where T : ComponentBase
  {
    foreach (string mode in clear ? new[] { "No", "Refuse", "Throw" } : new[] { "Refuse", "Throw" })
    {
      using Scenario scenario = new();
      await scenario.Render<T>(async t =>
      {
        scenario.Mode = mode;
        int before = scenario.Errors;
        await submit(t, scenario);
        if (mode == "No")
        {
          scenario.Writes.ShouldBe(0);
        }
        else
        {
          scenario.Writes.ShouldBeGreaterThan(0);
          scenario.Errors.ShouldBeGreaterThan(before);
        }
      });
    }
  }

  public static async Task Renew_Expired_Grant()
  {
    using Scenario scenario = new();
    string html = await scenario.Render<AgentLinksPage>(agentLinksPage => Invoke(agentLinksPage, "BeginEditGrant", scenario.LinkSummary));
    html.ShouldContain("Expired");
    html.ShouldNotContain("Can act for you");
    html.ShouldNotContain("value=\"keep\"");
    html.ShouldContain("AgentLinkGrantPermission-" + PermissionIds.ProfileWrite);
    await scenario.Render<AgentLinksPage>(async agentLinksPage =>
    {
      await Invoke(agentLinksPage, "BeginEditGrant", scenario.LinkSummary);
      await Invoke(agentLinksPage, "SaveGrantAsync", scenario.LinkSummary);
      Read<AgentHumanLinkId?>(agentLinksPage, "EditingGrantId").ShouldBeNull();
    });
    ListAgentHumanLinks.LinkSummary savedLinkSummary = scenario.SpaTestScope.Store.GetState<AgentLinksState>().Items.Single();
    savedLinkSummary.GrantExpiresAt.ShouldNotBeNull().ShouldBeGreaterThan(DateTimeOffset.UtcNow);
    savedLinkSummary.GrantedPermissionIds.ShouldContain(PermissionIds.ProfileWrite);
  }

  public static Task Show_Agent_Load_Error() => CheckList<AgentLinksPage>("No agent links yet", "Approved");
#if postgres
  public static Task Show_Feedback_Load_Error() => CheckList<FeedbackListPage>("No feedback filed yet", "Mock complaint");
#endif
  public static Task Show_Roles_Load_Error() => CheckList<RolesListPage>("RolesTable", "Operator");

  private static async Task CheckList<T>(string empty, string row) where T : ComponentBase
  {
    using Scenario scenario = new();
    scenario.AllowSession = true;
    scenario.Mode = "Refuse";
    string first = await scenario.Render<T>();
    first.ShouldNotContain(empty);
    first.ShouldContain("Could not load");
    scenario.Mode = "";
    (await scenario.Render<T>()).ShouldContain(row);
    scenario.Mode = "Throw";
    string later = await scenario.Render<T>();
    later.ShouldContain(row);
    later.ShouldContain("Could not load");
  }

  private sealed class Scenario : ISpaTestApplication, IWebServerApiService, IConfirmationService, IComponentActivator, IDisposable
  {
    public IServiceProvider ServiceProvider { get; }
    public SpaTestScope SpaTestScope { get; }
    public string Mode { get; set; } = "";
    public bool AllowSession { get; set; }
    public bool AcceptReply { get; set; }
    public int Writes { get; private set; }
    public int Errors => SpaTestScope.Store.GetState<NotificationState>().Messages.Count(notificationMessage => notificationMessage.MessageBarIntent == MessageBarIntent.Error);
    public ListAgentHumanLinks.LinkSummary LinkSummary { get; } = new(AgentHumanLinkId.From(Guid.NewGuid()), PrincipalId.New(), PrincipalId.New(),
      "Approved", grantedPermissionIds: [PermissionIds.ProfileWrite], grantExpiresAt: DateTimeOffset.UtcNow.AddDays(-1));
    private readonly List<IComponent> Components = [];

    public CredentialList CredentialList => Components.OfType<CredentialList>().Last();
    public PrincipalId OwnerPrincipalId { get; } = PrincipalId.New();

    public List<Type> Requests { get; } = [];
    public FormPrefillScope<ProfileState.UpdateProfileActionSet.Action> ProfileFormPrefillScope =>
      Components.OfType<FormPrefillScope<ProfileState.UpdateProfileActionSet.Action>>().Last();

    public async Task StoreDraft(string key = "feedback", string baseline = "before", string saved = "after")
    {
      await SpaTestScope.Store.WaitForInitializationAsync<FormDraftState>();
      FormDraftState formDraftState = SpaTestScope.Store.GetState<FormDraftState>();
      await formDraftState.SessionChanged(OwnerPrincipalId.ToString());
      await formDraftState.SaveDraft(key, OwnerPrincipalId.ToString(), saved, baseline);
      SpaTestScope.Store.GetState<FormDraftState>().Drafts.ShouldContainKey(key);
    }

    public Scenario()
    {
      ClaimsIdentity claimsIdentity = new([new Claim(ClaimTypes.Name, "Ada")], "test");
      ServiceCollection serviceCollection = StaticRenderHost.CreateServices(userClaimsPrincipal: new ClaimsPrincipal(claimsIdentity));
      serviceCollection.AddSingleton<IWebServerApiService>(this);
      serviceCollection.AddScoped<AuthenticationStateProvider, IdentitySessionAuthenticationStateProvider>();
      serviceCollection.AddScoped<FormDraftSession>();
      serviceCollection.AddSingleton<IConfirmationService>(this);
      serviceCollection.AddSingleton<IComponentActivator>(this);
      ServiceProvider = serviceCollection.BuildServiceProvider();
      SpaTestScope = SpaTestScope.Create(this);
    }

    public void Dispose()
    {
      SpaTestScope.Dispose();
      (ServiceProvider as IDisposable)?.Dispose();
    }

    public IComponent CreateInstance(Type componentType)
    {
      var component = (IComponent)ActivatorUtilities.CreateInstance(SpaTestScope.ServiceProvider, componentType);
      Components.Add(component);
      return component;
    }

    public async Task<string> Render<T>(Func<T, Task>? interact = null) where T : ComponentBase
    {
      IServiceProvider serviceProvider = SpaTestScope.ServiceProvider;
      await using InteractiveHtmlRenderer interactiveHtmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
      return await interactiveHtmlRenderer.Dispatcher.InvokeAsync(async () =>
      {
        RenderFragment renderFragment = renderTreeBuilder =>
        {
          renderTreeBuilder.OpenComponent<T>(0);
#if postgres
          if (typeof(T) == typeof(FeedbackItemPage) || typeof(T) == typeof(FeedbackAdminItemPage))
          {
            renderTreeBuilder.AddComponentParameter(1, nameof(FeedbackItemPage.FeedbackItemId), Guid.NewGuid());
          }
#endif

          renderTreeBuilder.CloseComponent();
        };
        HtmlRootComponent htmlRootComponent = interactiveHtmlRenderer.BeginRenderingComponent(typeof(CascadingAuthenticationState),
          ParameterView.FromDictionary(new Dictionary<string, object?> { ["ChildContent"] = renderFragment }));
        await htmlRootComponent.QuiescenceTask;
        if (interact is not null)
        {
          T page = Components.OfType<T>().Last();
          await interact(page);
          await Invoke(page, "StateHasChanged");
        }

        return htmlRootComponent.ToHtmlString();
      });
    }

    public Task<bool> ConfirmAsync(string title, string message, string confirmLabel, string cancelLabel, CancellationToken cancellationToken) =>
      Task.FromResult(Mode != "No");

    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>(IApiRequest apiRequest, CancellationToken cancellationToken)
      where TResponse : class
    {
      cancellationToken.ThrowIfCancellationRequested();
      if (apiRequest is not TrackEvent.Command && apiRequest.GetHttpVerb() != HttpVerb.Get && !AcceptReply)
      {
        Writes++;
      }

      Requests.Add(apiRequest.GetType());
      object response = apiRequest switch
      {
        TrackEvent.Command => new TrackEvent.Response(),
        GetCurrentSession.Query when Mode == "SignedOut" => new GetCurrentSession.Response(false, null),
        GetCurrentSession.Query when AllowSession || Mode.Length == 0 || AcceptReply || Mode == "No" => new GetCurrentSession.Response(true, OwnerPrincipalId),
#if postgres
        ReplyAsFiler.Command when AcceptReply => ReplyAsFiler.GetMockResponseFactory()(apiRequest),
#endif
        _ when Mode == "Throw" => throw new HttpRequestException("Offline"),
        _ when Mode == "Refuse" => new SharedProblemDetails { Status = 401, Title = "Unauthorized" },
        ListAgentHumanLinks.Query => new ListAgentHumanLinks.Response([LinkSummary]),
        SetAgentHumanLinkGrant.Command grantCommand => new SetAgentHumanLinkGrant.Response(grantCommand.AgentHumanLinkId, grantCommand.GrantsAllPermissions, grantCommand.GrantedPermissionIds, grantCommand.GrantExpiresAt),
#if postgres
        GetFeedback.Query => GetFeedback.GetMockResponseFactory()(apiRequest),
        GetFeedbackForAdmin.Query query => new GetFeedbackForAdmin.Response(FeedbackAdminView.Sample(query.FeedbackItemId)),
        ListMyFeedback.Query => ListMyFeedback.GetMockResponseFactory()(apiRequest),
#endif
        GetSiteSettings.Query => GetSiteSettings.GetMockResponseFactory()(apiRequest),
        GetPrincipal.Query => GetPrincipal.GetMockResponseFactory()(apiRequest),
        SetPrincipalRoles.Command rolesCommand => new SetPrincipalRoles.Response([.. rolesCommand.RoleIds]),
        SetPrincipalAgentScopes.Command scopesCommand => new SetPrincipalAgentScopes.Response([.. scopesCommand.Scopes]),
        SetRolePermissions.Command permissionsCommand => new SetRolePermissions.Response([.. permissionsCommand.PermissionIds]),
        SetRoleAgentScopes.Command roleScopesCommand => new SetRoleAgentScopes.Response([.. roleScopesCommand.Scopes]),
        GetRoles.Query => GetRoles.GetMockResponseFactory()(apiRequest),
        GetProfile.Query => GetProfile.GetMockResponseFactory()(apiRequest),
        GetUserChatTarget.Query => GetUserChatTarget.GetMockResponseFactory()(apiRequest),
        GetChatTarget.Query => GetChatTarget.GetMockResponseFactory()(apiRequest),
        _ => new SharedProblemDetails { Status = 503, Title = "Unavailable" }
      };
      return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(
        response is SharedProblemDetails sharedProblemDetails ? sharedProblemDetails : (TResponse)response);
    }
  }
}
