#region Purpose
// Ask @ references: the generated resource-type registry, the permission-filtered type
// list, @ -> types -> search -> choose at the AskReferenceState seam, and page_context resolving a
// chosen token to its typed id.
#endregion

#region Design
// C-create in-proc SPA ServiceProvider per test (no Aspire), like the command palette tests: the
// permission filter needs a controllable principal, and the SPA's own PolicyRegistration decides
// which types a principal may list. List queries go through MockWebApiService, the app's offline
// mode, which answers from each contract's GetMockResponseFactory (those honour Search), so a
// search runs the same generated query builder and item mapping the browser does. Its inner
// fall-through IApiService is a fake that is never reached. Server-side search and 403 behaviour
// are pinned by the co-located handler runfiles and web-server integration tests; the picker
// markup and caret insertion are the Playwright Ask surface test.
// Offer_A_Member_Only_Their_Own_Resource_Types: A type the member was not offered cannot be searched.
#endregion

namespace AskReference_;

[TestTag("Unit")]
internal class AskReference_Should_
{
  private static readonly string[] Administrator = [.. PermissionIds.All];

  private static readonly string[] Member =
  [
    PermissionIds.ProfileRead,
    PermissionIds.SettingsRead,
    PermissionIds.FeedbackFileSelf,
    PermissionIds.CredentialManageSelf,
  ];

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AskReference_Should_>();

  public static Task Generate_A_Registry_Entry_Per_Referenceable_List_Query()
  {
    ResourceReferenceRegistry.All.Select(static resourceReferenceType => resourceReferenceType.Prefix)
      .ShouldBe(["credential", "feedback", "my-feedback", "principal", "role"]);
    ResourceReferenceType principalResourceReferenceType = ResourceReferenceRegistry.Find("principal").ShouldNotBeNull();
    principalResourceReferenceType.IdTypeName.ShouldBe(nameof(PrincipalId));
    principalResourceReferenceType.Policy.ShouldBe(PermissionIds.AdminPrincipalsRead);
    ResourceReferenceRegistry.Find("credential")!.IdTypeName.ShouldBe(nameof(CredentialId));
    ResourceReferenceRegistry.Find("feedback")!.Policy.ShouldBe(PermissionIds.FeedbackRead);
    ResourceReferenceRegistry.Find("my-feedback")!.Policy.ShouldBe(PermissionIds.FeedbackFileSelf);
    ResourceReferenceRegistry.Find("role")!.Policy.ShouldBe(PermissionIds.AdminRolesRead);
    ResourceReferenceRegistry.Find("nope").ShouldBeNull();
    return Task.CompletedTask;
  }

  public static async Task Offer_A_Member_Only_Their_Own_Resource_Types()
  {
    using ReferenceSpa referenceSpa = new(Member);
    using SpaTestScope spaTestScope = SpaTestScope.Create(referenceSpa);

    await spaTestScope.Send(new AskReferenceState.OpenActionSet.Action());
    AskReferenceState askReferenceState = spaTestScope.Store.GetState<AskReferenceState>();

    askReferenceState.IsOpen.ShouldBeTrue();
    askReferenceState.Types.Select(static resourceReferenceTypeRow => resourceReferenceTypeRow.Prefix).ShouldBe(["credential", "my-feedback"]);

    await spaTestScope.Send(new AskReferenceState.ChooseTypeActionSet.Action("principal"));
    spaTestScope.Store.GetState<AskReferenceState>().SelectedResourceReferenceTypeRow.ShouldBeNull();
  }

  public static async Task Offer_An_Administrator_Every_Resource_Type()
  {
    using ReferenceSpa referenceSpa = new(Administrator);
    using SpaTestScope spaTestScope = SpaTestScope.Create(referenceSpa);

    await spaTestScope.Send(new AskReferenceState.OpenActionSet.Action());

    spaTestScope.Store.GetState<AskReferenceState>().Types.Select(static resourceReferenceTypeRow => resourceReferenceTypeRow.Prefix)
      .ShouldBe(["credential", "feedback", "my-feedback", "principal", "role"]);
  }

