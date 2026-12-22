#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:package Microsoft.Extensions.DependencyInjection
#:package Microsoft.AspNetCore.Authorization
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Host-free coverage that AddPermissionClaimPolicies registers every PermissionIds entry and
// IAuthorizationService succeeds only when the principal carries the matching claim.
#endregion

#region Design
// ClaimType_Must_Match_PermissionIds_ClaimType: Wrong claim type, right value — must not authorize.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Authorization
{

  using TimeWarp.Architecture.Features;

  using System.Security.Claims;
  using System.Threading.Tasks;
  using Microsoft.AspNetCore.Authorization;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.Logging;
  using Microsoft.Extensions.Logging.Abstractions;
  using Shouldly;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Contracts")]
  internal class PermissionClaimPolicies_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<PermissionClaimPolicies_Given_>();

    public static Task Registry_Should_Register_Every_PermissionId()
    {
      AuthorizationOptions authorizationOptions = new();
      PermissionPolicyRegistration.AddPermissionClaimPolicies(authorizationOptions);

      foreach (string permissionId in PermissionIds.All)
      {
        authorizationOptions.GetPolicy(permissionId).ShouldNotBeNull(
          $"Expected SPA claim policy for '{permissionId}'.");
      }

      PermissionPolicyRegistration.AllPermissionPolicyNames.ShouldBe(PermissionIds.All);
      return Task.CompletedTask;
    }

    public static Task Server_PermissionRequirement_Policies_Should_Not_Be_Claim_Based()
    {
      AuthorizationOptions authorizationOptions = new();
      PermissionPolicyRegistration.AddPermissionPolicies(authorizationOptions);

      AuthorizationPolicy? authorizationPolicy = authorizationOptions.GetPolicy(PermissionIds.AdminRolesRead);
      authorizationPolicy.ShouldNotBeNull();
      authorizationPolicy.Requirements.ShouldContain(authorizationRequirement => authorizationRequirement is PermissionRequirement);
      authorizationPolicy.Requirements.ShouldNotContain(authorizationRequirement => authorizationRequirement.GetType().Name.Contains("Claims", StringComparison.Ordinal));
      return Task.CompletedTask;
    }

    public static async Task Principal_With_Permission_Claim_Should_Succeed()
    {
      IAuthorizationService authzAuthorizationService = CreateClaimAuthorizationService();
      ClaimsPrincipal userClaimsPrincipal = PrincipalWithPermissions(PermissionIds.AdminRolesRead);

      AuthorizationResult authorizationResult = await authzAuthorizationService.AuthorizeAsync(userClaimsPrincipal, resource: null, PermissionIds.AdminRolesRead);

      authorizationResult.Succeeded.ShouldBeTrue();
    }

    public static async Task Principal_Without_Permission_Claim_Should_Fail()
    {
      IAuthorizationService authzAuthorizationService = CreateClaimAuthorizationService();
      ClaimsPrincipal userClaimsPrincipal = PrincipalWithPermissions(PermissionIds.ProfileRead);

      AuthorizationResult authorizationResult = await authzAuthorizationService.AuthorizeAsync(userClaimsPrincipal, resource: null, PermissionIds.AdminRolesRead);

      authorizationResult.Succeeded.ShouldBeFalse();
    }

    public static async Task SelfService_Composition_Should_Not_Grant_Admin()
    {
      IAuthorizationService authzAuthorizationService = CreateClaimAuthorizationService();
      ClaimsPrincipal memberClaimsPrincipal = PrincipalWithPermissions(
        PermissionIds.ProfileRead,
        PermissionIds.SettingsRead);

      (await authzAuthorizationService.AuthorizeAsync(memberClaimsPrincipal, resource: null, PermissionIds.ProfileRead))
        .Succeeded.ShouldBeTrue();
      (await authzAuthorizationService.AuthorizeAsync(memberClaimsPrincipal, resource: null, PermissionIds.SettingsRead))
        .Succeeded.ShouldBeTrue();
      (await authzAuthorizationService.AuthorizeAsync(memberClaimsPrincipal, resource: null, PermissionIds.AdminAccess))
        .Succeeded.ShouldBeFalse();
      (await authzAuthorizationService.AuthorizeAsync(memberClaimsPrincipal, resource: null, PermissionIds.DeveloperAccess))
        .Succeeded.ShouldBeFalse();
    }

    public static async Task ClaimType_Must_Match_PermissionIds_ClaimType()
    {
      IAuthorizationService authzAuthorizationService = CreateClaimAuthorizationService();
      ClaimsIdentity claimsIdentity = new("test");
      claimsIdentity.AddClaim(new Claim(ClaimTypes.Role, PermissionIds.AdminAccess));
      ClaimsPrincipal userClaimsPrincipal = new(claimsIdentity);

      AuthorizationResult authorizationResult = await authzAuthorizationService.AuthorizeAsync(userClaimsPrincipal, resource: null, PermissionIds.AdminAccess);

      authorizationResult.Succeeded.ShouldBeFalse();
    }

    private static IAuthorizationService CreateClaimAuthorizationService()
    {
      ServiceCollection serviceCollection = new();
      serviceCollection.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
      serviceCollection.AddSingleton(typeof(ILogger<>), typeof(Logger<>));
      serviceCollection.AddAuthorizationCore(PermissionPolicyRegistration.AddPermissionClaimPolicies);
      return serviceCollection.BuildServiceProvider().GetRequiredService<IAuthorizationService>();
    }

    private static ClaimsPrincipal PrincipalWithPermissions(params string[] permissionIds)
    {
      ClaimsIdentity claimsIdentity = new("test");
      foreach (string permissionId in permissionIds)
      {
        claimsIdentity.AddClaim(new Claim(PermissionIds.ClaimType, permissionId));
      }

      return new ClaimsPrincipal(claimsIdentity);
    }
  }
}
