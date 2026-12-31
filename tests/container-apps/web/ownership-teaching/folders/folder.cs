#region Purpose
// Exercise generated recursive ownership through the aggregate factory and save-time validator.
#endregion

namespace TimeWarp.Architecture.DomainModel.Folders.Domain;

public sealed partial class Folder
{
  public static Folder Create(FolderId folderId, ContainerId? containerId, FolderId? parentFolderId)
  {
    if (folderId.IsEmpty)
    {
      throw new ArgumentException("FolderId must be non-empty.", nameof(folderId));
    }

    return new Folder(folderId, containerId, parentFolderId);
  }

  private sealed class Invariants : AbstractValidator<Folder>
  {
    public Invariants()
    {
      RuleFor(folder => folder.Id).NotEmpty();
      RuleFor(folder => folder).Must(folder => folder.ContainerId.HasValue != folder.ParentId.HasValue);
    }
  }
}
