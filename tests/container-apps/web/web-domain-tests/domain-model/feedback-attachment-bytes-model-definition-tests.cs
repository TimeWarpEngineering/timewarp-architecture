#region Purpose
// Exercise Ramani's runtime profile checks for the feedback payload model.
#endregion

namespace FeedbackAttachmentBytesModelDefinition_;

internal class Definition_Given_FeedbackAttachmentBytesModel
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Definition_Given_FeedbackAttachmentBytesModel>();

  public static Task FeedbackAttachmentBytes_Should_BuildWithNoDiagnostic()
  {
    global::TimeWarp.Ramani.Classes.ClassModelDefinition classModelDefinition = TimeWarp.Architecture.Features.Feedback.Infrastructure.FeedbackAttachmentBytesModel.Definition();

    classModelDefinition.Diagnostics.ShouldBeEmpty();
    classModelDefinition.Classes.ShouldHaveSingleItem().Name.ShouldBe("FeedbackAttachmentBytes");
    return Task.CompletedTask;
  }
}
