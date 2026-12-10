#region Purpose
// Pins the rebrand smoke's line scan: the agent identity CLI's ~/.config/timewarp/ key path is
// allowed, and a bare timewarp in the same text still fails.
#endregion

#region Design
// Task 593. The timewarp-identity agent skill names ~/.config/timewarp/agent-identity/default.pem,
// the identity CLI's own default key file. The allow pattern covers only the .config/timewarp/
// path prefix, so the second case keeps a bare timewarp a hit.
#endregion

namespace TemplateSmokeBrandSurfaces_;

internal class BrandMarkLines_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<BrandMarkLines_Given_>();

  public static Task IdentityCliKeyPath_Should_Pass()
  {
    const string text =
      "# timewarp-identity\n"
      + "Without `--key-file`, commands use `~/.config/timewarp/agent-identity/default.pem`.\n";

    TemplateSmokeBrandSurfaces.BrandMarkLines(text, tokensFile: false).ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task BareTimewarpBesideKeyPath_Should_Fail()
  {
    const string text =
      "Without `--key-file`, commands use `~/.config/timewarp/agent-identity/default.pem`.\n"
      + "Welcome to timewarp.\n"
      + "See ~/.config/timewarp/agent-identity/ or the timewarp site.\n";

    TemplateSmokeBrandSurfaces.BrandMarkLines(text, tokensFile: false).ShouldBe([2, 3]);
    return Task.CompletedTask;
  }
}
