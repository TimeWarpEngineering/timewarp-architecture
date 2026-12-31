#region Purpose
// Hand-written behavior for the generated teaching Container aggregate.
#endregion

#region Design
// The generator owns the structure and the private constructor. Create is the only way to build a
// Container. The nested Invariants validator is private so assembly scanning does not register it as
// a request validator. These types are test fixtures, not a product slice.
#endregion

namespace TimeWarp.Architecture.DomainModel.Folders.Domain;

public sealed partial class Container
{
  public static Container Create(ContainerId containerId, string name)
  {
    if (containerId.IsEmpty)
    {
      throw new ArgumentException("ContainerId must be non-empty.", nameof(containerId));
    }

    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    return new Container(containerId, name);
  }

  private sealed class Invariants : AbstractValidator<Container>
  {
    public Invariants()
    {
      RuleFor(container => container.Name).NotEmpty();
    }
  }
}
