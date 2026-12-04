#region Design
// Null: Indirection so CA1508 cannot prove the value is always null from local flow — the point of these tests is exercising the operator's actual null handling, not tautological comparisons.
#endregion

namespace TimeWarp.Architecture.Foundation.Domain.Tests;

internal sealed class Widget : Entity<Guid>
{
  public Widget(Guid id) : base(id) { }

  public Widget(Guid id, long version) : base(id, version) { }
}

internal sealed class Gadget : Entity<Guid>
{
  public Gadget(Guid id) : base(id) { }
}

internal class Equality
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Equality>();

  public static Task Same_type_and_id_are_equal()
  {
    Guid id = Guid.NewGuid();
    Widget widget = new(id);
    Widget bWidget = new(id);

    widget.Equals(bWidget).ShouldBeTrue();
    (widget == bWidget).ShouldBeTrue();
    (widget != bWidget).ShouldBeFalse();
    widget.GetHashCode().ShouldBe(bWidget.GetHashCode());
    return Task.CompletedTask;
  }

  public static Task Same_instance_is_equal()
  {
    Widget widget = new(Guid.NewGuid());
    widget.Equals(widget).ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task Different_ids_are_not_equal()
  {
    Widget widget = new(Guid.NewGuid());
    Widget bWidget = new(Guid.NewGuid());

    widget.Equals(bWidget).ShouldBeFalse();
    (widget == bWidget).ShouldBeFalse();
    (widget != bWidget).ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task Same_id_different_type_is_not_equal()
  {
    Guid id = Guid.NewGuid();
    Widget widget = new(id);
    Gadget gadget = new(id);

    widget.Equals(gadget).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Null_is_not_equal()
  {
    Widget widget = new(Guid.NewGuid());
    Widget? otherWidget = Null();

    widget.Equals(otherWidget).ShouldBeFalse();
    (widget == otherWidget).ShouldBeFalse();
    (otherWidget == widget).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Two_nulls_are_equal()
  {
    (Null() == Null()).ShouldBeTrue();
    return Task.CompletedTask;
  }

  private static Widget? Null() => null;
}

internal class VersionTests
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<VersionTests>();

  public static Task Defaults_to_zero()
  {
    Widget widget = new(Guid.NewGuid());
    widget.Version.ShouldBe(0);
    return Task.CompletedTask;
  }

  public static Task Has_no_public_setter()
  {
    PropertyInfo? propertyInfo = typeof(Widget).GetProperty(nameof(Entity<>.Version));
    propertyInfo.ShouldNotBeNull();
    (propertyInfo!.SetMethod?.IsPublic ?? false).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Rehydration_constructor_sets_version()
  {
    Widget widget = new(Guid.NewGuid(), 7);
    widget.Version.ShouldBe(7);
    return Task.CompletedTask;
  }

  public static Task Rehydration_constructor_accepts_zero()
  {
    Widget widget = new(Guid.NewGuid(), 0);
    widget.Version.ShouldBe(0);
    return Task.CompletedTask;
  }

  public static Task Rehydration_constructor_rejects_negative_version()
  {
    Should.Throw<ArgumentOutOfRangeException>(() => new Widget(Guid.NewGuid(), -1));
    return Task.CompletedTask;
  }
}

internal class IdTests
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<IdTests>();

  public static Task Is_assigned_from_constructor()
  {
    Guid id = Guid.NewGuid();
    Widget widget = new(id);
    widget.Id.ShouldBe(id);
    return Task.CompletedTask;
  }

  public static Task Has_no_public_setter()
  {
    PropertyInfo? propertyInfo = typeof(Widget).GetProperty(nameof(Entity<>.Id));
    propertyInfo.ShouldNotBeNull();
    (propertyInfo!.SetMethod?.IsPublic ?? false).ShouldBeFalse();
    return Task.CompletedTask;
  }
}
