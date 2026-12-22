#region Purpose
// The invariants guard runs the nested validator, caches it, and fails closed when the aggregate or
// the validator is missing.
#endregion

#region Design
// WidgetWithWrongTypeValidator: Nested validator targets a DIFFERENT type than the containing aggregate — must be treated the same as "no validator", not accidentally matched.
// WidgetBaseWithValidator: Base declares the private validator; the subclass declares none of its own. Discovery must walk BaseType and find it (IValidator<in T> contravariance makes a validator for the base assignable to IValidator<Derived>) — this is also the proxy-compatible shape (EF dynamic proxies subclass non-sealed entities the same way).
// WidgetWithCtorlessValidator: there is no parameterless constructor. Activator.CreateInstance
// fails, and Wraps_constructor_failure_as_MissingInvariantsValidatorException requires the guard
// to wrap that failure rather than let the reflection exception surface.
// WidgetWithTwoValidators: two qualifying nested validators. The analyzers flag that shape at
// build time. Prefers_the_private_candidate_when_multiple_nested_validators_qualify checks
// best-effort selection of the private one. A blank name fails the private rule while a present
// nickname would satisfy the public rule, so the named property shows which validator ran.
#endregion

namespace DomainInvariantsGuard_;

internal sealed class WidgetWithValidator
{
  public WidgetWithValidator(string name)
  {
    Name = name;
  }

  public string Name { get; set; }

  private sealed class Invariants : AbstractValidator<WidgetWithValidator>
  {
    public Invariants()
    {
      RuleFor(widgetWithValidator => widgetWithValidator.Name).NotEmpty();
    }
  }
}

internal sealed class WidgetWithoutValidator
{
  public string Name { get; set; } = "ok";
}

internal sealed class OtherAggregate
{
  public string Name { get; set; } = "ok";
}

internal sealed class WidgetWithWrongTypeValidator
{
  public string Name { get; set; } = "ok";

  private sealed class Invariants : AbstractValidator<OtherAggregate>
  {
    public Invariants()
    {
      RuleFor(otherAggregate => otherAggregate.Name).NotEmpty();
    }
  }
}

internal sealed class WidgetWithCtorlessValidator
{
  public string Name { get; set; } = "ok";

  private sealed class Invariants : AbstractValidator<WidgetWithCtorlessValidator>
  {
    public Invariants(string _)
    {
    }
  }
}

internal class WidgetBaseWithValidator
{
  public WidgetBaseWithValidator(string name)
  {
    Name = name;
  }

  public string Name { get; set; }

  private sealed class Invariants : AbstractValidator<WidgetBaseWithValidator>
  {
    public Invariants()
    {
      RuleFor(widgetBaseWithValidator => widgetBaseWithValidator.Name).NotEmpty();
    }
  }
}

internal sealed class WidgetSubclassWithoutOwnValidator : WidgetBaseWithValidator
{
  public WidgetSubclassWithoutOwnValidator(string name) : base(name)
  {
  }
}

internal sealed class WidgetWithTwoValidators
{
  public WidgetWithTwoValidators(string name, string nickname)
  {
    Name = name;
    Nickname = nickname;
  }

  public string Name { get; set; }
  public string Nickname { get; set; }

  internal sealed class PublicInvariants : AbstractValidator<WidgetWithTwoValidators>
  {
    public PublicInvariants()
    {
      RuleFor(widgetWithTwoValidators => widgetWithTwoValidators.Nickname).NotEmpty();
    }
  }

  private sealed class Invariants : AbstractValidator<WidgetWithTwoValidators>
  {
    public Invariants()
    {
      RuleFor(widgetWithTwoValidators => widgetWithTwoValidators.Name).NotEmpty();
    }
  }
}

