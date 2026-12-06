#region Purpose
// Round-trip tests for the identity feature contract GetCurrentSession_Response: the wire shape where serialization can actually diverge.
#endregion

namespace IdentityContracts_;

internal class GetCurrentSession_Response_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<GetCurrentSession_Response_Should>();

  public static Task SerializeAndDeserialize_Authenticated()
  {
    GetCurrentSession.Response response = new(
      isAuthenticated: true,
      PrincipalId.New(),
      roleIds: [RoleIds.AdministratorRoleId],
      permissions: [PermissionIds.AdminAccess, PermissionIds.ProfileRead]);

    GetCurrentSession.Response parsedResponse = ContractSerialization.RoundTrip(response);

    parsedResponse.IsAuthenticated.ShouldBeTrue();
    parsedResponse.PrincipalId.ShouldBe(response.PrincipalId);
    parsedResponse.RoleIds.ShouldBe(response.RoleIds);
    parsedResponse.Permissions.ShouldBe(response.Permissions);
    parsedResponse.AccountFingerprint.ShouldBe(PrincipalFingerprint.Compute(response.PrincipalId!.Value));
    parsedResponse.AccountFingerprint.ShouldBe(response.AccountFingerprint);
    return Task.CompletedTask;
  }

  public static Task SerializeAndDeserialize_Unauthenticated()
  {
    GetCurrentSession.Response response = new(isAuthenticated: false, principalId: null);

    GetCurrentSession.Response parsedResponse = ContractSerialization.RoundTrip(response);

    parsedResponse.IsAuthenticated.ShouldBeFalse();
    parsedResponse.PrincipalId.ShouldBeNull();
    parsedResponse.AccountFingerprint.ShouldBeNull();
    parsedResponse.RoleIds.ShouldBeEmpty();
    parsedResponse.Permissions.ShouldBeEmpty();
    return Task.CompletedTask;
  }
}
