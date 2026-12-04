#region Purpose
// Host-free validator tests for WebAuthnOptions.AllowedRpIds: entries must be bare
// DNS host names, and the list must be non-empty.
#endregion

namespace WebAuthnOptionsValidator_;

internal class Validate_Should
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Validate_Should>();

  public static Task Be_Valid_Given_Dns_Entries()

  {
    var webAuthnOptions = new WebAuthnOptions { AllowedRpIds = ["localhost", "arch.timewarp.work"] };

    ValidationResult validationResult = new WebAuthnOptionsValidator().Validate(webAuthnOptions);

    validationResult.IsValid.ShouldBeTrue();

    return Task.CompletedTask;

  }

  public static Task Have_Error_Given_Empty_List()

  {
    var webAuthnOptions = new WebAuthnOptions { AllowedRpIds = [] };

    new WebAuthnOptionsValidator().Validate(webAuthnOptions).IsValid.ShouldBeFalse();

    return Task.CompletedTask;

  }

  public static Task Have_Error_Given_Scheme_Prefixed_Entry()

  {
    var webAuthnOptions = new WebAuthnOptions { AllowedRpIds = ["https://arch.timewarp.work"] };

    new WebAuthnOptionsValidator().Validate(webAuthnOptions).IsValid.ShouldBeFalse();

    return Task.CompletedTask;

  }

  public static Task Have_Error_Given_Port_Suffixed_Entry()

  {
    var webAuthnOptions = new WebAuthnOptions { AllowedRpIds = ["arch.timewarp.work:443"] };

    new WebAuthnOptionsValidator().Validate(webAuthnOptions).IsValid.ShouldBeFalse();

    return Task.CompletedTask;

  }

  public static Task Have_Error_Given_Path_In_Entry()

  {
    var webAuthnOptions = new WebAuthnOptions { AllowedRpIds = ["arch.timewarp.work/passkeys"] };

    new WebAuthnOptionsValidator().Validate(webAuthnOptions).IsValid.ShouldBeFalse();

    return Task.CompletedTask;

  }

  public static Task Have_Error_Given_Empty_Entry()

  {
    var webAuthnOptions = new WebAuthnOptions { AllowedRpIds = ["localhost", ""] };

    new WebAuthnOptionsValidator().Validate(webAuthnOptions).IsValid.ShouldBeFalse();

    return Task.CompletedTask;

  }

  public static Task Have_Error_Given_Ip_Literal_Entry()

  {
    var webAuthnOptions = new WebAuthnOptions { AllowedRpIds = ["127.0.0.1"] };

    new WebAuthnOptionsValidator().Validate(webAuthnOptions).IsValid.ShouldBeFalse();

    return Task.CompletedTask;

  }

}
