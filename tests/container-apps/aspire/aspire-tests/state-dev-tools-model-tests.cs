#region Purpose
// AppHost model inspection: run mode adds the app's DevTools host, whose State plugin is the
// TimeWarp.State inspector, and points web-server at it; the retired packaged inspector is gone; a
// publish model carries neither. The host's CORS lists name web-server's origins and, with the
// ingress on, the ingress origins the browser loads the SPA from.
#endregion

#region Design
// Model-only, like postgres-volume-model-tests: DistributedApplicationTestingBuilder.CreateAsync runs
// the AppHost entry point up to Build, so nothing starts. Environment callbacks run against a
// run-mode context; the TIMEWARP_STATE_DEVTOOLS_ENDPOINT value is the unresolved EndpointReference,
// so the fact checks it names the host's http endpoint. Names are literals, not package constants:
// the State packages are not referenced here, and with the web flag off the facts assert there is no
// DevTools resource at all. The host is timewarp-dev-tools, the TimeWarp.DevTools.Hosting default, a
// project resource. timewarp-devtools is the retired packaged inspector (task 597): every run-mode
// fact asserts it is absent. The publish-output half lives in the compose, kubernetes and aca suites
// (Publish_Should_HaveNoStateDevTools).
// TIMEWARP_STATE_DEVTOOLS_CORS_ORIGINS and TimeWarp__State__DevTools__CorsOrigins are unresolved
// ReferenceExpressions; the facts check their value providers are web-server's and the ingress's
// https and http endpoints. With yarp off there is no ingress origin, and the second variable is absent.
#endregion

namespace Aspire.Tests;

[TestTag("Integration")]
internal class StateDevToolsModel_Given_
{
  private const string RetiredInspectorResourceName = "timewarp-devtools";
  private const string DevToolsHostResourceName = "timewarp-dev-tools";
  private const string DevToolsEndpointName = "http";
  private const string EndpointVariable = "TIMEWARP_STATE_DEVTOOLS_ENDPOINT";
  private const string WebServerCorsOriginsVariable = "TIMEWARP_STATE_DEVTOOLS_CORS_ORIGINS";
  private const string IngressCorsOriginsVariable = "TimeWarp__State__DevTools__CorsOrigins";
  private const string WebServerResourceName = "web-server";
  private const string IngressResourceName = "ingress";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<StateDevToolsModel_Given_>();

  public static async Task RunMode_Should_PointWebServerAtDevToolsHost()
  {
    await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
      await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>([]);

    appHostDistributedApplicationTestingBuilder.Resources.ShouldNotContain(resource => resource.Name == RetiredInspectorResourceName);
    IResource? webServerResource = appHostDistributedApplicationTestingBuilder.Resources.SingleOrDefault(resource => resource.Name == WebServerResourceName);
    if (webServerResource is null)
    {
      appHostDistributedApplicationTestingBuilder.Resources.ShouldNotContain(resource => resource.Name == DevToolsHostResourceName);
      return;
    }

    IResource devToolsHostResource = appHostDistributedApplicationTestingBuilder.Resources.Single(resource => resource.Name == DevToolsHostResourceName);

    Dictionary<string, object> environment = await RunModeEnvironmentAsync(webServerResource);
    EndpointReference endpointReference = environment[EndpointVariable].ShouldBeOfType<EndpointReference>();
    endpointReference.Resource.ShouldBeSameAs(devToolsHostResource);
    endpointReference.EndpointName.ShouldBe(DevToolsEndpointName);

    webServerResource.Annotations.OfType<WaitAnnotation>().ShouldContain(waitAnnotation => waitAnnotation.Resource == devToolsHostResource);
  }

