#region Purpose
// AppHost model inspection: in run mode Ingress:PublicUrl alone gives web-server that URL's host as
// an allowed passkey host; unset, localhost or an IP literal adds none.
#endregion

#region Design
// Model-only, like state-dev-tools-model-tests: DistributedApplicationTestingBuilder.CreateAsync runs
// the AppHost entry point up to Build, so nothing starts. Command-line configuration overrides user
// secrets (a developer may have Ingress:PublicUrl set), so each fact passes it explicitly; an empty
// value is the unset case. The value lands at WebAuthnOptions__AllowedRpIds__0, which web-server's
// binder appends to the ["localhost"] default (WebAuthnOptions Design region), so localhost stays.
// With yarp off there is no ingress and no Ingress:PublicUrl path; with web off there is no
// web-server. Either way the facts return early.
#endregion

namespace Aspire.Tests;

[TestTag("Integration")]
internal class PublicUrlPasskeyHostModel_Given_
{
  private const string ConfigurationArgumentPrefix = "--Ingress:PublicUrl=";
  private const string AllowedRpIdVariable = "WebAuthnOptions__AllowedRpIds__0";
  private const string WebServerResourceName = "web-server";
  private const string IngressResourceName = "ingress";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<PublicUrlPasskeyHostModel_Given_>();

  public static async Task RunMode_Should_AllowThePublicUrlHostOnWebServer()
  {
    await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
      await CreateRunModeAsync("https://arch.example.test");

    if (await WebServerEnvironmentAsync(appHostDistributedApplicationTestingBuilder) is not { } environment)
    {
      return;
    }

    environment[AllowedRpIdVariable].ShouldBe("arch.example.test");
  }

  [Input("")]
  [Input("https://localhost:63610")]
  [Input("https://203.0.113.10")]
  public static async Task RunMode_Should_AddNoPasskeyHostWithoutAPublicHost(string publicUrl)
  {
    await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
      await CreateRunModeAsync(publicUrl);

    if (await WebServerEnvironmentAsync(appHostDistributedApplicationTestingBuilder) is not { } environment)
    {
      return;
    }

    environment.ShouldNotContainKey(AllowedRpIdVariable);
  }

  private static Task<IDistributedApplicationTestingBuilder> CreateRunModeAsync(string publicUrl) =>
    DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>([ConfigurationArgumentPrefix + publicUrl]);

  private static async Task<Dictionary<string, object>?> WebServerEnvironmentAsync(
    IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder)
  {
    IResource? webServerResource = appHostDistributedApplicationTestingBuilder.Resources
      .SingleOrDefault(resource => resource.Name == WebServerResourceName);
    bool hasIngress = appHostDistributedApplicationTestingBuilder.Resources.Any(resource => resource.Name == IngressResourceName);
    if (webServerResource is null || !hasIngress)
    {
      return null;
    }

    var environmentCallbackContext = new EnvironmentCallbackContext(
      new DistributedApplicationExecutionContext(DistributedApplicationOperation.Run), webServerResource);
    foreach (EnvironmentCallbackAnnotation environmentCallbackAnnotation in webServerResource.Annotations.OfType<EnvironmentCallbackAnnotation>())
    {
      await environmentCallbackAnnotation.Callback(environmentCallbackContext);
    }

    return environmentCallbackContext.EnvironmentVariables.ToDictionary(keyValuePair => keyValuePair.Key, keyValuePair => keyValuePair.Value);
  }
}
