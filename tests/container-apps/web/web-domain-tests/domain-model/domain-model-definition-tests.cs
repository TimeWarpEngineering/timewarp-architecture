#region Purpose
// The throwaway class models build at run time with the TimeWarp domain profile applied, and the
// profile's ExactlyOneId constraint reports CM017.
#endregion

#region Design
// Task 585. Definition() runs Ramani's DefinitionValidator and the profile rules (CM013 to CM017),
// which the generators cannot run at compile time. This suite references TimeWarp.Ramani.Classes
// normally, while web-domain takes it compile-only, and reads DomainProfile through web-domain's
// InternalsVisibleTo. TwoIdsModel is a local holder that breaks ExactlyOneId on purpose.
#endregion

namespace DomainModelDefinition_;

internal class Definition_Given_ThrowawayModels
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Definition_Given_ThrowawayModels>();

  public static Task Widgets_Should_BuildWithNoDiagnostic()
  {
    global::TimeWarp.Ramani.Classes.ClassModelDefinition classModelDefinition = TimeWarp.Architecture.DomainModel.Widgets.WidgetsModel.Definition();

    classModelDefinition.Name.ShouldBe("widgets");
    classModelDefinition.RecordEmission.ShouldBe(global::TimeWarp.Ramani.Classes.RecordEmission.Off);
    classModelDefinition.Diagnostics.ShouldBeEmpty();
    classModelDefinition.ProfileApplications.ShouldHaveSingleItem().ProfileName.ShouldBe("TimeWarpDomain");
    classModelDefinition.Classes.Select(modelClass => modelClass.Name).ShouldBe(["Widget", "WidgetTag", "WidgetPart"]);
    classModelDefinition.Associations.Count.ShouldBe(2);
    return Task.CompletedTask;
  }

  public static Task Gadgets_Should_BuildWithNoDiagnostic()
  {
    global::TimeWarp.Ramani.Classes.ClassModelDefinition classModelDefinition = TimeWarp.Architecture.DomainModel.Widgets.GadgetsModel.Definition();

    classModelDefinition.Name.ShouldBe("gadgets");
    classModelDefinition.Diagnostics.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task EntityWithTwoIds_Should_FailExactlyOneId()
  {
    global::TimeWarp.Ramani.Classes.ClassModelDefinition classModelDefinition = TwoIdsModel.Definition();

    global::TimeWarp.Ramani.Classes.ConformanceDiagnostic conformanceDiagnostic = classModelDefinition.Diagnostics.ShouldHaveSingleItem();
    conformanceDiagnostic.Id.ShouldBe("CM017");
    conformanceDiagnostic.Message.ShouldContain("ExactlyOneId");
    return Task.CompletedTask;
  }

  private static class TwoIdsModel
  {
    public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
      global::TimeWarp.Ramani.Classes.ClassModel.Named("two-ids")
        .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
        .ApplyProfile<TimeWarp.Architecture.DomainModel.DomainProfile>()
        .Class("Sprocket", static sprocketClassBuilder => sprocketClassBuilder
          .Apply(new TimeWarp.Architecture.DomainModel.DomainProfile.AggregateRoot())
          .Attribute("Id", "SprocketId", static attributeBuilder => attributeBuilder.Apply(new TimeWarp.Architecture.DomainModel.DomainProfile.Id()))
          .Attribute("OtherId", "SprocketId", static attributeBuilder => attributeBuilder.Apply(new TimeWarp.Architecture.DomainModel.DomainProfile.Id())))
        .Build();
  }
}
