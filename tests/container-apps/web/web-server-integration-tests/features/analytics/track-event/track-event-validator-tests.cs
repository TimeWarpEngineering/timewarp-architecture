#region Purpose
// Track-event validator accepts a named event and rejects an empty name.
#endregion

namespace TrackEventRequestValidator_;

using static TimeWarp.Architecture.Features.Analytics.TrackEvent;

internal class Validate_Should
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Validate_Should>();

  public static Task Be_Valid()

  {
    var command = new Command
    {
      EventName = "SomeEvent"
    };

    ValidationResult validationResult = new Validator().TestValidate(command);

    validationResult.IsValid.ShouldBeTrue();

    return Task.CompletedTask;

  }

  public static Task Have_error_when_EventName_is_empty()

  {
    TestValidationResult<Command> testValidationResult =
      new Validator().TestValidate(new Command { EventName = "" });

    testValidationResult.ShouldHaveValidationErrorFor(command => command.EventName);

    return Task.CompletedTask;

  }

}
