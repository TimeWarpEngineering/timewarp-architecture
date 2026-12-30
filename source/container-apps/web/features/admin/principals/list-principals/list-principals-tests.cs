#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:include ../../../../platform/authorization/caller-permission-check-fakes-tests.cs
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0005;IDE0007;IDE0008

#region Purpose
// Jaribu runfile: ListPrincipals Response/DTO round-trip through ContractSerializationDefaults,
// the Query validator and query string, and the handler over in-memory stores with the real
// PermissionEvaluator: PII gating (null display name and email without admin.profiles.read, 403
// for search or profile sorts), search by name or email, each sort column both ways, and the
// endpoint policy plus the Administrator-only seed. HTTP 401/403 proofs live in
// web-server-integration-tests (principals-authorization-*-tests).
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Admin.Principals
{

  using TimeWarp.Architecture.Features.Admin.Roles.Application;
  using TimeWarp.Architecture.Features.Admin.Roles.Domain;
  using System.Reflection;
  using System.Text.Json;
  using System.Threading.Tasks;
  using Microsoft.Extensions.Options;
  using Shouldly;
  using TimeWarp.Architecture.Abstractions;
  using TimeWarp.Architecture.Authorization;
  using TimeWarp.Architecture.Features;
  using TimeWarp.Architecture.Features.Profiles.Application;
  using TimeWarp.Architecture.Features.Profiles.Domain;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using ListHandler = TimeWarp.Architecture.Features.Admin.Principals.Application.ListPrincipals.Handler;
  using DomainProfile = TimeWarp.Architecture.Features.Profiles.Domain.Profile;

  [TestTag("Contracts")]
  internal class ListPrincipalsResponse_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<ListPrincipalsResponse_Given_>();

    public static Task ValidSummary_Should_RoundTripThroughJson()
    {
      var principalId = PrincipalId.From(Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"));
      var principalSummaryDto = new ListPrincipals.PrincipalSummaryDto(
        principalId,
        PrincipalKind.Human,
        TrustTier.Keyed,
        isActive: true,
        isLocked: false,
        roleIds: [RoleIds.MemberRoleId, RoleIds.AdministratorRoleId]);

      ListPrincipals.Response response = new(1, [principalSummaryDto]);

      string json = JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      ListPrincipals.Response? parsedResponse =
        JsonSerializer.Deserialize<ListPrincipals.Response>(json, ContractSerializationDefaults.JsonSerializerOptions);

      parsedResponse.ShouldNotBeNull();
      parsedResponse.TotalCount.ShouldBe(1);
      parsedResponse.Items.Length.ShouldBe(1);
      parsedResponse.Items[0].PrincipalId.ShouldBe(principalId);
      parsedResponse.Items[0].PrincipalKind.ShouldBe(PrincipalKind.Human);
      parsedResponse.Items[0].RoleIds.ShouldBe([RoleIds.MemberRoleId, RoleIds.AdministratorRoleId]);
      return Task.CompletedTask;
    }

    public static Task MockFactory_Should_ReturnSeededRows()
    {
      ListPrincipals.Response response = ListPrincipals.GetMockResponseFactory()(new ListPrincipals.Query());
      response.TotalCount.ShouldBe(2);
      response.Items.Length.ShouldBe(2);
      return Task.CompletedTask;
    }
    public static Task Dto_Should_CarryProfileFieldsThroughJson()
    {
      var principalSummaryDto = new ListPrincipals.PrincipalSummaryDto(
        PrincipalId.New(),
        PrincipalKind.Human,
        TrustTier.Keyed,
        isActive: true,
        isLocked: false,
        roleIds: [RoleIds.MemberRoleId],
        displayName: "Ada",
        email: "ada@example.com");
      string json = JsonSerializer.Serialize(new ListPrincipals.Response(1, [principalSummaryDto]), ContractSerializationDefaults.JsonSerializerOptions);
      ListPrincipals.Response parsedResponse = JsonSerializer
        .Deserialize<ListPrincipals.Response>(json, ContractSerializationDefaults.JsonSerializerOptions)
        .ShouldNotBeNull();
      parsedResponse.Items[0].DisplayName.ShouldBe("Ada");
      parsedResponse.Items[0].Email.ShouldBe("ada@example.com");
      return Task.CompletedTask;
    }

    public static Task Validator_Should_RejectUndefinedSortAndLongSearch()
    {
      ListPrincipals.Validator validator = new();
      validator.Validate(new ListPrincipals.Query()).IsValid.ShouldBeTrue();
      validator.Validate(new ListPrincipals.Query { SortByPrincipalListSortColumn = (PrincipalListSortColumn)99 }).IsValid.ShouldBeFalse();
      validator.Validate(new ListPrincipals.Query { Search = new string('x', 254) }).IsValid.ShouldBeTrue();
      validator.Validate(new ListPrincipals.Query { Search = new string('x', 255) }).IsValid.ShouldBeFalse();
      return Task.CompletedTask;
    }

    public static Task Query_Should_CarrySearchAndSortInTheQueryString()
    {
      string route = new ListPrincipals.Query
      {
        Search = " ada ",
        SortByPrincipalListSortColumn = PrincipalListSortColumn.Email,
        SortDescending = true,
      }.GetRouteWithQueryString();
      route.ShouldStartWith("api/admin/principals?");
      route.ShouldContain("Search=ada");
      route.ShouldContain("SortByPrincipalListSortColumn=Email");
      route.ShouldContain("SortDescending=true");
      return Task.CompletedTask;
    }

    public static Task Contract_Should_RequireAdminPrincipalsRead()
    {
      Attribute attribute = typeof(ListPrincipals).GetCustomAttributes()
        .Single(attribute => attribute.GetType().Name == "EndpointAuthorizeAttribute");
      ((string?)attribute.GetType().GetProperty("Policy")!.GetValue(attribute)).ShouldBe(PermissionIds.AdminPrincipalsRead);
      return Task.CompletedTask;
    }

    public static Task Seed_Should_GrantProfilesReadToAdministratorOnly()
    {
      PermissionIds.All.ShouldContain(PermissionIds.AdminProfilesRead);
      RolePermissionSeed.AdminPermissions.ShouldContain(PermissionIds.AdminProfilesRead);
      RolePermissionSeed.DefaultGrants[RoleIds.AdministratorRoleId].ShouldContain(PermissionIds.AdminProfilesRead);
      RolePermissionSeed.DefaultGrants[RoleIds.MemberRoleId].ShouldNotContain(PermissionIds.AdminProfilesRead);
      RolePermissionSeed.DefaultGrants[RoleIds.DeveloperRoleId].ShouldNotContain(PermissionIds.AdminProfilesRead);
      RolePermissionSeed.DefaultGrants[RoleIds.OperatorRoleId].ShouldNotContain(PermissionIds.AdminProfilesRead);
      return Task.CompletedTask;
    }
  }

  [TestTag("Handler")]
  internal class ListPrincipalsHandler_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<ListPrincipalsHandler_Given_>();

    public static async Task MergedPrincipal_Should_ShowOnlyTheFinalAccountAndGateItsName()
    {
      foreach (bool grant in new[] { true, false })
      {
        ListWorld listWorld = new(grantProfilesRead: grant);
        Principal firstPrincipal = await listWorld.AddAsync(PrincipalKind.Human);
        Principal middlePrincipal = await listWorld.AddAsync(PrincipalKind.Human);
        Principal finalPrincipal = await listWorld.AddHumanAsync("Grace", "grace@example.com");
        await listWorld.InMemoryPrincipalStore.MergePrincipalAsync(firstPrincipal.Id, middlePrincipal.Id);
        await listWorld.InMemoryPrincipalStore.MergePrincipalAsync(middlePrincipal.Id, finalPrincipal.Id);

        ListPrincipals.PrincipalSummaryDto[] items = (await listWorld.ListAsync(new ListPrincipals.Query())).Items;
        ListPrincipals.PrincipalSummaryDto originalPrincipalSummaryDto = items.Single(principalSummaryDto => principalSummaryDto.PrincipalId == firstPrincipal.Id);
        items.Single(principalSummaryDto => principalSummaryDto.PrincipalId == finalPrincipal.Id).SurvivingAccount.ShouldBeNull();
        originalPrincipalSummaryDto.PrincipalId.ShouldBe(firstPrincipal.Id);
        string generated = ProfilePreferenceDefaults.Generate(firstPrincipal.Id);
        originalPrincipalSummaryDto.DisplayName.ShouldBe(grant ? generated : null);
        if (grant) (await listWorld.IdsAsync(new ListPrincipals.Query { Search = generated })).ShouldContain(firstPrincipal.Id.Value);
        originalPrincipalSummaryDto.SurvivingAccount.ShouldBe(new SurvivingAccount(finalPrincipal.Id, grant ? "Grace" : null));
      }
    }

    public static async Task Admin_Should_SeeNamesForAgentsAndProfilelessRows()
    {
      ListWorld listWorld = new();
      Principal adaPrincipal = await listWorld.AddHumanAsync("Ada Lovelace", "ada@example.com");
      Principal agentPrincipal = await listWorld.AddAsync(PrincipalKind.Agent);
      Principal noProfilePrincipal = await listWorld.AddAsync(PrincipalKind.Human);

      ListPrincipals.Response response = await listWorld.ListAsync(new ListPrincipals.Query());

      response.Items.Select(principalSummaryDto => principalSummaryDto.PrincipalId.Value).ShouldContain(agentPrincipal.Id.Value);
      Row(response, adaPrincipal).DisplayName.ShouldBe("Ada Lovelace");
      Row(response, adaPrincipal).Email.ShouldBe("ada@example.com");
      Row(response, agentPrincipal).DisplayName.ShouldBe(ProfilePreferenceDefaults.Generate(agentPrincipal.Id));
      Row(response, agentPrincipal).Email.ShouldBeNull();
      Row(response, noProfilePrincipal).DisplayName.ShouldBe(ProfilePreferenceDefaults.Generate(noProfilePrincipal.Id));
    }

    public static async Task CallerWithoutProfilesRead_Should_GetRowsWithoutPii()
    {
      ListWorld listWorld = new(grantProfilesRead: false);
      Principal adaPrincipal = await listWorld.AddHumanAsync("Ada Lovelace", "ada@example.com");

      ListPrincipals.Response response = await listWorld.ListAsync(new ListPrincipals.Query());

      response.Items.Length.ShouldBe(2, "the caller row plus Ada: listing itself is still allowed");
      Row(response, adaPrincipal).DisplayName.ShouldBeNull();
      Row(response, adaPrincipal).Email.ShouldBeNull();
      response.Items.ShouldAllBe(principalSummaryDto => principalSummaryDto.DisplayName == null && principalSummaryDto.Email == null);
    }

    public static async Task AnonymousCaller_Should_GetRowsWithoutPii()
    {
      ListWorld listWorld = new(isAnonymous: true);
      await listWorld.AddHumanAsync("Ada Lovelace", "ada@example.com");

      ListPrincipals.Response response = await listWorld.ListAsync(new ListPrincipals.Query());

      response.Items.ShouldAllBe(principalSummaryDto => principalSummaryDto.DisplayName == null && principalSummaryDto.Email == null);
    }

    public static async Task Search_Should_MatchNameOrEmailIgnoringCase()
    {
      ListWorld listWorld = new();
      Principal adaPrincipal = await listWorld.AddHumanAsync("Ada Lovelace", "ada@example.com");
      Principal gracePrincipal = await listWorld.AddHumanAsync("Grace Hopper", "navy@example.com");
      await listWorld.AddAsync(PrincipalKind.Agent);

      (await listWorld.IdsAsync(new ListPrincipals.Query { Search = "LOVELACE" })).ShouldBe([adaPrincipal.Id.Value]);
      (await listWorld.IdsAsync(new ListPrincipals.Query { Search = "NAVY@" })).ShouldBe([gracePrincipal.Id.Value]);
      (await listWorld.IdsAsync(new ListPrincipals.Query { Search = "  hopper " })).ShouldBe([gracePrincipal.Id.Value]);
      (await listWorld.IdsAsync(new ListPrincipals.Query { Search = "@example.com" })).ShouldBe([adaPrincipal.Id.Value, gracePrincipal.Id.Value]);
      (await listWorld.IdsAsync(new ListPrincipals.Query { Search = "nobody" })).ShouldBeEmpty();
      (await listWorld.ListAsync(new ListPrincipals.Query { Search = "   " })).Items.Length.ShouldBe(4);
    }

    public static async Task SearchOrProfileSort_WithoutProfilesRead_Should_Be403()
    {
      ListWorld listWorld = new(grantProfilesRead: false);
      await listWorld.AddHumanAsync("Ada Lovelace", "ada@example.com");

      foreach (ListPrincipals.Query query in new[]
      {
        new ListPrincipals.Query { Search = "ada" },
        new ListPrincipals.Query { SortByPrincipalListSortColumn = PrincipalListSortColumn.DisplayName },
        new ListPrincipals.Query { SortByPrincipalListSortColumn = PrincipalListSortColumn.Email, SortDescending = true },
      })
      {
        SharedProblemDetails sharedProblemDetails = (await listWorld.HandleAsync(query)).AsT1;
        sharedProblemDetails.Status.ShouldBe(403);
        sharedProblemDetails.Title.ShouldBe("Profile access required");
      }

      (await listWorld.HandleAsync(new ListPrincipals.Query { SortByPrincipalListSortColumn = PrincipalListSortColumn.Kind })).IsT0.ShouldBeTrue();
      (await listWorld.HandleAsync(new ListPrincipals.Query { SortByPrincipalListSortColumn = PrincipalListSortColumn.CreatedAt, SortDescending = true })).IsT0.ShouldBeTrue();
    }

    public static async Task Sort_Should_OrderEachColumnBothWaysWithNullsLast()
    {
      ListWorld listWorld = new();
      Principal bobPrincipal = await listWorld.AddHumanAsync("bob", "zed@example.com");
      Principal agentPrincipal = await listWorld.AddAsync(PrincipalKind.Agent);
      Principal alicePrincipal = await listWorld.AddHumanAsync("Alice", "amy@example.com");
      Principal noProfilePrincipal = await listWorld.AddAsync(PrincipalKind.Human);
      Guid caller = listWorld.CallerPrincipalId!.Value.Value;
      Guid b = bobPrincipal.Id.Value, g = agentPrincipal.Id.Value, a = alicePrincipal.Id.Value, n = noProfilePrincipal.Id.Value;

      (await listWorld.IdsAsync(new ListPrincipals.Query())).ShouldBe([caller, b, g, a, n]);
      (await listWorld.IdsAsync(new ListPrincipals.Query { SortDescending = true })).ShouldBe([n, a, g, b, caller]);
      ListPrincipals.PrincipalSummaryDto[] rows = (await listWorld.ListAsync(new ListPrincipals.Query())).Items;
      foreach (bool descending in new[] { false, true })
      {
        System.Linq.IOrderedEnumerable<ListPrincipals.PrincipalSummaryDto> ordered = descending ? rows.OrderByDescending(principalSummaryDto => principalSummaryDto.DisplayName, StringComparer.OrdinalIgnoreCase)
          : rows.OrderBy(principalSummaryDto => principalSummaryDto.DisplayName, StringComparer.OrdinalIgnoreCase);
        (await listWorld.IdsAsync(new ListPrincipals.Query { SortByPrincipalListSortColumn = PrincipalListSortColumn.DisplayName, SortDescending = descending }))
          .ShouldBe(ordered.Select(principalSummaryDto => principalSummaryDto.PrincipalId.Value).ToArray());
      }

      (await listWorld.IdsAsync(new ListPrincipals.Query { SortByPrincipalListSortColumn = PrincipalListSortColumn.Email })).ShouldBe([a, b, caller, g, n]);
      (await listWorld.IdsAsync(new ListPrincipals.Query { SortByPrincipalListSortColumn = PrincipalListSortColumn.Email, SortDescending = true }))
        .ShouldBe([b, a, caller, g, n]);
      (await listWorld.IdsAsync(new ListPrincipals.Query { SortByPrincipalListSortColumn = PrincipalListSortColumn.Kind })).ShouldBe([g, caller, b, a, n]);
      (await listWorld.IdsAsync(new ListPrincipals.Query { SortByPrincipalListSortColumn = PrincipalListSortColumn.Kind, SortDescending = true }))
        .ShouldBe([caller, b, a, n, g]);
    }

    private static ListPrincipals.PrincipalSummaryDto Row(ListPrincipals.Response response, Principal principal) =>
      response.Items.Single(principalSummaryDto => principalSummaryDto.PrincipalId.Value == principal.Id.Value);
  }

  internal sealed class ListWorld
  {
    public InMemoryPrincipalStore InMemoryPrincipalStore { get; } = new();
    private readonly InMemoryProfileStore InMemoryProfileStore = new();
    private readonly ListWorldCaller CallerAccessorListWorldCaller;
    private readonly ListHandler Handler;

    public ListWorld(bool grantProfilesRead = true, bool isAnonymous = false)
    {
      PrincipalId? callerPrincipalId = isAnonymous ? null : PrincipalId.New();
      CallerPrincipalId = callerPrincipalId;
      CallerAccessorListWorldCaller = new ListWorldCaller(callerPrincipalId);
      InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
      InMemoryRoleStore roleAggregatesInMemoryRoleStore = new();
      InMemoryRolePermissionStore inMemoryRolePermissionStore = new(roleAggregatesInMemoryRoleStore);
      if (callerPrincipalId is { } callerIdPrincipalId)
      {
        inMemoryPrincipalRoleStore.SetRoleIdsAsync(callerIdPrincipalId, [RoleIds.AdministratorRoleId]).GetAwaiter().GetResult();
        InMemoryPrincipalStore.AddPrincipalAsync(Principal.Create(PrincipalKind.Human, callerIdPrincipalId)).GetAwaiter().GetResult();
      }

      if (!grantProfilesRead)
      {
        Role administratorRole = roleAggregatesInMemoryRoleStore.FindAsync(RoleIds.AdministratorRoleId).GetAwaiter().GetResult()!;
        administratorRole.SetPermissions(
          RolePermissionSeed.DefaultGrants[RoleIds.AdministratorRoleId].Where(static id => id != PermissionIds.AdminProfilesRead));
        roleAggregatesInMemoryRoleStore.UpdateAsync(administratorRole).GetAwaiter().GetResult();
      }

      EffectiveRolesResolver effectiveRolesResolver = new(
        inMemoryPrincipalRoleStore,
        Options.Create(new BootstrapAdministratorOptions { BootstrapAdministratorPrincipalIds = [] }),
        InMemoryPrincipalStore);
      PermissionEvaluator permissionEvaluator = new(effectiveRolesResolver, inMemoryRolePermissionStore, new NoAgentScopes());
      Handler = new ListHandler(
        InMemoryPrincipalStore,
        effectiveRolesResolver,
        CallerPermissionCheckFactory.Create(CallerAccessorListWorldCaller, permissionEvaluator, new NoAgentScopes()),
        new ProfileDirectory(InMemoryProfileStore));
    }

    public PrincipalId? CallerPrincipalId { get; }

    public async Task<Principal> AddAsync(PrincipalKind principalKind)
    {
      await Task.Delay(3);
      Principal principal = Principal.Create(principalKind);
      await InMemoryPrincipalStore.AddPrincipalAsync(principal);
      return principal;
    }

    public async Task<Principal> AddHumanAsync(string displayName, string email)
    {
      Principal principal = await AddAsync(PrincipalKind.Human);
      DomainProfile profile = DomainProfile.Create(ProfileId.From(principal.Id.Value), displayName, "en-US", "US", "system");
      profile.SetEmail(email);
      await InMemoryProfileStore.AddAsync(profile);
      return principal;
    }

    public async Task<OneOf.OneOf<ListPrincipals.Response, SharedProblemDetails>> HandleAsync(ListPrincipals.Query query) =>
      await Handler.Handle(query, CancellationToken.None);

    public async Task<ListPrincipals.Response> ListAsync(ListPrincipals.Query query) =>
      (await HandleAsync(query)).AsT0;

    public async Task<Guid[]> IdsAsync(ListPrincipals.Query query) =>
      [.. (await ListAsync(query)).Items.Select(principalSummaryDto => principalSummaryDto.PrincipalId.Value)];

    private sealed class ListWorldCaller : ICurrentPrincipalAccessor
    {
      private readonly PrincipalId? PrincipalId;

      public ListWorldCaller(PrincipalId? principalId) => PrincipalId = principalId;

      public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
        Task.FromResult(PrincipalId);
    }

    private sealed class NoAgentScopes : IAgentPermissionScopeSource
    {
      public IReadOnlyList<string>? GetHeldScopesFor(PrincipalId principalId) => null;
    }
  }
}
