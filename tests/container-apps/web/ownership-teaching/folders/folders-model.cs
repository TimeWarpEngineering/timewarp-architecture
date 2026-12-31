#region Purpose
// One optional application container and one optional recursive parent form an exclusive pair.
#endregion

namespace TimeWarp.Architecture.DomainModel.Folders;

internal static class FoldersModel
{
  public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
    global::TimeWarp.Ramani.Classes.ClassModel.Named("Folders")
      .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
      .ApplyProfile<DomainProfile>()
      .Class("Container", static containerClassBuilder => containerClassBuilder
        .Apply(new DomainProfile.AggregateRoot())
        .Apply(new DomainProfile.ApplicationRoot())
        .Attribute("Id", "ContainerId", static attributeBuilder => attributeBuilder.Apply(new DomainProfile.Id()))
        .Attribute("Name", "string"))
      .Class("Folder", static folderClassBuilder => folderClassBuilder
        .Apply(new DomainProfile.AggregateRoot())
        .Attribute("Id", "FolderId", static attributeBuilder => attributeBuilder.Apply(new DomainProfile.Id())))
      .Aggregation(
        "Container", "Folders", "0..*", "Folder", "Container", "0..1",
        wholeEnd: static associationEndBuilder => associationEndBuilder.NonNavigable(),
        partEnd: static associationEndBuilder => associationEndBuilder.NonNavigable())
      .Aggregation(
        "Folder", "Children", "0..*", "Folder", "Parent", "0..1",
        wholeEnd: static associationEndBuilder => associationEndBuilder.NonNavigable(),
        partEnd: static associationEndBuilder => associationEndBuilder.NonNavigable())
      .Build();
}
