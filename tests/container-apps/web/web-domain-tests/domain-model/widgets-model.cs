#region Purpose
// Throwaway class model for the domain and EF mapping generators (task 585): one aggregate with
// every first-cut profile feature. It is not a product slice and not Role.
#endregion

#region Design
// Two uses, one file. web-domain-tests compiles it and runs Definition(), which applies the profile
// at run time (CM013 to CM017). timewarp-architecture-sourcegenerator-tests reads this file's text
// into an in-memory compilation, runs both generators, and compares the output with the goldens
// under its goldens/domain-model folder.
// Coverage: «AggregateRoot» with Table and Schema; «Id» of a [TypedId] type; a string with
// MaxLength; an optional string with a column name; a decimal with precision and scale; a model
// enumeration; a derived attribute; a value object with one MaxLength column (MaxLength constant,
// NonBlank) owned with an explicit table and field; a value object with two attributes owned with
// default table and field and a hand-written navigation read (NavigationRead.Custom).
// WidgetId is a string to Ramani. The generator test declares it as a [TypedId] in a referenced
// assembly, as web-ids does for the slices.
// Ramani types are fully qualified: web-domain-tests has no global using for Ramani, because its
// Profile would sit next to the Profiles slice's types. The holder is internal (the model file
// compiles into two assemblies in a slice), and its namespace is under DomainProfile's, so the
// profile needs no using.
#endregion

namespace TimeWarp.Architecture.DomainModel.Widgets;

internal static class WidgetsModel
{
  public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
    global::TimeWarp.Ramani.Classes.ClassModel.Named("widgets")
      .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
      .ApplyProfile<DomainProfile>()
      .Enumeration("WidgetFinish", static enumerationBuilder => enumerationBuilder.Literal("Matte").Literal("Gloss"))
      .Class("Widget", static widgetClassBuilder => widgetClassBuilder
        .Apply(new DomainProfile.AggregateRoot(Table: "widgets", Schema: "catalog"))
        .Attribute("Id", "WidgetId", static attributeBuilder => attributeBuilder.Apply(new DomainProfile.Id()))
        .Attribute("Name", "string", static nameAttributeBuilder => nameAttributeBuilder.Apply(new DomainProfile.Column(MaxLength: 80)))
        .Attribute("Notes", "string", "0..1", static notesAttributeBuilder => notesAttributeBuilder.Apply(new DomainProfile.Column(Name: "notes_text")))
        .Attribute("Price", "decimal", static priceAttributeBuilder => priceAttributeBuilder.Apply(new DomainProfile.Column(Precision: 12, Scale: 2)))
        .Attribute("Finish", "WidgetFinish")
        .Attribute("IsDiscontinued", "bool", static flagAttributeBuilder => flagAttributeBuilder.Derived()))
      .Class("WidgetTag", static tagClassBuilder => tagClassBuilder
        .Apply(new DomainProfile.ValueObject())
        .Attribute("Label", "string", static labelAttributeBuilder => labelAttributeBuilder.Apply(new DomainProfile.Column(MaxLength: 32, NonBlank: true))))
      .Class("WidgetPart", static partClassBuilder => partClassBuilder
        .Apply(new DomainProfile.ValueObject())
        .Attribute("Code", "string", static codeAttributeBuilder => codeAttributeBuilder.Apply(new DomainProfile.Column(MaxLength: 16, NonBlank: true)))
        .Attribute("Quantity", "int"))
      .Composition
      (
        "Widget", "Tags", "0..*",
        "WidgetTag", "Widget", "1",
        wholeEnd: static associationEndBuilder => associationEndBuilder.Apply(new DomainProfile.Owned(Table: "widget_tags", Field: "TagList")),
        partEnd: static associationEndBuilder => associationEndBuilder.NonNavigable()
      )
      .Composition
      (
        "Widget", "Parts", "0..*",
        "WidgetPart", "Widget", "1",
        wholeEnd: static associationEndBuilder => associationEndBuilder.Apply(new DomainProfile.Owned(NavigationRead: DomainProfile.NavigationRead.Custom)),
        partEnd: static associationEndBuilder => associationEndBuilder.NonNavigable()
      )
      .Build();
}
