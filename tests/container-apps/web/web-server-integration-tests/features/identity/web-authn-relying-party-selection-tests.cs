#region Purpose
// Host-free tests for WebAuthnRelyingPartySelection.Select: per-request RP-ID
// selection from the request host against the allowlist, fail-closed, canonical casing.
#endregion

namespace WebAuthnRelyingPartySelection_;

using TimeWarp.Architecture.Features.Identity.Application;
using TimeWarp.Identity;

internal class Select_Should
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Select_Should>();

  public static Task Return_Canonical_Allowlist_Entry_Given_Case_Insensitive_Match()

  {
    var options = new WebAuthnOptions
    {
      AllowedRpIds = ["localhost", "WebAuthn-Second.Test"],
      RpName = "Test RP",
      AllowedOrigins = ["https://webauthn-second.test"]
    };

    OneOf<WebAuthnRelyingParty, SharedProblemDetails> result = WebAuthnRelyingPartySelection.Select("webauthn-second.test", options);

    result.IsT0.ShouldBeTrue();
    result.AsT0.Id.ShouldBe("WebAuthn-Second.Test");
    result.AsT0.Name.ShouldBe("Test RP");
    result.AsT0.Origins.ShouldBe(new[] { "https://webauthn-second.test" });

    return Task.CompletedTask;

  }

  public static Task Return_Problem_Given_Null_Host()

  {
    var options = new WebAuthnOptions { AllowedRpIds = ["localhost"] };

    OneOf<WebAuthnRelyingParty, SharedProblemDetails> result = WebAuthnRelyingPartySelection.Select(null, options);

    result.IsT1.ShouldBeTrue();
    result.AsT1.Status.ShouldBe(400);
    result.AsT1.Title.ShouldBe("Host not allowed");

    return Task.CompletedTask;

  }

  public static Task Return_Problem_Given_Unlisted_Host()

  {
    var options = new WebAuthnOptions { AllowedRpIds = ["localhost"] };

    OneOf<WebAuthnRelyingParty, SharedProblemDetails> result = WebAuthnRelyingPartySelection.Select("not-allowed.example", options);

    result.IsT1.ShouldBeTrue();
    result.AsT1.Status.ShouldBe(400);
    result.AsT1.Detail!.ShouldNotContain("not-allowed.example");

    return Task.CompletedTask;

  }

}
