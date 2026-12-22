#region Purpose
// Second throwaway class model (task 585): proves two models in one compilation are both generated.
#endregion

#region Design
// Ramani keys a chain by its containing type (typeKey), so a second holder type is a second model,
// not a CM011 duplicate. The generator test compiles this file with widgets-model.cs and expects
// Gadget's code beside Widget's. Smallest valid aggregate: «AggregateRoot» with defaults and an «Id».
#endregion

namespace TimeWarp.Architecture.DomainModel.Widgets;

internal static class GadgetsModel
{
  public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
    global::TimeWarp.Ramani.Classes.ClassModel.Named("gadgets")
      .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
      .ApplyProfile<DomainProfile>()
      .Class("Gadget", static gadgetClassBuilder => gadgetClassBuilder
        .Apply(new DomainProfile.AggregateRoot())
        .Attribute("Id", "GadgetId", static attributeBuilder => attributeBuilder.Apply(new DomainProfile.Id()))
        .Attribute("Label", "string"))
      .Build();
}
