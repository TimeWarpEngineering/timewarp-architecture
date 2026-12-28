#region Purpose
// AddFluentValidatedOptions binds configuration by the
// options TYPE NAME ("WebAuthnOptions") absent a [ConfigurationKey] attribute — a JSON section
// literally named "WebAuthn" never binds and is silently ignored. This test fails if that
// regresses, because the test appsettings.web-server.test.json's WebAuthnOptions:RpName value differs from
// WebAuthnOptions's C# property-initializer default ("TimeWarp Architecture"), so a
// defaults-mask-the-bug scenario cannot recur undetected.
// Also pins the AllowedRpIds binder APPEND semantics, and the hermetic test host's
// removal of developer user secrets.
#endregion

#region Design
// AllowedRpIds append pin: WebAuthnOptions initializes AllowedRpIds to ["localhost"]
// in C#, and the test appsettings.web-server.test.json adds ["webauthn-second.test"]. The Microsoft configuration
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

internal class Returns_
{

  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Returns_>();

  public static async Task SetupOnce()
  {
#if(api)
    HostGraph = await HostGraphFactory.CreateWebWithApiAsync();
#else
    HostGraph = await HostGraphFactory.CreateWebAsync();
#endif
  }

  public static async Task CleanUpOnce()
  {
    if (HostGraph is not null)
    {
      await HostGraph.DisposeAsync();
      HostGraph = null;
    }
  }

  public static Task ConfiguredValue_Given_AppSettings_Overrides_The_CSharp_Default()

  {
    IOptions<WebAuthnOptions> options =
      WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IOptions<WebAuthnOptions>>();

    options.Value.RpName.ShouldBe("Integration Test RP");

    options.Value.AllowedRpIds.ShouldBe(new[] { "localhost", "webauthn-second.test" });

    return Task.CompletedTask;

  }

  public static Task Test_Settings_Should_Precede_Environment_Variables()
  {
    IConfigurationRoot configurationRoot =
      (IConfigurationRoot)WebTestServerApplication.WebApplicationHost.Configuration;
    configurationRoot.Providers
      .SkipWhile(configurationProvider => configurationProvider is not JsonConfigurationProvider jsonConfigurationProvider
        || jsonConfigurationProvider.Source.Path != "appsettings.web-server.test.json")
      .OfType<Microsoft.Extensions.Configuration.EnvironmentVariables.EnvironmentVariablesConfigurationProvider>()
      .ShouldNotBeEmpty();
    return Task.CompletedTask;
  }

  public static Task NoUserSecrets_Source_Given_HermeticHost()

  {
    IConfigurationRoot configurationRoot =
      (IConfigurationRoot)WebTestServerApplication.WebApplicationHost.Configuration;

    foreach (IConfigurationProvider configurationProvider in configurationRoot.Providers)
    {
      if (configurationProvider is JsonConfigurationProvider jsonConfigurationProvider)
      {
        jsonConfigurationProvider.Source.Path.ShouldNotEndWith("secrets.json");
      }
    }

    return Task.CompletedTask;

  }

}
