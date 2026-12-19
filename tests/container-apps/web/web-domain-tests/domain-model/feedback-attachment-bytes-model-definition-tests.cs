#region Purpose
// Exercise Ramani's runtime profile checks for the feedback payload model and its factory.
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

  public static Task Create_Should_RejectBlankKey()
  {
    Should.Throw<ArgumentException>(() => TimeWarp.Architecture.Features.Feedback.Infrastructure.FeedbackAttachmentBytes.Create("  ", [1])).ParamName.ShouldBe("storageKey");
    return Task.CompletedTask;
  }

  public static Task Create_Should_RejectNullContent()
  {
    Should.Throw<ArgumentNullException>(() => TimeWarp.Architecture.Features.Feedback.Infrastructure.FeedbackAttachmentBytes.Create("key", null!)).ParamName.ShouldBe("content");
    return Task.CompletedTask;
  }
}