internal class EnsureValid_Single
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<EnsureValid_Single>();

  public static Task Passes_when_valid()
  {
    WidgetWithValidator widgetWithValidator = new("ok");
    Should.NotThrow(() => DomainInvariantsGuard.EnsureValid(widgetWithValidator));
    return Task.CompletedTask;
  }

  public static Task Throws_DomainInvariantViolationException_with_failed_rule_visible()
  {
    WidgetWithValidator widgetWithValidator = new("");

    DomainInvariantViolationException domainInvariantViolationException =
      Should.Throw<DomainInvariantViolationException>(() => DomainInvariantsGuard.EnsureValid(widgetWithValidator));

    domainInvariantViolationException.AggregateType.ShouldBe(typeof(WidgetWithValidator));
    domainInvariantViolationException.FailedRules.ShouldNotBeEmpty();
    return Task.CompletedTask;
  }

  public static Task Throws_MissingInvariantsValidatorException_when_no_nested_validator()
  {
    WidgetWithoutValidator widgetWithoutValidator = new();

    MissingInvariantsValidatorException missingInvariantsValidatorException =
      Should.Throw<MissingInvariantsValidatorException>(() => DomainInvariantsGuard.EnsureValid(widgetWithoutValidator));

    missingInvariantsValidatorException.AggregateType.ShouldBe(typeof(WidgetWithoutValidator));
    return Task.CompletedTask;
  }

  public static Task Rejects_null_aggregate()
  {
    Should.Throw<ArgumentNullException>(() => DomainInvariantsGuard.EnsureValid((object)null!));
    return Task.CompletedTask;
  }

  public static Task Throws_MissingInvariantsValidatorException_when_nested_validator_targets_a_different_type()
  {
    WidgetWithWrongTypeValidator widgetWithWrongTypeValidator = new();
    Should.Throw<MissingInvariantsValidatorException>(() => DomainInvariantsGuard.EnsureValid(widgetWithWrongTypeValidator));
    return Task.CompletedTask;
  }

  public static Task Wraps_constructor_failure_as_MissingInvariantsValidatorException()
  {
    WidgetWithCtorlessValidator widgetWithCtorlessValidator = new();

    MissingInvariantsValidatorException missingInvariantsValidatorException =
      Should.Throw<MissingInvariantsValidatorException>(() => DomainInvariantsGuard.EnsureValid(widgetWithCtorlessValidator));

    missingInvariantsValidatorException.AggregateType.ShouldBe(typeof(WidgetWithCtorlessValidator));
    missingInvariantsValidatorException.InnerException.ShouldNotBeNull();
    return Task.CompletedTask;
  }
}

internal class EnsureValid_Many
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<EnsureValid_Many>();

  public static Task Validates_every_item()
  {
    WidgetWithValidator[] widgets = [new("a"), new("b")];
    Should.NotThrow(() => DomainInvariantsGuard.EnsureValid(widgets));
    return Task.CompletedTask;
  }

  public static Task Throws_when_any_item_is_invalid()
  {
    WidgetWithValidator[] widgets = [new("a"), new("")];
    Should.Throw<DomainInvariantViolationException>(() => DomainInvariantsGuard.EnsureValid(widgets));
    return Task.CompletedTask;
  }

  public static Task Rejects_null_collection()
  {
    Should.Throw<ArgumentNullException>(() => DomainInvariantsGuard.EnsureValid(null!));
    return Task.CompletedTask;
  }
}

internal class Discovery
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Discovery>();

  public static Task Finds_and_caches_the_private_nested_validator_across_repeated_calls()
  {
    Should.NotThrow(() => DomainInvariantsGuard.EnsureValid(new WidgetWithValidator("first")));
    Should.NotThrow(() => DomainInvariantsGuard.EnsureValid(new WidgetWithValidator("second")));
    Should.Throw<DomainInvariantViolationException>(() => DomainInvariantsGuard.EnsureValid(new WidgetWithValidator("")));
    return Task.CompletedTask;
  }

  public static Task Finds_a_validator_declared_on_a_base_type()
  {
    WidgetSubclassWithoutOwnValidator widgetSubclassWithoutOwnValidator = new("ok");
    Should.NotThrow(() => DomainInvariantsGuard.EnsureValid(widgetSubclassWithoutOwnValidator));
    return Task.CompletedTask;
  }

  public static Task Runs_the_base_type_validator_against_the_subclass_instance()
  {
    WidgetSubclassWithoutOwnValidator widgetSubclassWithoutOwnValidator = new("");
    Should.Throw<DomainInvariantViolationException>(() => DomainInvariantsGuard.EnsureValid(widgetSubclassWithoutOwnValidator));
    return Task.CompletedTask;
  }

  public static Task Prefers_the_private_candidate_when_multiple_nested_validators_qualify()
  {
    WidgetWithTwoValidators widgetWithTwoValidators = new(name: "", nickname: "present");

    DomainInvariantViolationException domainInvariantViolationException =
      Should.Throw<DomainInvariantViolationException>(() => DomainInvariantsGuard.EnsureValid(widgetWithTwoValidators));

    domainInvariantViolationException.FailedRules.Any(rule => rule.Contains("Name", StringComparison.Ordinal)).ShouldBeTrue();
    return Task.CompletedTask;
  }
}