  public static async Task RunMode_Should_AddDevToolsHostAllowingWebServerOrigins()
  {
    await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
      await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>([]);

    IResource? webServerResource = appHostDistributedApplicationTestingBuilder.Resources.SingleOrDefault(resource => resource.Name == WebServerResourceName);
    if (webServerResource is null)
    {
      return;
    }

    IResource devToolsHostResource = appHostDistributedApplicationTestingBuilder.Resources.Single(resource => resource.Name == DevToolsHostResourceName);
    devToolsHostResource.ShouldNotBeOfType<ExecutableResource>();
    devToolsHostResource.Annotations.OfType<EndpointAnnotation>().ShouldContain(endpointAnnotation => endpointAnnotation.Name == DevToolsEndpointName);
    devToolsHostResource.Annotations.OfType<ManifestPublishingCallbackAnnotation>().ShouldContain(manifestPublishingCallbackAnnotation => manifestPublishingCallbackAnnotation == ManifestPublishingCallbackAnnotation.Ignore);

    Dictionary<string, object> environment = await RunModeEnvironmentAsync(devToolsHostResource);
    environment["ASPNETCORE_ENVIRONMENT"].ShouldBe("Development");

    ReferenceExpression originsReferenceExpression = environment[WebServerCorsOriginsVariable].ShouldBeOfType<ReferenceExpression>();
    List<EndpointReference> endpoints = originsReferenceExpression.ValueProviders.OfType<EndpointReference>().ToList();
    endpoints.ShouldAllBe(endpointReference => endpointReference.Resource == webServerResource);
    endpoints.Select(endpointReference => endpointReference.EndpointName).ShouldBe(["https", "http"], ignoreOrder: true);
  }

  public static async Task RunMode_Should_AllowIngressOriginsOnDevToolsHost()
  {
    await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
      await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>([]);

    IResource? devToolsHostResource = appHostDistributedApplicationTestingBuilder.Resources
      .SingleOrDefault(resource => resource.Name == DevToolsHostResourceName);
    if (devToolsHostResource is null)
    {
      return;
    }

    Dictionary<string, object> environment = await RunModeEnvironmentAsync(devToolsHostResource);
    IResource? ingressResource = appHostDistributedApplicationTestingBuilder.Resources.SingleOrDefault(resource => resource.Name == IngressResourceName);
    if (ingressResource is null)
    {
      environment.ShouldNotContainKey(IngressCorsOriginsVariable);
      return;
    }

    ReferenceExpression originsReferenceExpression = environment[IngressCorsOriginsVariable].ShouldBeOfType<ReferenceExpression>();
    List<EndpointReference> endpoints = originsReferenceExpression.ValueProviders.OfType<EndpointReference>().ToList();
    endpoints.ShouldAllBe(endpointReference => endpointReference.Resource == ingressResource);
    endpoints.Select(endpointReference => endpointReference.EndpointName).ShouldBe(["https", "http"], ignoreOrder: true);
  }

  public static async Task PublishMode_Should_HaveNoDevTools()
  {
    await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
      await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>(
        ["--operation", "publish", "--step", "publish-compose"],
        (_, hostApplicationBuilderSettings) => hostApplicationBuilderSettings.EnvironmentName = "Production");

    appHostDistributedApplicationTestingBuilder.Resources.ShouldNotContain(resource => resource.Name == RetiredInspectorResourceName);
    appHostDistributedApplicationTestingBuilder.Resources.ShouldNotContain(resource => resource.Name == DevToolsHostResourceName);

    IResource? webServerResource = appHostDistributedApplicationTestingBuilder.Resources.SingleOrDefault(resource => resource.Name == WebServerResourceName);
    webServerResource?.Annotations.OfType<WaitAnnotation>().ShouldNotContain(waitAnnotation => waitAnnotation.Resource.Name == DevToolsHostResourceName);
  }

  private static async Task<Dictionary<string, object>> RunModeEnvironmentAsync(IResource resource)
  {
    var environmentCallbackContext = new EnvironmentCallbackContext(
      new DistributedApplicationExecutionContext(DistributedApplicationOperation.Run), resource);
    foreach (EnvironmentCallbackAnnotation environmentCallbackAnnotation in resource.Annotations.OfType<EnvironmentCallbackAnnotation>())
    {
      await environmentCallbackAnnotation.Callback(environmentCallbackContext);
    }

    return environmentCallbackContext.EnvironmentVariables.ToDictionary(keyValuePair => keyValuePair.Key, keyValuePair => keyValuePair.Value);
  }
}
