#region Purpose
// End-to-end tests for the roles read/update/delete endpoints: real host, real pipeline,
// query-string auth for GET/DELETE, 404 problem details for missing ids, and the list Search.
#endregion

namespace RolesEndpoints_;

using CreateRole = TimeWarp.Architecture.Features.Admin.Roles.CreateRole;
using DeleteRole = TimeWarp.Architecture.Features.Admin.Roles.DeleteRole;
using GetRole = TimeWarp.Architecture.Features.Admin.Roles.GetRole;
using GetRoles = TimeWarp.Architecture.Features.Admin.Roles.GetRoles;
using UpdateRole = TimeWarp.Architecture.Features.Admin.Roles.UpdateRole;

internal class GetRoles_Returns
{

  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<GetRoles_Returns>();

  public static async Task SetupOnce()
  {
#if(api)
    HostGraph = await HostGraphFactory.CreateWebWithApiAsync();
#else
    HostGraph = await HostGraphFactory.CreateWebAsync();
#endif
  }

  public static async Task CleanUpOnce()
  {
    if (HostGraph is not null)
    {
      await HostGraph.DisposeAsync();
      HostGraph = null;
    }
  }

  public static async Task Seeded_Roles()
  {
    var query = new GetRoles.Query();

    OneOf<GetRoles.Response, SharedProblemDetails> result = await WebTestServerApplication.Send(query);

    result.Switch
    (
      response =>
      {
        response.TotalCount.ShouldBeGreaterThanOrEqualTo(2);
        response.Items.ShouldContain(dto => dto.RoleId.Value == RoleIds.Administrator);
      },
      problemDetails => problemDetails.ShouldBeNull("GetRoles returned SharedProblemDetails.")
    );
  }

  public static async Task Roles_Matching_Search()
  {
    var query = new GetRoles.Query { Search = " ADMIN " };

    OneOf<GetRoles.Response, SharedProblemDetails> result = await WebTestServerApplication.Send(query);

    result.Switch
    (
      response =>
      {
        response.Items.ShouldNotBeEmpty();
        response.Items.ShouldAllBe(dto => dto.Name.Contains("admin", StringComparison.OrdinalIgnoreCase));
        response.Items.ShouldContain(dto => dto.RoleId.Value == RoleIds.Administrator);
        response.Items.ShouldNotContain(dto => dto.RoleId.Value == RoleIds.Member);
      },
      problemDetails => problemDetails.ShouldBeNull("GetRoles returned SharedProblemDetails.")
    );
  }

}

internal class GetRole_Returns
{

  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<GetRole_Returns>();

  public static async Task SetupOnce()
  {
#if(api)
    HostGraph = await HostGraphFactory.CreateWebWithApiAsync();
#else
    HostGraph = await HostGraphFactory.CreateWebAsync();
#endif
  }

  public static async Task CleanUpOnce()
  {
    if (HostGraph is not null)
    {
      await HostGraph.DisposeAsync();
      HostGraph = null;
    }
  }

  public static async Task Role_Given_Known_Id()
  {
    var query = new GetRole.Query { RoleId = RoleId.From(RoleIds.Administrator) };

    OneOf<GetRole.Response, SharedProblemDetails> result = await WebTestServerApplication.Send(query);

    result.Switch
    (
      response =>
      {
        response.RoleId.Value.ShouldBe(RoleIds.Administrator);
        response.Name.ShouldBe(nameof(RoleIds.Administrator));
      },
      problemDetails => problemDetails.ShouldBeNull("GetRole returned SharedProblemDetails for a known id.")
    );
  }

  public static async Task NotFound_Given_Unknown_Id()
  {
    var query = new GetRole.Query { RoleId = RoleId.New() };

    OneOf<GetRole.Response, SharedProblemDetails> result = await WebTestServerApplication.Send(query);

    result.Switch
    (
      response => response.ShouldBeNull("GetRole returned a Response for an unknown id."),
      problemDetails => problemDetails.Status.ShouldBe(404)
    );
  }

}

internal class UpdateThenDelete_Roundtrip
{

  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<UpdateThenDelete_Roundtrip>();

  public static async Task SetupOnce()
  {
#if(api)
    HostGraph = await HostGraphFactory.CreateWebWithApiAsync();
#else
    HostGraph = await HostGraphFactory.CreateWebAsync();
#endif
  }

  public static async Task CleanUpOnce()
  {
    if (HostGraph is not null)
    {
      await HostGraph.DisposeAsync();
      HostGraph = null;
    }
  }

  public static async Task Create_Update_Get_Delete()
  {
    var createCommand = new CreateRole.Command { Name = "Courier", Description = "Delivers things." };
    OneOf<CreateRole.Response, SharedProblemDetails> created = await WebTestServerApplication.Send(createCommand);
    Guid roleId = created.AsT0.RoleId.Value;

    var updateCommand = new UpdateRole.Command { RoleId = RoleId.From(roleId), Name = "Courier", Description = "Delivers things faster." };
    OneOf<UpdateRole.Response, SharedProblemDetails> updated = await WebTestServerApplication.Send(updateCommand);
    updated.IsT0.ShouldBeTrue("UpdateRole returned SharedProblemDetails.");

    OneOf<GetRole.Response, SharedProblemDetails> fetched =
      await WebTestServerApplication.Send(new GetRole.Query { RoleId = RoleId.From(roleId) });
    fetched.AsT0.Description.ShouldBe("Delivers things faster.");

    OneOf<DeleteRole.Response, SharedProblemDetails> deleted =
      await WebTestServerApplication.Send(new DeleteRole.Command { RoleId = RoleId.From(roleId) });
    deleted.IsT0.ShouldBeTrue("DeleteRole returned SharedProblemDetails.");

    OneOf<GetRole.Response, SharedProblemDetails> afterDelete =
      await WebTestServerApplication.Send(new GetRole.Query { RoleId = RoleId.From(roleId) });
    afterDelete.IsT1.ShouldBeTrue("Deleted role still resolves.");
    afterDelete.AsT1.Status.ShouldBe(404);
  }

  public static async Task Conflict_Given_Product_Role()
  {
    foreach (Guid roleId in RoleIds.All)
    {
      OneOf<DeleteRole.Response, SharedProblemDetails> deleted =
        await WebTestServerApplication.Send(new DeleteRole.Command { RoleId = RoleId.From(roleId) });
      deleted.IsT1.ShouldBeTrue($"DeleteRole returned a Response for product role '{roleId}'.");
      deleted.AsT1.Status.ShouldBe(409);

      OneOf<GetRole.Response, SharedProblemDetails> fetched =
        await WebTestServerApplication.Send(new GetRole.Query { RoleId = RoleId.From(roleId) });
      fetched.IsT0.ShouldBeTrue($"Product role '{roleId}' no longer resolves after a refused delete.");
    }
  }

}
