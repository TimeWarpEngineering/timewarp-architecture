#region Purpose
// Exercise Ramani's runtime profile checks for both host-owned principal joins.
#endregion

namespace PrincipalGrantModelDefinition_;

internal class Definition_Given_PrincipalGrantModels
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Definition_Given_PrincipalGrantModels>();

  public static Task Principal_grants_build_without_diagnostics()
  {
    global::TimeWarp.Ramani.Classes.ClassModelDefinition roleClassModelDefinition =
      TimeWarp.Architecture.Features.PrincipalRoleAssignmentsModel.Definition();
    global::TimeWarp.Ramani.Classes.ClassModelDefinition scopeClassModelDefinition =
      TimeWarp.Architecture.Authorization.PrincipalAgentScopeGrantsModel.Definition();

    roleClassModelDefinition.Diagnostics.ShouldBeEmpty();
    roleClassModelDefinition.Classes.ShouldHaveSingleItem().Name.ShouldBe("PrincipalRoleAssignment");
    scopeClassModelDefinition.Diagnostics.ShouldBeEmpty();
    scopeClassModelDefinition.Classes.ShouldHaveSingleItem().Name.ShouldBe("PrincipalAgentScopeGrant");
    return Task.CompletedTask;
  }
}