  public static async Task Offer_Signed_Out_Visitors_No_Types()
  {
    using ReferenceSpa referenceSpa = new(permissions: null);
    using SpaTestScope spaTestScope = SpaTestScope.Create(referenceSpa);

    await spaTestScope.Send(new AskReferenceState.OpenActionSet.Action());

    spaTestScope.Store.GetState<AskReferenceState>().Types.ShouldBeEmpty();
  }

  public static async Task Filter_Types_Then_Search_Then_Choose()
  {
    using ReferenceSpa referenceSpa = new(Administrator);
    using SpaTestScope spaTestScope = SpaTestScope.Create(referenceSpa);

    await spaTestScope.Send(new AskReferenceState.OpenActionSet.Action());
    await spaTestScope.Send(new AskReferenceState.FilterActionSet.Action("feed"));
    AskReferenceState askReferenceState = spaTestScope.Store.GetState<AskReferenceState>();
    askReferenceState.VisibleTypes.Select(static resourceReferenceTypeRow => resourceReferenceTypeRow.Prefix).ShouldBe(["feedback", "my-feedback"]);
    askReferenceState.HighlightedIndex.ShouldBe(0);
    await spaTestScope.Send(new AskReferenceState.MoveHighlightActionSet.Action(1));
    spaTestScope.Store.GetState<AskReferenceState>().HighlightedResourceReferenceTypeRow!.Prefix.ShouldBe("my-feedback");

    await spaTestScope.Send(new AskReferenceState.ChooseTypeActionSet.Action("feedback"));
    askReferenceState = spaTestScope.Store.GetState<AskReferenceState>();
    askReferenceState.SelectedResourceReferenceTypeRow!.Prefix.ShouldBe("feedback");
    askReferenceState.Items.Select(static resourceReferenceItem => resourceReferenceItem.Label).ShouldBe(["Mock bug report", "Mock feature request"]);
    askReferenceState.VisibleTypes.ShouldBeEmpty();

    await spaTestScope.Send(new AskReferenceState.FilterActionSet.Action("bug"));
    askReferenceState = spaTestScope.Store.GetState<AskReferenceState>();
    askReferenceState.IsSearching.ShouldBeFalse();
    ResourceReferenceItem bugResourceReferenceItem = askReferenceState.Items.ShouldHaveSingleItem();
    bugResourceReferenceItem.Token.ShouldBe("@feedback:11111111-1111-1111-1111-111111111111");
    bugResourceReferenceItem.IdTypeName.ShouldBe(nameof(FeedbackItemId));
    askReferenceState.HighlightedResourceReferenceItem.ShouldBe(bugResourceReferenceItem);

    await spaTestScope.Send(new AskReferenceState.ChooseActionSet.Action(bugResourceReferenceItem));
    askReferenceState = spaTestScope.Store.GetState<AskReferenceState>();
    askReferenceState.IsOpen.ShouldBeFalse();
    askReferenceState.SelectedResourceReferenceTypeRow.ShouldBeNull();
    askReferenceState.Chosen.ShouldBe([bugResourceReferenceItem]);
  }

  public static async Task Search_A_Members_Own_Credentials_By_Display_Name()
  {
    using ReferenceSpa referenceSpa = new(Member);
    using SpaTestScope spaTestScope = SpaTestScope.Create(referenceSpa);

    await spaTestScope.Send(new AskReferenceState.OpenActionSet.Action());
    await spaTestScope.Send(new AskReferenceState.ChooseTypeActionSet.Action("credential"));
    AskReferenceState askReferenceState = spaTestScope.Store.GetState<AskReferenceState>();
    askReferenceState.Items.Select(static resourceReferenceItem => resourceReferenceItem.Label).ShouldBe(["Work laptop", "1Password"]);
    askReferenceState.Items.ShouldAllBe(static resourceReferenceItem => resourceReferenceItem.IdTypeName == "CredentialId" && resourceReferenceItem.Token.StartsWith("@credential:"));

    await spaTestScope.Send(new AskReferenceState.FilterActionSet.Action("laptop"));
    spaTestScope.Store.GetState<AskReferenceState>().Items.ShouldHaveSingleItem().Label.ShouldBe("Work laptop");
  }

