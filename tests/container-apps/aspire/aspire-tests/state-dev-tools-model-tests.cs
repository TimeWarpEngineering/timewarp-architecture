#region Purpose
// AppHost model inspection: run mode adds the TimeWarp.State DevTools inspector and
// points web-server at it, and adds the app's DevTools host beside it; a publish model carries none
// of them. With the ingress on, the
// inspector's CORS list also names the ingress origins the browser loads the SPA from.
#endregion

#region Design
// Model-only, like postgres-volume-model-tests: DistributedApplicationTestingBuilder.CreateAsync runs
// the AppHost entry point up to Build, so nothing starts. web-server's environment callbacks run
// against a run-mode context; the TIMEWARP_STATE_DEVTOOLS_ENDPOINT value is the unresolved
// EndpointReference, so the fact checks it names the inspector's http endpoint. Names are literals,
// not TimeWarp.State.DevTools.Hosting constants: that package is absent with the web flag off, where
// the facts assert there is no inspector at all. The resource is timewarp-devtools, the package default,
// and the dashboard link is TimeWarp DevTools. The publish-output half lives in the compose,
// kubernetes and aca suites (Publish_Should_HaveNoStateDevTools).
// The app's DevTools host (task 595) is timewarp-dev-tools, the TimeWarp.DevTools.Hosting default,
// a project resource distinct from the inspector. The fact checks its http endpoint, the
// Development environment, that it is left out of the manifest, and that web-server does not wait
// on it. The dashboard link text is the hosting package's own fact.
// The inspector's TimeWarp__State__DevTools__CorsOrigins value is an unresolved
// ReferenceExpression; the fact checks its value providers are the ingress https and http endpoints.
// With yarp off there is no ingress origin to add, and the variable is absent.
#endregion

namespace Aspire.Tests;

[TestTag("Integration")]
internal class StateDevToolsModel_Given_
{
  private const string DevToolsResourceName = "timewarp-devtools";
  private const string DevToolsEndpointName = "http";
  private const string DevToolsHostResourceName = "timewarp-dev-tools";
  private const string EndpointVariable = "TIMEWARP_STATE_DEVTOOLS_ENDPOINT";
  private const string WebServerResourceName = "web-server";
  private const string IngressResourceName = "ingress";
  private const string CorsOriginsVariable = "TimeWarp__State__DevTools__CorsOrigins";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<StateDevToolsModel_Given_>();

  public static async Task RunMode_Should_AddDevToolsAndPointWebServerAtIt()
  {
    await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
      await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>([]);

    IResource? webServerResource = appHostDistributedApplicationTestingBuilder.Resources.SingleOrDefault(resource => resource.Name == WebServerResourceName);
    if (webServerResource is null)
    {
      appHostDistributedApplicationTestingBuilder.Resources.ShouldNotContain(resource => resource.Name == DevToolsResourceName);
      return;
    }

    ExecutableResource devToolsExecutableResource = appHostDistributedApplicationTestingBuilder.Resources.OfType<ExecutableResource>()
      .Single(resource => resource.Name == DevToolsResourceName);
    devToolsExecutableResource.Annotations.OfType<EndpointAnnotation>().ShouldContain(endpoint => endpoint.Name == DevToolsEndpointName);

    Dictionary<string, object> environment = await RunModeEnvironmentAsync(webServerResource);
    EndpointReference endpointReference = environment[EndpointVariable].ShouldBeOfType<EndpointReference>();
    endpointReference.Resource.ShouldBeSameAs(devToolsExecutableResource);
    endpointReference.EndpointName.ShouldBe(DevToolsEndpointName);

    webServerResource.Annotations.OfType<WaitAnnotation>().ShouldContain(wait => wait.Resource == devToolsExecutableResource);
  }

