#region Purpose
// Exercise Ramani's runtime profile checks for the protected secret row model.
#endregion

namespace ProtectedSecretsModelDefinition_;

internal class Definition_Given_ProtectedSecretsModel
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Definition_Given_ProtectedSecretsModel>();

  public static Task ProtectedSecrets_Should_BuildWithNoDiagnostic()
  {
    global::TimeWarp.Ramani.Classes.ClassModelDefinition classModelDefinition = TimeWarp.Architecture.Secrets.ProtectedSecretsModel.Definition();

    classModelDefinition.Diagnostics.ShouldBeEmpty();
    classModelDefinition.Classes.ShouldHaveSingleItem().Name.ShouldBe("ProtectedSecret");
    return Task.CompletedTask;
  }
}