  public static async Task Choose_A_Type_By_Typing_Its_Prefix_And_Go_Back()
  {
    using ReferenceSpa referenceSpa = new(Administrator);
    using SpaTestScope spaTestScope = SpaTestScope.Create(referenceSpa);

    await spaTestScope.Send(new AskReferenceState.OpenActionSet.Action());
    await spaTestScope.Send(new AskReferenceState.FilterActionSet.Action("role:"));
    AskReferenceState askReferenceState = spaTestScope.Store.GetState<AskReferenceState>();
    askReferenceState.SelectedResourceReferenceTypeRow!.Prefix.ShouldBe("role");
    askReferenceState.Term.ShouldBe("");
    askReferenceState.Items.Select(static resourceReferenceItem => resourceReferenceItem.Label).ShouldContain("Administrator");

    await spaTestScope.Send(new AskReferenceState.BackActionSet.Action());
    askReferenceState = spaTestScope.Store.GetState<AskReferenceState>();
    askReferenceState.SelectedResourceReferenceTypeRow.ShouldBeNull();
    askReferenceState.Items.ShouldBeEmpty();
    askReferenceState.VisibleTypes.Count.ShouldBe(askReferenceState.Types.Count);

    await spaTestScope.Send(new AskReferenceState.CloseActionSet.Action());
    spaTestScope.Store.GetState<AskReferenceState>().IsOpen.ShouldBeFalse();
  }

  public static async Task Resolve_A_Chosen_Token_To_Its_Typed_Id_In_Page_Context()
  {
    using ReferenceSpa referenceSpa = new(Administrator);
    using SpaTestScope spaTestScope = SpaTestScope.Create(referenceSpa);

    await spaTestScope.Send(new AskReferenceState.OpenActionSet.Action());
    await spaTestScope.Send(new AskReferenceState.ChooseTypeActionSet.Action("principal"));
    ResourceReferenceItem adaResourceReferenceItem = spaTestScope.Store.GetState<AskReferenceState>().Items
      .Single(static resourceReferenceItem => resourceReferenceItem.Label == "Ada Lovelace");
    await spaTestScope.Send(new AskReferenceState.ChooseActionSet.Action(adaResourceReferenceItem));

    PrincipalId.Parse(adaResourceReferenceItem.Id, provider: null).ShouldBe(PrincipalId.From(Guid.Parse("11111111-1111-1111-1111-111111111111")));

    string context = PageAgentContext.Describe(spaTestScope.Store, "/");
    using (JsonDocument jsonDocument = JsonDocument.Parse(context))
    {
      JsonElement reference = jsonDocument.RootElement.GetProperty("references").EnumerateArray().ShouldHaveSingleItem();
      reference.GetProperty("token").GetString().ShouldBe("@principal:11111111-1111-1111-1111-111111111111");
      reference.GetProperty("type").GetString().ShouldBe("principal");
      reference.GetProperty("idType").GetString().ShouldBe(nameof(PrincipalId));
      reference.GetProperty("id").GetString().ShouldBe("11111111-1111-1111-1111-111111111111");
      reference.GetProperty("label").GetString().ShouldBe("Ada Lovelace");
    }

    AgentAskInstructions.Preface.ShouldContain("page_context.references");

    await spaTestScope.Send(new AgentSurfaceState.NewConversationActionSet.Action());
    using (JsonDocument documentJsonDocument = JsonDocument.Parse(PageAgentContext.Describe(spaTestScope.Store, "/")))
    {
      documentJsonDocument.RootElement.GetProperty("references").GetArrayLength().ShouldBe(0);
    }
  }

