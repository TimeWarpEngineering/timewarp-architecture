#region Purpose
// Run Ramani's profile constraints and check the constructor EF binds for Profile.
#endregion

namespace ProfilesModelDefinition_;

internal class Definition_Given_ProfilesModel
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Definition_Given_ProfilesModel>();

  public static Task Profiles_Should_BuildWithNoDiagnostic()
  {
    global::TimeWarp.Ramani.Classes.ClassModelDefinition classModelDefinition = TimeWarp.Architecture.Features.Profiles.ProfilesModel.Definition();

    classModelDefinition.Name.ShouldBe("profiles");
    classModelDefinition.RecordEmission.ShouldBe(global::TimeWarp.Ramani.Classes.RecordEmission.Off);
    classModelDefinition.Diagnostics.ShouldBeEmpty();
    classModelDefinition.ProfileApplications.ShouldHaveSingleItem().ProfileName.ShouldBe("TimeWarpDomain");
    classModelDefinition.Classes.Select(modelClass => modelClass.Name).ShouldBe(["Profile", "ProfileAvatar"]);
    return Task.CompletedTask;
  }

  public static Task Profile_Should_KeepPrivateConstructor()
  {
    System.Reflection.ConstructorInfo constructorInfo = typeof(Profile).GetConstructors(
      System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).ShouldHaveSingleItem();

    constructorInfo.IsPrivate.ShouldBeTrue();
    constructorInfo.GetParameters().Select(parameterInfo => parameterInfo.Name).ShouldBe(["id", "displayName", "language", "region", "theme"]);
    return Task.CompletedTask;
  }
}
