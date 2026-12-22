#region Purpose
// AppHost model inspection: a configured absolute https URL adds a run-mode signoz
// link; unset adds nothing; an invalid value fails startup; publish mode never adds the resource.
#endregion

#region Design
// Model-only, like state-dev-tools-model-tests: DistributedApplicationTestingBuilder.CreateAsync runs
// the AppHost entry point up to Build, so nothing starts. Command-line configuration overrides user
// secrets, so each fact passes Observability:SigNoz:Url explicitly (an empty value is the unset
// case). The dashboard link text is the ResourceUrlAnnotation DisplayText AddExternalService
// records at build time. The publish fact passes a valid URL and still expects no signoz resource.
#endregion

namespace Aspire.Tests;

[TestTag("Integration")]
internal class SigNozLinkModel_Given_
{
  private const string ConfigurationArgumentPrefix = "--Observability:SigNoz:Url=";
  private const string ResourceName = "signoz";
  private const string DisplayText = "SigNoz";
  private const string ValidUrl = "https://observability.example/traces";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SigNozLinkModel_Given_>();

  public static async Task RunMode_Should_AddSigNozLinkWhenUrlIsSet()
  {
    await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder = await CreateRunModeAsync(ValidUrl);

    ExternalServiceResource signozExternalServiceResource = appHostDistributedApplicationTestingBuilder.Resources.OfType<ExternalServiceResource>()
      .Single(externalServiceResource => externalServiceResource.Name == ResourceName);
    ResourceUrlAnnotation linkResourceUrlAnnotation = signozExternalServiceResource.Annotations.OfType<ResourceUrlAnnotation>().Single();
    linkResourceUrlAnnotation.Url.ShouldBe(new Uri(ValidUrl).ToString());
    linkResourceUrlAnnotation.DisplayText.ShouldBe(DisplayText);
    signozExternalServiceResource.Annotations.OfType<HealthCheckAnnotation>().ShouldBeEmpty();
  }

  public static async Task RunMode_Should_AddNothingWhenUrlIsUnset()
  {
    await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder = await CreateRunModeAsync("");

    appHostDistributedApplicationTestingBuilder.Resources.ShouldNotContain(resource => resource.Name == ResourceName);
  }

  [Input("http://observability.example")]
  [Input("observability.example")]
  [Input("https://")]
  public static async Task InvalidUrl_Should_FailStartup(string candidate)
  {
    InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>(
      async () => await CreateRunModeAsync(candidate));

    invalidOperationException.Message.ShouldContain("Observability:SigNoz:Url");
    invalidOperationException.Message.ShouldContain("https");
  }

  public static async Task PublishMode_Should_OmitSigNozWhenUrlIsSet()
  {
    await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
      await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>(
        ["--operation", "publish", "--step", "publish-compose", ConfigurationArgumentPrefix + ValidUrl],
        (_, hostApplicationBuilderSettings) => hostApplicationBuilderSettings.EnvironmentName = "Production");

    appHostDistributedApplicationTestingBuilder.Resources.ShouldNotContain(resource => resource.Name == ResourceName);
  }

  private static Task<IDistributedApplicationTestingBuilder> CreateRunModeAsync(string url) =>
    DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>(
      [ConfigurationArgumentPrefix + url]);
}
