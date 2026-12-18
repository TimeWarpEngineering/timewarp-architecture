#region Purpose
// Exercise Ramani's runtime profile checks for the non-root attachment model.
#endregion

namespace FeedbackAttachmentsModelDefinition_;

internal class Definition_Given_FeedbackAttachmentsModel
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Definition_Given_FeedbackAttachmentsModel>();

  public static Task FeedbackAttachments_Should_BuildWithNoDiagnostic()
  {
    global::TimeWarp.Ramani.Classes.ClassModelDefinition classModelDefinition = TimeWarp.Architecture.Features.Feedback.FeedbackAttachmentsModel.Definition();

    classModelDefinition.Diagnostics.ShouldBeEmpty();
    classModelDefinition.Classes.ShouldHaveSingleItem().Name.ShouldBe("FeedbackAttachment");
    return Task.CompletedTask;
  }
}