  public static async Task Forget_Types_And_Chosen_References_When_The_Principal_Changes()
  {
    using ReferenceSpa referenceSpa = new(Administrator);
    using SpaTestScope spaTestScope = SpaTestScope.Create(referenceSpa);
    string principalId = AskReferenceState.PrincipalIdOf(referenceSpa.UserClaimsPrincipal);
    principalId.ShouldNotBeNullOrEmpty();
    await spaTestScope.Send(new AskReferenceState.SessionChangedActionSet.Action(principalId));

    await spaTestScope.Send(new AskReferenceState.OpenActionSet.Action());
    await spaTestScope.Send(new AskReferenceState.ChooseTypeActionSet.Action("principal"));
    ResourceReferenceItem adaResourceReferenceItem = spaTestScope.Store.GetState<AskReferenceState>().Items
      .Single(static resourceReferenceItem => resourceReferenceItem.Label == "Ada Lovelace");
    await spaTestScope.Send(new AskReferenceState.ChooseActionSet.Action(adaResourceReferenceItem));
    await spaTestScope.Send(new AskReferenceState.OpenActionSet.Action());

    await spaTestScope.Send(new AskReferenceState.SessionChangedActionSet.Action(principalId));
    AskReferenceState askReferenceState = spaTestScope.Store.GetState<AskReferenceState>();
    askReferenceState.Chosen.ShouldBe([adaResourceReferenceItem]);
    askReferenceState.IsOpen.ShouldBeTrue();

    await spaTestScope.Send(new AskReferenceState.SessionChangedActionSet.Action(AskReferenceState.PrincipalIdOf(new ClaimsPrincipal(new ClaimsIdentity()))));
    askReferenceState = spaTestScope.Store.GetState<AskReferenceState>();
    askReferenceState.IsOpen.ShouldBeFalse();
    askReferenceState.Types.ShouldBeEmpty();
    askReferenceState.Chosen.ShouldBeEmpty();
    askReferenceState.SessionPrincipalId.ShouldBeEmpty();
    using (JsonDocument jsonDocument = JsonDocument.Parse(PageAgentContext.Describe(spaTestScope.Store, "/")))
    {
      jsonDocument.RootElement.GetProperty("references").GetArrayLength().ShouldBe(0);
    }

    await spaTestScope.Send(new AskReferenceState.OpenActionSet.Action());
    await spaTestScope.Send(new AskReferenceState.SessionChangedActionSet.Action(Guid.NewGuid().ToString()));
    askReferenceState = spaTestScope.Store.GetState<AskReferenceState>();
    askReferenceState.IsOpen.ShouldBeFalse();
    askReferenceState.Types.ShouldBeEmpty();
  }

  private sealed class ReferenceSpa : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; }
    public ClaimsPrincipal UserClaimsPrincipal { get; }

    public ReferenceSpa(string[]? permissions)
    {
      UserClaimsPrincipal = permissions is null
        ? new ClaimsPrincipal(new ClaimsIdentity())
        : new ClaimsPrincipal(new ClaimsIdentity(
          [
            new Claim("sub", Guid.NewGuid().ToString()),
            .. permissions.Select(static permission => new Claim(PermissionIds.ClaimType, permission)),
          ],
          authenticationType: "test"));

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
      serviceCollection.AddScoped<AuthenticationStateProvider>(_ => new FixedAuthenticationStateProvider(UserClaimsPrincipal));
      serviceCollection.AddScoped(_ => A.Fake<IJSRuntime>());
      serviceCollection.AddScoped<NavigationManager, TestNavigationManager>();
      serviceCollection.AddScoped<IWebServerApiService>(serviceProvider => new MockWebApiService
      (
        A.Fake<IApiService>(),
        serviceProvider.GetRequiredService<ILogger<MockWebApiService>>(),
        serviceProvider
      ));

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

  private sealed class FixedAuthenticationStateProvider(ClaimsPrincipal userClaimsPrincipal) : AuthenticationStateProvider
  {
    public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
      Task.FromResult(new AuthenticationState(userClaimsPrincipal));
  }
}