  public static async Task RunMode_Should_AddDevToolsHostBesideInspector()
  {
    await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
      await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>([]);

    IResource? webServerResource = appHostDistributedApplicationTestingBuilder.Resources.SingleOrDefault(resource => resource.Name == WebServerResourceName);
    if (webServerResource is null)
    {
      appHostDistributedApplicationTestingBuilder.Resources.ShouldNotContain(resource => resource.Name == DevToolsHostResourceName);
      return;
    }

    IResource devToolsHostResource = appHostDistributedApplicationTestingBuilder.Resources.Single(resource => resource.Name == DevToolsHostResourceName);
    devToolsHostResource.ShouldNotBeOfType<ExecutableResource>();
    appHostDistributedApplicationTestingBuilder.Resources.ShouldContain(resource => resource.Name == DevToolsResourceName);
    devToolsHostResource.Annotations.OfType<EndpointAnnotation>().ShouldContain(endpoint => endpoint.Name == DevToolsEndpointName);
    devToolsHostResource.Annotations.OfType<ManifestPublishingCallbackAnnotation>().ShouldContain(annotation => annotation == ManifestPublishingCallbackAnnotation.Ignore);

    Dictionary<string, object> environment = await RunModeEnvironmentAsync(devToolsHostResource);
    environment["ASPNETCORE_ENVIRONMENT"].ShouldBe("Development");

    webServerResource.Annotations.OfType<WaitAnnotation>().ShouldNotContain(wait => wait.Resource == devToolsHostResource);
  }

  public static async Task RunMode_Should_AllowIngressOriginsOnInspector()
  {
    await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
      await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>([]);

    ExecutableResource? devToolsExecutableResource = appHostDistributedApplicationTestingBuilder.Resources.OfType<ExecutableResource>()
      .SingleOrDefault(resource => resource.Name == DevToolsResourceName);
    if (devToolsExecutableResource is null)
    {
      return;
    }

    Dictionary<string, object> environment = await RunModeEnvironmentAsync(devToolsExecutableResource);
    IResource? ingressResource = appHostDistributedApplicationTestingBuilder.Resources.SingleOrDefault(resource => resource.Name == IngressResourceName);
    if (ingressResource is null)
    {
      environment.ShouldNotContainKey(CorsOriginsVariable);
      return;
    }

    ReferenceExpression originsReferenceExpression = environment[CorsOriginsVariable].ShouldBeOfType<ReferenceExpression>();
    List<EndpointReference> endpoints = originsReferenceExpression.ValueProviders.OfType<EndpointReference>().ToList();
    endpoints.ShouldAllBe(endpoint => endpoint.Resource == ingressResource);
    endpoints.Select(endpoint => endpoint.EndpointName).ShouldBe(["https", "http"], ignoreOrder: true);
  }

  public static async Task PublishMode_Should_HaveNoDevTools()
  {
    await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
      await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>(
        ["--operation", "publish", "--step", "publish-compose"],
        (_, settings) => settings.EnvironmentName = "Production");

    appHostDistributedApplicationTestingBuilder.Resources.ShouldNotContain(resource => resource.Name == DevToolsResourceName);
    appHostDistributedApplicationTestingBuilder.Resources.ShouldNotContain(resource => resource.Name == DevToolsHostResourceName);

    IResource? webServerResource = appHostDistributedApplicationTestingBuilder.Resources.SingleOrDefault(resource => resource.Name == WebServerResourceName);
    webServerResource?.Annotations.OfType<WaitAnnotation>().ShouldNotContain(wait => wait.Resource.Name == DevToolsResourceName);
  }

  private static async Task<Dictionary<string, object>> RunModeEnvironmentAsync(IResource resource)
  {
    var environmentCallbackContext = new EnvironmentCallbackContext(
      new DistributedApplicationExecutionContext(DistributedApplicationOperation.Run), resource);
    foreach (EnvironmentCallbackAnnotation environmentCallbackAnnotation in resource.Annotations.OfType<EnvironmentCallbackAnnotation>())
    {
      await environmentCallbackAnnotation.Callback(environmentCallbackContext);
    }

    return environmentCallbackContext.EnvironmentVariables.ToDictionary(pair => pair.Key, pair => pair.Value);
  }
}
