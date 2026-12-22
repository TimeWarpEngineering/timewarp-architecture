#region Purpose
// Check the feedback model at runtime and keep activity creation behind the internal factories.
#endregion

namespace FeedbackItemsModelDefinition_;

internal class Definition_Given_FeedbackItemsModel
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Definition_Given_FeedbackItemsModel>();

  public static Task FeedbackItems_Should_BuildWithNoDiagnostic()
  {
    global::TimeWarp.Ramani.Classes.ClassModelDefinition classModelDefinition = TimeWarp.Architecture.Features.Feedback.FeedbackItemsModel.Definition();

    classModelDefinition.Diagnostics.ShouldBeEmpty();
    classModelDefinition.Classes.Select(modelClass => modelClass.Name).ShouldBe(["FeedbackItem", "FeedbackActivity"], ignoreOrder: true);
    return Task.CompletedTask;
  }

  public static Task FeedbackActivity_Should_KeepConstructorsPrivate()
  {
    typeof(TimeWarp.Architecture.Features.Feedback.Domain.FeedbackActivity)
      .GetConstructors(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
      .ShouldAllBe(constructorInfo => constructorInfo.IsPrivate);
    return Task.CompletedTask;
  }
}
