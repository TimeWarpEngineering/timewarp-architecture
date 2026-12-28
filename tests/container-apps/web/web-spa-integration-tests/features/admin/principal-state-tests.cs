#region Purpose
// The admin Principals actions dispatched headless against a scripted API, asserting
// what lands in PrincipalState.
#endregion

#region Design
// C-create in-proc ServiceProvider (same shape as feedback-admin-state-tests): a scripted
// IWebServerApiService answers per request type; states are re-read from the Store after Send.
// Covers SetSearch and SetSort landing on the fetch query, a failed fetch clearing the rows,
// OpenPrincipal storing the detail, a save sending the page's role ids, a failed role save
// leaving that detail in place, SetPrincipalAgentScopes sending the page's scopes, and the
// non-revealing 404.
#endregion

namespace PrincipalState_;

[TestTag("Integration")]
internal class PrincipalActions_Should_
{
  private static readonly PrincipalId SamplePrincipalId = PrincipalId.From(Guid.Parse("11111111-1111-1111-1111-111111111111"));

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<PrincipalActions_Should_>();

  public static async Task Fetch_Defaults_To_Store_Order_And_Stores_The_Rows()
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    ListPrincipals.Query? seenQuery = null;
    adminSpa.ScriptedApiService.Answer<ListPrincipals.Query>(query =>
    {
      seenQuery = query;
      return ListPrincipals.GetMockResponseFactory()(query);
    });

    await spaTestScope.Send(new PrincipalState.FetchPrincipalsActionSet.Action());

