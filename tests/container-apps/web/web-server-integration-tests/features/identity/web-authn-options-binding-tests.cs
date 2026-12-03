#region Purpose
// AddFluentValidatedOptions binds configuration by the
// options TYPE NAME ("WebAuthnOptions") absent a [ConfigurationKey] attribute — a JSON section
// literally named "WebAuthn" never binds and is silently ignored. This test fails if that
// regresses, because the test appsettings.json's WebAuthnOptions:RpName value differs from
// WebAuthnOptions's C# property-initializer default ("TimeWarp Architecture"), so a
// defaults-mask-the-bug scenario cannot recur undetected.
// Also pins the AllowedRpIds binder APPEND semantics, and the hermetic test host's
// removal of developer user secrets.
#endregion

#region Design
// AllowedRpIds append pin: WebAuthnOptions initializes AllowedRpIds to ["localhost"]
// in C#, and the test appsettings.json adds ["webauthn-second.test"]. The Microsoft configuration
// binder APPENDS onto a pre-initialized List<T> rather than replacing it, so the effective value is
// ["localhost","webauthn-second.test"]. This test locks that behavior: if a framework change flipped
// the binder to replace, the assertion for "localhost" being present would fail — which matters
// because the whole zero-config default (localhost still works after a user secret adds a share host)
// rests on append.
// Hermeticity pin: WebApplicationHost strips every user-secrets JsonConfigurationSource
// (Path == "secrets.json"). The assertion below confirms no bound configuration source path ends with
// secrets.json, so a developer's machine-local WebAuthnOptions secret can never leak into a test host.
#endregion

namespace WebAuthnOptionsBinding_;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

internal class Returns_
{

  private static HostGraph? Graph;
  private static WebTestServerApplication Web => Graph!.Web!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Returns_>();

  public static async Task SetupOnce()
  {
#if(api)
    Graph = await HostGraphFactory.CreateWebWithApiAsync();
#else
    Graph = await HostGraphFactory.CreateWebAsync();
#endif
  }

  public static async Task CleanUpOnce()
  {
    if (Graph is not null)
    {
      await Graph.DisposeAsync();
      Graph = null;
    }
  }

  public static Task ConfiguredValue_Given_AppSettings_Overrides_The_CSharp_Default()

  {
    IOptions<WebAuthnOptions> options =
      Web.WebApplicationHost.ServiceProvider.GetRequiredService<IOptions<WebAuthnOptions>>();

    options.Value.RpName.ShouldBe("Integration Test RP");

    options.Value.AllowedRpIds.ShouldBe(new[] { "localhost", "webauthn-second.test" });

    return Task.CompletedTask;

  }

  public static Task NoUserSecrets_Source_Given_HermeticHost()

  {
    IConfigurationRoot configurationRoot =
      (IConfigurationRoot)Web.WebApplicationHost.Configuration;

    foreach (IConfigurationProvider provider in configurationRoot.Providers)
    {
      if (provider is JsonConfigurationProvider jsonProvider)
      {
        jsonProvider.Source.Path.ShouldNotEndWith("secrets.json");
      }
    }

    return Task.CompletedTask;

  }

}
