#region Purpose
// RoleState contract actions at run time: GetRoles stores the list, GetRole stores the response,
// and a save sends the permission or scope list the caller put on the command.
#endregion

#region Design
// In-proc SPA container with a scripted IWebServerApiService, the same shape as the ClearChatTarget confirmation tests.
// The dispatch methods are called on the store's RoleState, the way a page calls them. Mediator never saw the
// generated Actions as source, so a passing dispatch proves the [ContractState] declaration reached its Send arms.
// The save case sends the page's lists. The store has no permission or agent-scope draft. The page's own
// Command is not the instance that is sent. UpdateRole keeps the snapshot's permission and scope lists
// and stores the name and description from the command that was sent. A failed SetRolePermissions or
// SetRoleAgentScopes returns ApiOutcome.Failed and leaves RoleSnapshot on the fetched lists.
#endregion

namespace RoleStateContractActions_;

using IAssemblyMarker = TimeWarp.Architecture.Web.Spa.IAssemblyMarker;

[TestTag("Unit")]
internal class RoleState_Contract_Actions_Should
{
  private static readonly RoleId RoleId = RoleId.From(Guid.Parse("5b0c4a0e-7c6b-4d43-9a54-1f2d1c0a9e01"));

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<RoleState_Contract_Actions_Should>();

  public static async Task GetRoles_Should_Store_The_List()
  {
    ScriptedWebServer scriptedWebServer = new();
    using RoleSpa roleSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(roleSpa);

    await spaTestScope.Store.GetState<RoleState>().GetRoles();

    RoleState roleState = spaTestScope.Store.GetState<RoleState>();
    roleState.RoleList.ShouldNotBeNull().Select(roleDto => roleDto.RoleId).ShouldBe([RoleId]);
    roleState.RoleSnapshotResponse.ShouldBeNull();
    GetRoles.Query sentQuery = scriptedWebServer.Requests.OfType<GetRoles.Query>().ShouldHaveSingleItem();
  }

  public static async Task GetRole_Should_Store_The_Response()
  {
    ScriptedWebServer scriptedWebServer = new();
    using RoleSpa roleSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(roleSpa);

    await spaTestScope.Store.GetState<RoleState>().GetRole(new GetRole.Query { RoleId = RoleId });

    GetRole.Response storedResponse = spaTestScope.Store.GetState<RoleState>().RoleSnapshotResponse.ShouldNotBeNull();
    storedResponse.RoleId.ShouldBe(RoleId);
    storedResponse.Name.ShouldBe("Editor");
    storedResponse.Description.ShouldBe("Edits things.");
    storedResponse.Permissions.ShouldBe([PermissionIds.AdminRolesRead]);
    storedResponse.AgentScopes.ShouldBe(["scope.read"]);
    GetRole.Query sentQuery = scriptedWebServer.Requests.OfType<GetRole.Query>().ShouldHaveSingleItem();
    sentQuery.RoleId.ShouldBe(RoleId);

    UpdateRole.Command copyCommand = UpdateRole.Command.From(storedResponse);
    copyCommand.RoleId.ShouldBe(RoleId);
    copyCommand.Name.ShouldBe("Editor");
    copyCommand.Name = "draft";
    spaTestScope.Store.GetState<RoleState>().RoleSnapshotResponse!.Name.ShouldBe("Editor");
  }

  public static async Task UpdateRole_Should_Keep_Permissions_And_Replace_The_Name()
  {
    ScriptedWebServer scriptedWebServer = new();
    using RoleSpa roleSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(roleSpa);
    await spaTestScope.Store.GetState<RoleState>().GetRole(new GetRole.Query { RoleId = RoleId });

    UpdateRole.Command pageCommand = UpdateRole.Command.From(spaTestScope.Store.GetState<RoleState>().RoleSnapshotResponse!);
    pageCommand.Name = "Copy editor";
    await spaTestScope.Store.GetState<RoleState>().UpdateRole(pageCommand);

    GetRole.Response storedResponse = spaTestScope.Store.GetState<RoleState>().RoleSnapshotResponse.ShouldNotBeNull();
    storedResponse.Name.ShouldBe("Copy editor");
    storedResponse.Description.ShouldBe("Edits things.");
    storedResponse.Permissions.ShouldBe([PermissionIds.AdminRolesRead]);
    storedResponse.AgentScopes.ShouldBe(["scope.read"]);
    UpdateRole.Command sentCommand = scriptedWebServer.Requests.OfType<UpdateRole.Command>().ShouldHaveSingleItem();
    sentCommand.ShouldNotBeSameAs(pageCommand);
    sentCommand.Name.ShouldBe("Copy editor");
    pageCommand.Name.ShouldBe("Copy editor");
  }

