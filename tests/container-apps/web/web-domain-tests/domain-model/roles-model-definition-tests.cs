#region Purpose
// The Roles class model builds at run time with the TimeWarp domain profile applied.
#endregion

#region Design
// Task 586 (task 580 Decision 6, "model builds"). Definition() runs Ramani's DefinitionValidator and
// the profile rules (CM013 to CM017, including ExactlyOneId), which the generators cannot run at
// compile time. RolesModel is internal to web-domain; this suite reads it through InternalsVisibleTo
// and references TimeWarp.Ramani.Classes normally, so the chain runs here while web-domain takes
// Ramani compile-only. Task 596: Role's four untyped operations are on the model; SetPermissions
// and SetAgentScopes are string with multiplicity 0..*.
#endregion

namespace RolesModelDefinition_;

internal class Definition_Given_RolesModel
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Definition_Given_RolesModel>();

  public static Task Roles_Should_BuildWithNoDiagnostic()
  {
    global::TimeWarp.Ramani.Classes.ClassModelDefinition classModelDefinition = TimeWarp.Architecture.Features.Admin.Roles.RolesModel.Definition();

    classModelDefinition.Name.ShouldBe("roles");
    classModelDefinition.RecordEmission.ShouldBe(global::TimeWarp.Ramani.Classes.RecordEmission.Off);
    classModelDefinition.Diagnostics.ShouldBeEmpty();
    classModelDefinition.ProfileApplications.ShouldHaveSingleItem().ProfileName.ShouldBe("TimeWarpDomain");
    classModelDefinition.Classes.Select(modelClass => modelClass.Name).ShouldBe(["Role", "PermissionGrant", "AgentScopeGrant"]);
    classModelDefinition.Associations.Count.ShouldBe(2);
    global::TimeWarp.Ramani.Classes.Uml.ModelClass roleModelClass = classModelDefinition.Classes.Single(static modelClass => modelClass.Name == "Role");
    roleModelClass.Operations.Select(static modelOperation => modelOperation.Name)
      .ShouldBe(["UpdateDetails", "SetPermissions", "SetAgentScopes", "EnsureRemovable"]);
    roleModelClass.Operations[0].Parameters.Select(static operationParameter => operationParameter.Name + ":" + operationParameter.TypeName + "[" + operationParameter.Multiplicity + "]")
      .ShouldBe(["name:string[1]", "description:string[1]"]);
    global::TimeWarp.Ramani.Classes.Uml.OperationParameter permissionIdsOperationParameter = roleModelClass.Operations[1].Parameters.ShouldHaveSingleItem();
    permissionIdsOperationParameter.Name.ShouldBe("permissionIds");
    permissionIdsOperationParameter.TypeName.ShouldBe("string");
    permissionIdsOperationParameter.Multiplicity.ShouldBe("0..*");
    global::TimeWarp.Ramani.Classes.Uml.OperationParameter scopesOperationParameter = roleModelClass.Operations[2].Parameters.ShouldHaveSingleItem();
    scopesOperationParameter.Name.ShouldBe("scopes");
    scopesOperationParameter.TypeName.ShouldBe("string");
    scopesOperationParameter.Multiplicity.ShouldBe("0..*");
    roleModelClass.Operations[3].Parameters.ShouldBeEmpty();
    return Task.CompletedTask;
  }
}
