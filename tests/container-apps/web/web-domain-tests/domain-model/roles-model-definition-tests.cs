#region Purpose
// The Roles class model builds at run time with the TimeWarp domain profile applied.
#endregion

#region Design
// Task 586 (task 580 Decision 6, "model builds"). Definition() runs Ramani's DefinitionValidator and
// the profile rules (CM013 to CM017, including ExactlyOneId), which the generators cannot run at
// compile time. RolesModel is internal to web-domain; this suite reads it through InternalsVisibleTo
// and references TimeWarp.Ramani.Classes normally, so the chain runs here while web-domain takes
// Ramani compile-only.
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
    return Task.CompletedTask;
  }
}