  public static async Task UpdateRole_Should_Store_The_Name_That_Was_Sent()
  {
    ScriptedWebServer scriptedWebServer = new();
    using RoleSpa roleSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(roleSpa);
    await spaTestScope.Store.GetState<RoleState>().GetRole(new GetRole.Query { RoleId = RoleId });

    UpdateRole.Command pageCommand = UpdateRole.Command.From(spaTestScope.Store.GetState<RoleState>().RoleSnapshotResponse!);
    pageCommand.Name = "Copy editor";
    pageCommand.Description = "Edits things.";
    scriptedWebServer.BeforeResponse = apiRequest =>
    {
      if (apiRequest is UpdateRole.Command)
      {
        pageCommand.Name = "typed while saving";
        pageCommand.Description = "typed description";
      }
    };

    await spaTestScope.Store.GetState<RoleState>().UpdateRole(pageCommand);

    GetRole.Response storedResponse = spaTestScope.Store.GetState<RoleState>().RoleSnapshotResponse.ShouldNotBeNull();
    storedResponse.Name.ShouldBe("Copy editor");
    storedResponse.Description.ShouldBe("Edits things.");
    storedResponse.Permissions.ShouldBe([PermissionIds.AdminRolesRead]);
    storedResponse.AgentScopes.ShouldBe(["scope.read"]);
    UpdateRole.Command sentCommand = scriptedWebServer.Requests.OfType<UpdateRole.Command>().ShouldHaveSingleItem();
    sentCommand.Name.ShouldBe("Copy editor");
    sentCommand.Description.ShouldBe("Edits things.");
    sentCommand.ShouldNotBeSameAs(pageCommand);
    pageCommand.Name.ShouldBe("typed while saving");
    pageCommand.Description.ShouldBe("typed description");
  }

  public static async Task SetRolePermissions_Should_Send_The_Page_List()
  {
    ScriptedWebServer scriptedWebServer = new();
    using RoleSpa roleSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(roleSpa);
    await spaTestScope.Store.GetState<RoleState>().GetRole(new GetRole.Query { RoleId = RoleId });

    SetRolePermissions.Command pageCommand = new()
    {
      RoleId = RoleId,
      PermissionIds = [PermissionIds.AdminRolesRead, PermissionIds.AdminRolesManage]
    };
    ApiOutcome apiOutcome = await ApiDispatch<RoleState.SetRolePermissionsActionSet.Action>.Run(() => spaTestScope.Store.GetState<RoleState>().SetRolePermissions(pageCommand));

    SetRolePermissions.Command sentCommand = scriptedWebServer.Requests.OfType<SetRolePermissions.Command>().ShouldHaveSingleItem();
    sentCommand.RoleId.ShouldBe(RoleId);
    sentCommand.PermissionIds.ShouldBe([PermissionIds.AdminRolesRead, PermissionIds.AdminRolesManage], ignoreOrder: true);
    sentCommand.ShouldNotBeSameAs(pageCommand);
    pageCommand.PermissionIds.Count.ShouldBe(2);
    RoleState roleState = spaTestScope.Store.GetState<RoleState>();
    apiOutcome.ShouldBe(ApiOutcome.Succeeded);
    roleState.RoleSnapshotResponse.ShouldNotBeNull().Permissions.ShouldBe(
      [PermissionIds.AdminRolesRead, PermissionIds.AdminRolesManage],
      ignoreOrder: true);
    roleState.RoleSnapshotResponse.AgentScopes.ShouldBe(["scope.read"]);
  }

  public static async Task SetRoleAgentScopes_Should_Send_The_Page_List()
  {
    ScriptedWebServer scriptedWebServer = new();
    using RoleSpa roleSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(roleSpa);
    await spaTestScope.Store.GetState<RoleState>().GetRole(new GetRole.Query { RoleId = RoleId });

    SetRoleAgentScopes.Command pageCommand = new()
    {
      RoleId = RoleId,
      Scopes = ["scope.read", "scope.write"]
    };
    ApiOutcome apiOutcome = await ApiDispatch<RoleState.SetRoleAgentScopesActionSet.Action>.Run(() => spaTestScope.Store.GetState<RoleState>().SetRoleAgentScopes(pageCommand));

    SetRoleAgentScopes.Command sentCommand = scriptedWebServer.Requests.OfType<SetRoleAgentScopes.Command>().ShouldHaveSingleItem();
    sentCommand.Scopes.ShouldBe(["scope.read", "scope.write"]);
    sentCommand.ShouldNotBeSameAs(pageCommand);
    RoleState roleState = spaTestScope.Store.GetState<RoleState>();
    apiOutcome.ShouldBe(ApiOutcome.Succeeded);
    roleState.RoleSnapshotResponse.ShouldNotBeNull().AgentScopes.ShouldBe(["scope.read", "scope.write"]);
    roleState.RoleSnapshotResponse.Permissions.ShouldBe([PermissionIds.AdminRolesRead]);
  }