    seenQuery.ShouldNotBeNull();
    seenQuery.Search.ShouldBeNull();
    seenQuery.SortByPrincipalListSortColumn.ShouldBe(PrincipalListSortColumn.CreatedAt);
    seenQuery.SortDescending.ShouldBeFalse();
    PrincipalState principalState = spaTestScope.Store.GetState<PrincipalState>();
    principalState.Principals.ShouldNotBeNull().Count.ShouldBe(2);
    principalState.ListLoadError.ShouldBeNull();
  }

  public static async Task Search_And_Sort_Land_On_The_Fetch_Query()
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    ListPrincipals.Query? seenQuery = null;
    adminSpa.ScriptedApiService.Answer<ListPrincipals.Query>(query =>
    {
      seenQuery = query;
      return ListPrincipals.GetMockResponseFactory()(query);
    });

    await spaTestScope.Send(new PrincipalState.SetSearchActionSet.Action("  ada  "));
    await spaTestScope.Send(new PrincipalState.SetSortActionSet.Action(PrincipalListSortColumn.Email, sortDescending: true));
    await spaTestScope.Send(new PrincipalState.FetchPrincipalsActionSet.Action());

    seenQuery.ShouldNotBeNull();
    seenQuery.Search.ShouldBe("ada");
    seenQuery.SortByPrincipalListSortColumn.ShouldBe(PrincipalListSortColumn.Email);
    seenQuery.SortDescending.ShouldBeTrue();
    PrincipalState principalState = spaTestScope.Store.GetState<PrincipalState>();
    principalState.Search.ShouldBe("ada");
    principalState.SortByPrincipalListSortColumn.ShouldBe(PrincipalListSortColumn.Email);

    await spaTestScope.Send(new PrincipalState.SetSearchActionSet.Action("  "));
    await spaTestScope.Send(new PrincipalState.FetchPrincipalsActionSet.Action());
    seenQuery.Search.ShouldBeNull("blank text clears the search");
    seenQuery.SortByPrincipalListSortColumn.ShouldBe(PrincipalListSortColumn.Email, "clearing the search keeps the sort");
  }

  public static async Task Failed_Fetch_Clears_The_Rows_And_Sets_A_List_Error()
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    adminSpa.ScriptedApiService.Answer<ListPrincipals.Query>(query => ListPrincipals.GetMockResponseFactory()(query));
    await spaTestScope.Send(new PrincipalState.FetchPrincipalsActionSet.Action());
    spaTestScope.Store.GetState<PrincipalState>().Principals.ShouldNotBeNull();

    adminSpa.ScriptedApiService.Problem<ListPrincipals.Query>(new SharedProblemDetails { Status = 403, Title = "Profile access required" });
    await spaTestScope.Send(new PrincipalState.SetSearchActionSet.Action("ada"));
    await spaTestScope.Send(new PrincipalState.FetchPrincipalsActionSet.Action());

    PrincipalState principalState = spaTestScope.Store.GetState<PrincipalState>();
    principalState.Principals.ShouldBeNull();
    principalState.ListLoadError.ShouldNotBeNull();
  }

  public static async Task Open_Stores_The_Detail()
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    adminSpa.ScriptedApiService.Answer<GetPrincipal.Query>(query => GetPrincipal.GetMockResponseFactory()(query));

    await spaTestScope.Send(new PrincipalState.OpenPrincipalActionSet.Action(SamplePrincipalId));

    PrincipalState principalState = spaTestScope.Store.GetState<PrincipalState>();
    GetPrincipal.PrincipalDetailDto currentPrincipalDetailDto = principalState.CurrentPrincipalDetailDto.ShouldNotBeNull();
    currentPrincipalDetailDto.PrincipalId.ShouldBe(SamplePrincipalId);
    currentPrincipalDetailDto.PrincipalProfileDto.ShouldNotBeNull().DisplayName.ShouldBe("Ada Lovelace");
    principalState.LoadError.ShouldBeNull();
    currentPrincipalDetailDto.RoleIds.ShouldContain(RoleIds.MemberRoleId);
    currentPrincipalDetailDto.RoleIds.ShouldNotContain(RoleIds.AdministratorRoleId);
  }

  public static async Task SetRoles_Should_Send_The_Command_Role_Ids()
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    SetPrincipalRoles.Command? seenCommand = null;
    adminSpa.ScriptedApiService.Answer<SetPrincipalRoles.Command>(command =>
    {
      seenCommand = command;
      return new SetPrincipalRoles.Response([.. command.RoleIds]);
    });

    SetPrincipalRoles.Command pageCommand = new()
    {
      PrincipalId = SamplePrincipalId,
      RoleIds = [RoleIds.AdministratorRoleId]
    };
    ApiOutcome apiOutcome = await ApiDispatch<PrincipalState.SetPrincipalRolesActionSet.Action>.Run(() => spaTestScope.Store.GetState<PrincipalState>().SetPrincipalRoles(pageCommand));

    seenCommand.ShouldNotBeNull();
    seenCommand.RoleIds.ShouldBe([RoleIds.AdministratorRoleId]);
    seenCommand.ShouldNotBeSameAs(pageCommand);
    pageCommand.RoleIds.ShouldBe([RoleIds.AdministratorRoleId]);
    apiOutcome.ShouldBe(ApiOutcome.Succeeded);
  }

  public static async Task SetRoles_Should_Leave_The_Open_Principal_When_The_Save_Fails()
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    adminSpa.ScriptedApiService.Answer<GetPrincipal.Query>(query => GetPrincipal.GetMockResponseFactory()(query));
    await spaTestScope.Send(new PrincipalState.OpenPrincipalActionSet.Action(SamplePrincipalId));

    adminSpa.ScriptedApiService.Problem<SetPrincipalRoles.Command>(new SharedProblemDetails { Status = 409, Title = "Rejected" });
    ApiOutcome apiOutcome = await ApiDispatch<PrincipalState.SetPrincipalRolesActionSet.Action>.Run(() => spaTestScope.Store.GetState<PrincipalState>().SetPrincipalRoles(new SetPrincipalRoles.Command
    {
      PrincipalId = SamplePrincipalId,
      RoleIds = [RoleIds.AdministratorRoleId]
    }));

    PrincipalState principalState = spaTestScope.Store.GetState<PrincipalState>();
    apiOutcome.ShouldBe(ApiOutcome.Failed);
    GetPrincipal.PrincipalDetailDto currentPrincipalDetailDto = principalState.CurrentPrincipalDetailDto.ShouldNotBeNull();
    currentPrincipalDetailDto.RoleIds.ShouldBe([RoleIds.MemberRoleId]);
    currentPrincipalDetailDto.AgentScopeGrants.ShouldBeEmpty();
  }

  public static async Task SetAgentScopes_Should_Send_The_Command_Scopes()
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    SetPrincipalAgentScopes.Command? seenCommand = null;
    adminSpa.ScriptedApiService.Answer<SetPrincipalAgentScopes.Command>(command =>
    {
      seenCommand = command;
      return new SetPrincipalAgentScopes.Response([.. command.Scopes]);
    });

    SetPrincipalAgentScopes.Command pageCommand = new()
    {
      PrincipalId = SamplePrincipalId,
      Scopes = [AgentScopes.FeedbackRead]
    };
    ApiOutcome apiOutcome = await ApiDispatch<PrincipalState.SetPrincipalAgentScopesActionSet.Action>.Run(() => spaTestScope.Store.GetState<PrincipalState>().SetPrincipalAgentScopes(pageCommand));

    seenCommand.ShouldNotBeNull();
    seenCommand.Scopes.ShouldBe([AgentScopes.FeedbackRead]);
    seenCommand.ShouldNotBeSameAs(pageCommand);
    pageCommand.Scopes.ShouldBe([AgentScopes.FeedbackRead]);
    apiOutcome.ShouldBe(ApiOutcome.Succeeded);
  }

  public static async Task Open_Of_A_Missing_Principal_Sets_A_Non_Revealing_Error()
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    adminSpa.ScriptedApiService.Problem<GetPrincipal.Query>(new SharedProblemDetails { Status = 404, Title = "Principal not found" });

    await spaTestScope.Send(new PrincipalState.OpenPrincipalActionSet.Action(SamplePrincipalId));

    PrincipalState principalState = spaTestScope.Store.GetState<PrincipalState>();
    principalState.CurrentPrincipalDetailDto.ShouldBeNull();
    principalState.LoadError.ShouldBe("This principal is not available.");
  }

  public static async Task Open_Of_Another_Principal_Clears_The_Previous_One_When_It_Fails()
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    adminSpa.ScriptedApiService.Answer<GetPrincipal.Query>(query => GetPrincipal.GetMockResponseFactory()(query));
    await spaTestScope.Send(new PrincipalState.OpenPrincipalActionSet.Action(SamplePrincipalId));
    spaTestScope.Store.GetState<PrincipalState>().CurrentPrincipalDetailDto.ShouldNotBeNull();

    adminSpa.ScriptedApiService.Problem<GetPrincipal.Query>(new SharedProblemDetails { Status = 500, Title = "Boom" });
    await spaTestScope.Send(new PrincipalState.OpenPrincipalActionSet.Action(PrincipalId.New()));

    spaTestScope.Store.GetState<PrincipalState>().CurrentPrincipalDetailDto.ShouldBeNull();
  }

  private sealed class AdminSpa : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; }
    public ScriptedApiService ScriptedApiService { get; } = new();

    public AdminSpa()
    {
      ServiceCollection serviceCollection = new();
      serviceCollection.AddLogging();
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
      serviceCollection.AddSingleton<TimeWarp.Architecture.Services.IWebServerApiService>(ScriptedApiService);
      serviceCollection.AddScoped<AuthenticationStateProvider, SignedInAuthenticationStateProvider>();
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

  private sealed class ScriptedApiService : TimeWarp.Architecture.Services.IWebServerApiService
  {
    private readonly Dictionary<Type, Func<IApiRequest, object>> Answers = [];

    public void Answer<TRequest>(Func<TRequest, object> answer) where TRequest : IApiRequest =>
      Answers[typeof(TRequest)] = apiRequest => answer((TRequest)apiRequest);

    public void Problem<TRequest>(SharedProblemDetails sharedProblemDetails) where TRequest : IApiRequest =>
      Answers[typeof(TRequest)] = _ => sharedProblemDetails;

    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      _ = cancellationToken;
      if (!Answers.TryGetValue(apiRequest.GetType(), out Func<IApiRequest, object>? answer))
      {
        throw new InvalidOperationException($"No scripted response for {apiRequest.GetType()}.");
      }

      return answer(apiRequest) switch
      {
        SharedProblemDetails sharedProblemDetails => Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(sharedProblemDetails),
        TResponse response => Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(response),
        object other => throw new InvalidOperationException($"Scripted {other.GetType()} is not {typeof(TResponse)}."),
        _ => throw new InvalidOperationException("Scripted response was null.")
      };
    }
  }

  private sealed class SignedInAuthenticationStateProvider : AuthenticationStateProvider
  {
    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
      ClaimsIdentity claimsIdentity = new([new Claim("sub", Guid.NewGuid().ToString())], authenticationType: "test");
      return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(claimsIdentity)));
    }
  }
}
