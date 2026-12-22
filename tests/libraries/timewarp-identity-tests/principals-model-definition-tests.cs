#region Purpose
// Run Ramani's profile constraints and check the constructor EF binds for Principal.
#endregion

namespace PrincipalsModelDefinition_;

internal class Definition_Given_PrincipalsModel
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Definition_Given_PrincipalsModel>();

  public static Task Principals_Should_BuildWithNoDiagnostic()
  {
    global::TimeWarp.Ramani.Classes.ClassModelDefinition classModelDefinition = PrincipalsModel.Definition();

    classModelDefinition.Name.ShouldBe("principals");
    classModelDefinition.RecordEmission.ShouldBe(global::TimeWarp.Ramani.Classes.RecordEmission.Off);
    classModelDefinition.Diagnostics.ShouldBeEmpty();
    classModelDefinition.ProfileApplications.ShouldHaveSingleItem().ProfileName.ShouldBe("TimeWarpDomain");
    classModelDefinition.Classes.Select(modelClass => modelClass.Name).ShouldBe(["Principal"]);
    return Task.CompletedTask;
  }

  public static Task Principal_Should_KeepPrivateConstructor()
  {
    System.Reflection.ConstructorInfo constructorInfo = typeof(Principal).GetConstructors(
      System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).ShouldHaveSingleItem();

    constructorInfo.IsPrivate.ShouldBeTrue();
    constructorInfo.GetParameters().Select(parameterInfo => parameterInfo.Name).ShouldBe(["id", "principalKind", "trustTier", "isQuarantined", "createdAt", "displayName", "mergedIntoPrincipalId", "version"]);
    return Task.CompletedTask;
  }
}