  public static async Task SetRolePermissions_Should_Leave_The_Snapshot_When_The_Save_Fails()
  {
    ScriptedWebServer scriptedWebServer = new();
    scriptedWebServer.Problems.Add(typeof(SetRolePermissions.Command));
    using RoleSpa roleSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(roleSpa);
    await spaTestScope.Store.GetState<RoleState>().GetRole(new GetRole.Query { RoleId = RoleId });

    ApiOutcome apiOutcome = await ApiDispatch<RoleState.SetRolePermissionsActionSet.Action>.Run(() => spaTestScope.Store.GetState<RoleState>().SetRolePermissions(new SetRolePermissions.Command
    {
      RoleId = RoleId,
      PermissionIds = [PermissionIds.AdminRolesManage]
    }));

    RoleState roleState = spaTestScope.Store.GetState<RoleState>();
    apiOutcome.ShouldBe(ApiOutcome.Failed);
    GetRole.Response storedResponse = roleState.RoleSnapshotResponse.ShouldNotBeNull();
    storedResponse.Permissions.ShouldBe([PermissionIds.AdminRolesRead]);
    storedResponse.AgentScopes.ShouldBe(["scope.read"]);
    storedResponse.Name.ShouldBe("Editor");
  }

  public static async Task SetRoleAgentScopes_Should_Leave_The_Snapshot_When_The_Save_Fails()
  {
    ScriptedWebServer scriptedWebServer = new();
    scriptedWebServer.Problems.Add(typeof(SetRoleAgentScopes.Command));
    using RoleSpa roleSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(roleSpa);
    await spaTestScope.Store.GetState<RoleState>().GetRole(new GetRole.Query { RoleId = RoleId });

    ApiOutcome apiOutcome = await ApiDispatch<RoleState.SetRoleAgentScopesActionSet.Action>.Run(() => spaTestScope.Store.GetState<RoleState>().SetRoleAgentScopes(new SetRoleAgentScopes.Command
    {
      RoleId = RoleId,
      Scopes = ["scope.write"]
    }));

    RoleState roleState = spaTestScope.Store.GetState<RoleState>();
    apiOutcome.ShouldBe(ApiOutcome.Failed);
    GetRole.Response storedResponse = roleState.RoleSnapshotResponse.ShouldNotBeNull();
    storedResponse.AgentScopes.ShouldBe(["scope.read"]);
    storedResponse.Permissions.ShouldBe([PermissionIds.AdminRolesRead]);
    storedResponse.Name.ShouldBe("Editor");
  }

  private sealed class ScriptedWebServer : IWebServerApiService
  {
    public List<IApiRequest> Requests { get; } = [];

    public HashSet<Type> Problems { get; } = [];

    public Action<IApiRequest>? BeforeResponse { get; set; }

    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      cancellationToken.ThrowIfCancellationRequested();
      Requests.Add(apiRequest);
      BeforeResponse?.Invoke(apiRequest);
      if (Problems.Contains(apiRequest.GetType()))
      {
        return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>
        (
          new SharedProblemDetails { Status = 409, Title = "Rejected" }
        );
      }

      object response = apiRequest switch
      {
        GetRoles.Query => new GetRoles.Response
        (
          totalCount: 1,
          [new GetRoles.RoleDto(RoleId, "Editor", "Edits things.", [PermissionIds.AdminRolesRead], ["scope.read"])]
        ),
        GetRole.Query => new GetRole.Response
        (
          roleId: RoleId,
          name: "Editor",
          description: "Edits things.",
          permissions: [PermissionIds.AdminRolesRead],
          agentScopes: ["scope.read"]
        ),
        UpdateRole.Command => new UpdateRole.Response(),
        SetRolePermissions.Command command => new SetRolePermissions.Response([.. command.PermissionIds]),
        SetRoleAgentScopes.Command command => new SetRoleAgentScopes.Response([.. command.Scopes]),
        _ => throw new InvalidOperationException($"No scripted response for {apiRequest.GetType().FullName}."),
      };
      return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>((TResponse)response);
    }
  }

  private sealed class RoleSpa(IWebServerApiService WebServerApiService) : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; } = Build(WebServerApiService);

    public void Dispose()
    {
      if (ServiceProvider is IDisposable disposable)
      {
        disposable.Dispose();
      }
    }

    private static ServiceProvider Build(IWebServerApiService webServerApiService)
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
            typeof(IAssemblyMarker).Assembly,
            typeof(TimeWarp.State.Plus.AssemblyMarker).Assembly
          ];
        }
      );
      serviceCollection.AddTimeWarpStateBlazor();
      serviceCollection.AddActionCatalog(typeof(IAssemblyMarker).Assembly);
      serviceCollection.AddTimeWarpStatePersistence();
      serviceCollection.AddAuthorizationCore(PolicyRegistration.AddPolicies);
      serviceCollection.AddScoped(_ => webServerApiService);
      return serviceCollection.BuildServiceProvider();
    }
  }
}
